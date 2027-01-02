using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Core.Tweaks;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>
/// Windows settings that make the PC feel slower (FR-17, Q48 A): animations, tips and suggestions, power mode and
/// background permission per app. Read when the page opens; changed only by a click, with Undo; a setting set by the
/// organization shows that and no button. Power mode and background permission open Windows' own page.
/// </summary>
public partial class WindowsPage : UserControl
{
    public sealed class Card
    {
        public required SwitchState State0 { get; init; }
        public required string Name { get; init; }
        public required string State { get; init; }
        public required string Explain { get; init; }
        public required string Cost { get; init; }
        public string? ActionLabel { get; init; }
        public string ActionId => "Switch-" + State0.Id;
        public Visibility ActionVisibility => ActionLabel is null ? Visibility.Collapsed : Visibility.Visible;
        public string UndoLabel => Texts.Current.StartupUndo;
        public string UndoId => "SwitchUndo-" + State0.Id;
        public bool? UndoTo { get; init; }
        public Visibility UndoVisibility => UndoTo is null ? Visibility.Collapsed : Visibility.Visible;
        public string Note { get; init; } = "";
        public Visibility NoteVisibility => Note.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        public string Spoken => $"{Name}: {State}";

        /// <summary>What a screen reader says for the card (NFR-06).</summary>
        public override string ToString() => Spoken;
    }

    private bool _loaded;
    private readonly Dictionary<SwitchId, bool> _undo = []; // the value before Cetox changed it, this session
    private readonly Dictionary<SwitchId, string> _notes = [];
    private bool _tipsHadNoValue; // Windows had no value of its own before Cetox changed it: Undo leaves none (inbox 160)
    private WindowsSwitches.AnimationSet? _animationsBefore; // every animation value before Cetox changed them

    public WindowsPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.SwitchesHeading;
        Intro.Text = t.WindowsIntro;
    }

    public void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        Reload();
    }

    private int _reading;

    private async void Reload()
    {
        var mine = ++_reading;
        try
        {
            var states = await Task.Run(() => new[] { WindowsSwitches.Animations(), WindowsSwitches.Tips(), WindowsSwitches.PowerMode(), WindowsSwitches.BackgroundApps() });
            if (mine != _reading) return; // a newer reading is on its way
            Cards.ItemsSource = states.Select(MakeCard).ToList();
        }
        catch (Exception ex) // never fail silently, never close Cetox
        {
            Intro.Text = Texts.Current.SwitchNotChanged(ex.Message);
        }
    }

    private Card MakeCard(SwitchState s)
    {
        var t = Texts.Current;
        var (name, explain, cost) = t.Switch(s.Id);
        var state = s.Locked ? t.SwitchLocked
            : s.Id == SwitchId.PowerMode ? (int.TryParse(s.Mode, out var m) ? PowerModes.Name(t, m) : null) ?? t.SwitchUnknown
            : s.On is { } on ? (on ? t.SwitchOn : t.SwitchOff) : s.Id == SwitchId.BackgroundApps ? t.SwitchPerApp : t.SwitchUnknown;
        string? action = s.Locked ? null : s.Id switch
        {
            SwitchId.PowerMode => t.OpenPowerSettings,
            SwitchId.BackgroundApps => t.OpenAppsSettings,
            _ when s.CanChange && s.On is { } isOn => isOn ? t.SwitchTurnOff : t.SwitchTurnOn,
            _ => null,
        };
        return new Card
        {
            State0 = s, Name = name, State = state, Explain = explain, Cost = cost, ActionLabel = action,
            UndoTo = _undo.TryGetValue(s.Id, out var before) && !s.Locked ? before : null,
            Note = _notes.GetValueOrDefault(s.Id, ""),
        };
    }

    private void OnAction(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Card card }) return;
        var s = card.State0;
        if (s.Id is SwitchId.PowerMode or SwitchId.BackgroundApps)
        {
            Open(s.Id, s.Id == SwitchId.PowerMode ? WindowsSwitches.PowerPage : WindowsSwitches.AppsPage);
            return;
        }
        if (s.On is not { } on) return;
        Change(s.Id, !on, undoTo: on);
    }

    private void OnUndo(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Card { UndoTo: { } back } card }) return;
        Change(card.State0.Id, back, undoTo: null);
    }

    private async void Change(SwitchId id, bool on, bool? undoTo)
    {
        var t = Texts.Current;
        IsEnabled = false; // one change at a time
        string? why;
        var before = id == SwitchId.Animations && undoTo is not null ? WindowsSwitches.ReadAnimations() : null;
        var restore = id == SwitchId.Animations && undoTo is null ? _animationsBefore : null;
        var unset = id == SwitchId.Tips && (undoTo is null ? _tipsHadNoValue : !WindowsSwitches.TipsSet());
        try
        {
            // Off the window's thread: Windows tells every open window about the change and a hung one could stall it.
            why = await Task.Run(() => id switch
            {
                SwitchId.Animations when restore is not null => WindowsSwitches.SetAnimations(restore!, App.State.ActionLog, DateTimeOffset.Now),
                SwitchId.Animations => WindowsSwitches.SetAnimations(on, App.State.ActionLog, DateTimeOffset.Now),
                SwitchId.Tips => WindowsSwitches.SetTips(on, App.State.ActionLog, DateTimeOffset.Now, removeValue: undoTo is null && unset),
                _ => "unknown",
            });
        }
        catch (Exception ex) { why = ex.Message; }
        finally { IsEnabled = true; }
        if (why is null && id == SwitchId.Animations) _animationsBefore = undoTo is null ? null : before; // the state just before this change
        if (why is null && id == SwitchId.Tips) _tipsHadNoValue = undoTo is not null && unset;
        if (why is null)
        {
            if (undoTo is { } u) _undo[id] = u;
            else _undo.Remove(id);
            _notes[id] = t.SwitchChanged(on);
        }
        else _notes[id] = t.SwitchNotChanged(why); // never fail silently
        Reload();
    }

    private void Open(SwitchId id, string page)
    {
        var t = Texts.Current;
        try
        {
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose();
            _notes[id] = id == SwitchId.PowerMode ? t.PowerOpened : t.AppsOpened;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _notes[id] = t.SwitchNotChanged(ex.Message);
        }
        Reload();
    }
}

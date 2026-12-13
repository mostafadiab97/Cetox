using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Cetox.Core;
using Cetox.Core.Startup;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>Startup apps (FR-14): the list; tick apps and turn them off or on at startup with Windows' own switch; Undo.</summary>
public partial class StartupPage : UserControl
{
    private bool _loaded;
    private List<Row> _rows = [];
    private (IReadOnlyList<StartupItem> Items, bool On)? _last;

    public sealed class Row(StartupItem item, string name, string publisher, string scope, string state, string program)
    {
        public StartupItem Item { get; } = item;
        public string Name { get; } = name;
        public string Publisher { get; } = publisher;
        public string Scope { get; } = scope;
        public string State { get; } = state;
        public string Program { get; } = program;
        public bool Ticked { get; set; }
        public bool Tickable => Item.Scope == StartupScope.ThisUser && Item.Key is not null;
        public Visibility TickVisibility => Tickable ? Visibility.Visible : Visibility.Collapsed;
        public string AdminNote => Tickable ? "" : Texts.Current.StartupNeedsAdmin;
        public Visibility AdminNoteVisibility => Tickable ? Visibility.Collapsed : Visibility.Visible;
        public string TickName => Texts.Current.StartupTickName(Name);
        public string TickId => "StartupTick-" + Item.Key;
        public override string ToString() => $"{Name}, {State}, {Publisher}"; // spoken by screen readers
    }

    public StartupPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.StartupHeading;
        Intro.Text = t.StartupIntro;
        Gap.Text = t.StartupNotListedYet;
        ColChoose.Header = t.ColumnChoose;
        ColName.Header = t.ColumnName;
        ColPublisher.Header = t.ColumnPublisher;
        ColScope.Header = t.ColumnStartsFor;
        ColState.Header = t.ColumnState;
        ColProgram.Header = t.ColumnProgram;
        Undo.Content = t.StartupUndo;
        AutomationProperties.SetName(List, t.StartupHeading);
        ShowButtons();
    }

    public void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        Reload();
    }

    private void Reload()
    {
        var t = Texts.Current;
        var items = StartupProbe.Read();
        App.State.Startup = items;
        Summary.Text = t.StartupSummary(items.Count(i => i.Enabled), items.Count);
        _rows = items
            .OrderByDescending(i => i.Enabled).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .Select(i => new Row(i,
                i.Description is { } d && !d.Equals(i.Name, StringComparison.OrdinalIgnoreCase) ? $"{i.Name} ({d})" : i.Name,
                i.Publisher ?? t.Unknown,
                i.Scope == StartupScope.ThisUser ? t.ScopeThisUser : t.ScopeAllUsers,
                i.Enabled ? t.StateOn : t.StateOff,
                i.FileExists ? i.ExecutablePath ?? i.Command : $"{i.ExecutablePath ?? i.Command} ({t.FileMissing})"))
            .ToList();
        List.ItemsSource = _rows;
        ShowButtons();
    }

    private void OnTick(object sender, RoutedEventArgs e) => ShowButtons();

    private void ShowButtons()
    {
        var t = Texts.Current;
        var off = _rows.Count(r => r.Ticked && r.Item.Enabled);
        var on = _rows.Count(r => r.Ticked && !r.Item.Enabled);
        TurnOff.Content = t.StartupTurnOff(off);
        TurnOn.Content = t.StartupTurnOn(on);
        TurnOff.IsEnabled = off > 0;
        TurnOn.IsEnabled = on > 0;
    }

    private void OnTurnOff(object sender, RoutedEventArgs e) =>
        Change(_rows.Where(r => r.Ticked && r.Item.Enabled).Select(r => r.Item).ToList(), on: false);

    private void OnTurnOn(object sender, RoutedEventArgs e) =>
        Change(_rows.Where(r => r.Ticked && !r.Item.Enabled).Select(r => r.Item).ToList(), on: true);

    private void OnUndo(object sender, RoutedEventArgs e)
    {
        if (_last is not { } last) return;
        Change(last.Items, !last.On, undo: true);
    }

    /// <summary>Writes the log line, changes Windows' switch per item, says what happened for each, then lists again.</summary>
    private void Change(IReadOnlyList<StartupItem> items, bool on, bool undo = false)
    {
        if (items.Count == 0) return;
        var t = Texts.Current;
        var results = StartupSwitch.Apply(items, on, App.State.ActionLog, DateTimeOffset.Now);
        var done = results.Where(r => r.Done).Select(r => r.Item).ToList();
        var lines = new List<string> { t.StartupChanged(on, done.Count) };
        lines.AddRange(results.Where(r => !r.Done).Select(r => t.StartupNotChanged(r.Item.Name, r.Why ?? "")));
        _last = undo || done.Count == 0 ? null : (done, on);
        Reload();
        Result.Text = string.Join(Environment.NewLine, lines);
        Result.Visibility = Visibility.Visible;
        Undo.Visibility = _last is null ? Visibility.Collapsed : Visibility.Visible;
    }
}

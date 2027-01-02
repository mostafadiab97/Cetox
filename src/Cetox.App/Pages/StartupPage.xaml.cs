using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Startup;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>Startup apps (FR-14): the list; tick apps and turn them off or on at startup with Windows' own switch; Undo.</summary>
public partial class StartupPage : UserControl
{
    private bool _loaded, _reading;
    private int _turn; // the newest reading counts, however long an older one takes
    private Window? _window;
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
        public bool Tickable => Item.CanSwitch; // entries for everyone: Windows' prompt, on any account (D-056)
        public Visibility TickVisibility => Tickable ? Visibility.Visible : Visibility.Collapsed;
        /// <summary>Store apps: "In Windows", with the button under the list (APP-03).</summary>
        public string AdminNote => Tickable ? "" : Texts.Current.StartupInWindows;
        public Visibility AdminNoteVisibility => Tickable ? Visibility.Collapsed : Visibility.Visible;
        public string TickName => Texts.Current.StartupTickName(Name) + (Item.Scope == StartupScope.AllUsers ? ". " + Texts.Current.StartupAllUsersAsk : "");
        public string TickId => "StartupTick-" + Item.Key;
        /// <summary>What a well-known app is for (APP-04); empty for the others.</summary>
        public string Help { get; } = StartupGuide.For(item) is { } help ? Texts.Current.StartupHelp(help) : "";
        public Visibility HelpVisibility => Help.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        public override string ToString() => $"{Name}, {State}, {Publisher}" + (Help.Length > 0 ? ". " + Help : ""); // spoken by screen readers
    }

    public StartupPage()
    {
        InitializeComponent();
        foreach (var (column, path) in new[] { (ColState, "State"), (ColPublisher, "Publisher"), (ColScope, "Scope"), (ColProgram, "Program") })
            TableColumns.Trim(column, path);
        TableColumns.Share(List, (ColName, 3, 130), (ColPublisher, 2, 90), (ColProgram, 4, 140)); // review U-03
        var t = Texts.Current;
        Heading.Text = t.NavStartup; // as in the menu (review F-13)
        Intro.Text = t.StartupIntro;
        Note.Text = t.StartupListNote;
        OpenWindows.Content = t.StartupOpenWindows;
        Summary.Text = t.StartupReading;
        ColChoose.Header = t.ColumnChoose;
        ColName.Header = t.ColumnName;
        ColPublisher.Header = t.ColumnPublisher;
        ColScope.Header = t.ColumnStartsFor;
        ColState.Header = t.ColumnState;
        ColProgram.Header = t.ColumnProgram;
        Undo.Content = t.StartupUndo;
        AutomationProperties.SetName(List, t.StartupHeading);
        ShowButtons();
        // Read again when the page opens and when the window comes to the front (APP-05), as on About.
        IsVisibleChanged += (_, _) => { if (IsVisible) Follow(); };
        Loaded += (_, _) =>
        {
            if (_window is not null || Window.GetWindow(this) is not { } window) return;
            _window = window;
            window.Activated += (_, _) => { if (IsVisible) Follow(); };
        };
    }

    public void LoadOnce()
    {
        if (_loaded) return;
        _loaded = true;
        _ = ReloadAsync();
    }

    /// <summary>Reads the list again without a word and shows it only if Windows has something else now: apps are also switched in
    /// Task Manager while Cetox is open (APP-05). The buttons stay usable meanwhile, so nothing loses the keyboard.</summary>
    private async void Follow()
    {
        if (!_loaded || _reading || !IsEnabled) return; // the first reading, or a change with its own reading, is under way
        var turn = ++_turn;
        StartupReading read;
        try { read = await Task.Run(App.Pc.Startup); }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("startup", "list not read again", ex); // the list shown stays
            return;
        }
        if (turn != _turn || !IsEnabled) return;
        if (App.State.StartupRead is { } shown && shown.Items.SequenceEqual(read.Items) && shown.Unread.SequenceEqual(read.Unread)
            && _rows.Count == read.Items.Count && _rows.All(r => read.Items.Contains(r.Item))) return;
        ShowKeeping(read);
    }

    /// <summary>The new list with the same ticks, selected rows, place in the list and keyboard focus.</summary>
    private void ShowKeeping(StartupReading read)
    {
        static (string?, StartupSource, StartupScope, bool, string) Id(Row r) =>
            (r.Item.Key, r.Item.Source, r.Item.Scope, r.Item.Wow32, r.Item.Key is null ? r.Name : "");
        var ticked = _rows.Where(r => r.Ticked).Select(Id).ToHashSet();
        var selected = List.SelectedItems.OfType<Row>().Select(Id).ToHashSet();
        // The window's own focus, so it also holds while another window is in front.
        var focus = _window is null ? null : FocusManager.GetFocusedElement(_window) as DependencyObject;
        var from = focus is null ? null : ItemsControl.ContainerFromElement(List, focus) as ListViewItem;
        var onBox = focus is CheckBox;
        var at = from?.Content is Row row ? Id(row) : default((string?, StartupSource, StartupScope, bool, string)?);

        var scroll = Scroller(List);
        var offset = scroll?.VerticalOffset ?? 0;
        Show(read);
        foreach (var r in _rows.Where(r => r.Tickable && ticked.Contains(Id(r)))) r.Ticked = true; // before the rows are drawn
        foreach (var r in _rows.Where(r => selected.Contains(Id(r)))) List.SelectedItems.Add(r);
        ShowButtons();
        if (offset > 0)
        {
            List.UpdateLayout();
            scroll!.ScrollToVerticalOffset(offset);
        }
        if (at is null) return;
        if (_rows.FirstOrDefault(r => Id(r) == at) is not { } again)
        {
            List.Focus(); // the app is gone: stay in the list
            return;
        }
        List.ScrollIntoView(again);
        List.UpdateLayout();
        if (List.ItemContainerGenerator.ContainerFromItem(again) is not ListViewItem to) return;
        if (onBox && RowTick.Box(to) is { } box) box.Focus();
        else to.Focus();
    }

    private static ScrollViewer? Scroller(DependencyObject under)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(under); i++)
        {
            var child = VisualTreeHelper.GetChild(under, i);
            // The outer one moves the rows; the column heads have their own inside it.
            if (child is ScrollViewer found) return found;
            if (Scroller(child) is { } inside) return inside;
        }
        return null;
    }

    /// <summary>Read off the window's thread: the scheduled tasks can take a moment.</summary>
    private async Task ReloadAsync()
    {
        var t = Texts.Current;
        StartupReading read;
        _turn++;
        _reading = true; // no second change on a list that is about to be replaced
        ShowButtons();
        try { read = await Task.Run(App.Pc.Startup); }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("startup", "list not read", ex);
            Summary.Text = t.StartupUnread([StartupSource.RegistryRun]); // never an empty list without a word
            _loaded = false;
            return;
        }
        finally { _reading = false; }
        Show(read);
        ShowButtons();
    }

    private void Show(StartupReading read)
    {
        var t = Texts.Current;
        App.State.StartupRead = read;
        var items = read.Items;
        Note.Text = read.Unread.Count == 0 ? t.StartupListNote : t.StartupUnread(read.Unread) + " " + t.StartupListNote;
        Summary.Text = t.StartupSummary(items.Count(i => i.Enabled), items.Count);
        _rows = items
            .OrderByDescending(i => i.Enabled).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .Select(i => new Row(i,
                i.Description is { } d && !d.Equals(i.Name, StringComparison.OrdinalIgnoreCase) ? $"{i.Name} ({d})" : i.Name,
                i.Publisher ?? t.StateUnknown,
                i.Scope == StartupScope.ThisUser ? t.ScopeThisUser : t.ScopeAllUsers,
                !i.StateKnown ? t.StateUnknown : i.Enabled ? t.StateOn : t.StateOff,
                ProgramText(t, i)))
            .ToList();
        List.ItemsSource = _rows;
    }

    private static string ProgramText(TextSet t, StartupItem i)
    {
        if (i.Source == StartupSource.StoreApp) return t.StartupKind(i.Source)!;
        var program = i.ExecutablePath ?? i.Command;
        if (!i.FileExists) program = $"{program} ({t.FileMissing})";
        return t.StartupKind(i.Source) is { } kind ? $"{kind}: {program}" : program;
    }

    private void OnOpenWindows(object sender, RoutedEventArgs e)
    {
        if (!ExamplePc.Active && Links.OpenStartupSettings()) return;
        Result.Text = Texts.Current.StartupOpenFailed;
        Result.Visibility = Visibility.Visible;
    }

    private void OnTick(object sender, RoutedEventArgs e) => ShowButtons();

    private void ShowButtons()
    {
        var t = Texts.Current;
        var off = _rows.Count(r => r.Ticked && r.Item.Enabled);
        var on = _rows.Count(r => r.Ticked && !r.Item.Enabled);
        TurnOff.Content = t.StartupTurnOff(off);
        TurnOn.Content = t.StartupTurnOn(on);
        TurnOff.IsEnabled = off > 0 && !_reading;
        TurnOn.IsEnabled = on > 0 && !_reading;
        Undo.IsEnabled = !_reading;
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

    /// <summary>Writes the log line, changes Windows' switch per item, says what happened for each, then lists again.
    /// Entries for everyone go through the administrator helper, with one prompt for all of them.</summary>
    private async void Change(IReadOnlyList<StartupItem> items, bool on, bool undo = false)
    {
        if (items.Count == 0) return;
        var t = Texts.Current;
        if (ExamplePc.Active) // website pictures: the invented list changes in memory, Windows never (no log either)
        {
            foreach (var i in items) ExamplePc.Switch(i, on);
            _last = undo ? null : (items, on);
            await ReloadAsync();
            Result.Text = t.StartupChanged(on, items.Count);
            Result.Visibility = Visibility.Visible;
            Undo.Visibility = _last is null ? Visibility.Collapsed : Visibility.Visible;
            return;
        }
        var results = StartupSwitch.Apply(items.Where(i => i.Scope == StartupScope.ThisUser).ToList(), on, App.State.ActionLog, DateTimeOffset.Now).ToList();
        var everyone = items.Where(i => i.Scope == StartupScope.AllUsers).ToList();
        if (everyone.Count > 0)
        {
            Result.Text = t.AdminWaitingSwitch;
            Result.Visibility = Visibility.Visible;
            IsEnabled = false; // one change at a time
            try
            {
                var job = new StartupJob(on, everyone.Select(i => new StartupRef(i.Key!, i.Source, i.Wow32)).ToList());
                var (outcomes, problem) = await AdminBridge.StartupAsync(job, App.State.ActionLog, CancellationToken.None);
                foreach (var item in everyone)
                {
                    var o = outcomes?.FirstOrDefault(x => x.Key == item.Key && x.Source == item.Source && x.Wow32 == item.Wow32);
                    results.Add(o is not null ? new StartupSwitch.Result(item, o.Done, o.Why) : new StartupSwitch.Result(item, false, problem == Cetox.Core.Actions.Reasons.NotStartupEntry ? "gone" : problem ?? "unknown"));
                }
            }
            finally
            {
                IsEnabled = true;
            }
        }
        var done = results.Where(r => r.Done).Select(r => r.Item).ToList();
        var lines = new List<string> { t.StartupChanged(on, done.Count) };
        lines.AddRange(results.Where(r => !r.Done).Select(r => t.StartupNotChanged(r.Item.Name, r.Why ?? "")));
        _last = undo || done.Count == 0 ? null : (done, on);
        await ReloadAsync();
        Result.Text = string.Join(Environment.NewLine, lines);
        Result.Visibility = Visibility.Visible;
        Undo.Visibility = _last is null ? Visibility.Collapsed : Visibility.Visible;
    }
}

using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cetox.Core;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Reports;
using Cetox.Windows;

namespace Cetox.App.Pages;

/// <summary>
/// Clean up (0.3 look, 0.5 act). Look measures the catalog places. Safe places that hold something get a tick box;
/// Review lists every file of the ticked places (the plan: nothing else is ever touched), offers the three ways with one
/// pre-selected (Q35 A, Q39 A; never "permanent"), and the action button names what it does. The runner works off the
/// window's thread with Stop; the result says what was done and what was left alone and why. Below: the holding area
/// (restore, remove, the expired list removed with one click, Q36 A) and the log (Q37 A).
/// </summary>
public partial class CleanupPage : UserControl
{
    /// <summary>One place in the list. <see cref="Ticked"/> is the user's tick (only Safe places with files can be ticked).</summary>
    public sealed class Row(CleanupItem item, string name, string explain, string loss, string sizeText, string riskWord, string detail,
        Style chipStyle, Geometry icon, Brush iconBrush, bool canTick, string tickName) : INotifyPropertyChanged
    {
        private bool _ticked;

        public CleanupItem Item { get; } = item;
        public string Name { get; } = name;
        public string Explain { get; } = explain;
        public string Loss { get; } = loss;
        public string SizeText { get; } = sizeText;
        public string RiskWord { get; } = riskWord;
        public string Detail { get; } = detail;
        public Style ChipStyle { get; } = chipStyle;
        public Geometry Icon { get; } = icon;
        public Brush IconBrush { get; } = iconBrush;
        public bool CanTick { get; } = canTick;
        public Visibility TickVisibility => CanTick ? Visibility.Visible : Visibility.Collapsed;
        public string TickName { get; } = tickName;
        public string TickId => "Tick-" + Item.Location.Id;

        public bool Ticked
        {
            get => _ticked;
            set { _ticked = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ticked))); }
        }

        public string Spoken => $"{Name}: {SizeText}, {RiskWord}. {Explain}" + (WhyNoTick.Length == 0 ? "" : " " + WhyNoTick);

        public string UntickLabel => Texts.Current.Untick;
        public string UntickName => Texts.Current.UntickName(Name);
        public string UntickId => "Untick-" + Item.Location.Id;

        /// <summary>A place Cetox leaves to Windows itself offers a button that opens Windows' own page (Q47 A).</summary>
        public string? ActionLabel { get; init; }
        public string? ActionName { get; init; }
        public Visibility ActionVisibility => ActionLabel is null ? Visibility.Collapsed : Visibility.Visible;
        public WindowsWay Way { get; init; }

        /// <summary>Why a place that holds something has no tick box (review F-01); empty when it has one.</summary>
        public string WhyNoTick { get; init; } = "";
        public Visibility WhyVisibility => WhyNoTick.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

        public event PropertyChangedEventHandler? PropertyChanged;

        public override string ToString() => Spoken;
    }

    /// <param name="Admin">The group of places only an administrator can clean: it offers the note for IT without any
    /// password prompt (review F-12).</param>
    public sealed record Group(string Name, IReadOnlyList<Row> Rows, bool Admin = false)
    {
        public Visibility NoteVisibility => Admin ? Visibility.Visible : Visibility.Collapsed;
        public string NoteText => Texts.Current.CopyNoteForIt;
        public override string ToString() => Name;
    }

    /// <summary>One held batch with its buttons and the inline "remove for good?" question.</summary>
    public sealed class HeldRow(HoldingManifest batch, string line) : INotifyPropertyChanged
    {
        private bool _confirm;

        public HoldingManifest Batch { get; } = batch;
        public string Line { get; } = line;
        public string RestoreText => Texts.Current.Restore;
        public string RemoveText => Texts.Current.RemoveNow;
        public string RestoreName => $"{Texts.Current.Restore}: {Line}";
        public string RemoveName => $"{Texts.Current.RemoveNow}: {Line}";
        public string ConfirmText => Texts.Current.RemoveConfirm(Batch.Files.Count, SizeFormat.Bytes(Batch.Bytes));
        public string RemoveYesText => Texts.Current.RemoveYes;
        public string KeepText => Texts.Current.Keep;
        public string RemoveYesName => $"{Texts.Current.RemoveYes}: {Line}";
        public string KeepName => $"{Texts.Current.Keep}: {Line}";

        public bool Confirm
        {
            get => _confirm;
            set { _confirm = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ConfirmVisibility))); }
        }

        public Visibility ConfirmVisibility => Confirm ? Visibility.Visible : Visibility.Collapsed;

        // The batch's files (review D-03): listed on demand, each with a tick box for "Restore selected". Removing for
        // good opens the list first, so nothing goes that the user cannot see listed.
        private IReadOnlyList<HeldFileRow>? _files;
        private bool _showFiles;

        public IReadOnlyList<HeldFileRow> Files => _files ??= Batch.Files.OrderBy(f => f.Original, StringComparer.OrdinalIgnoreCase)
            .Select(f => new HeldFileRow(f, () => Changed(nameof(AnyTicked)))).ToList();

        public bool ShowFiles
        {
            get => _showFiles;
            set
            {
                _showFiles = value;
                Changed(nameof(Files));
                Changed(nameof(FilesVisibility));
                Changed(nameof(FilesText));
                Changed(nameof(FilesName)); // the button's spoken name follows its words (review 0.12, 5)
            }
        }

        public Visibility FilesVisibility => ShowFiles ? Visibility.Visible : Visibility.Collapsed;
        public string FilesText => ShowFiles ? Texts.Current.HideFiles : Texts.Current.ShowFiles;
        public string FilesName => $"{FilesText}: {Line}";
        public string FilesListName => Texts.Current.FilesOfBatch(Line);
        public bool AnyTicked => _files?.Any(f => f.Ticked) == true;
        public string RestoreSelectedText => Texts.Current.RestoreSelected;
        public string RestoreSelectedName => $"{Texts.Current.RestoreSelected}: {Line}";

        private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public event PropertyChangedEventHandler? PropertyChanged;

        public override string ToString() => Line;
    }

    /// <summary>One held file in a batch's list (review D-03).</summary>
    public sealed class HeldFileRow(HeldEntry entry, Action changed) : INotifyPropertyChanged
    {
        private bool _ticked;

        public HeldEntry Entry { get; } = entry;
        public string Line => $"{SizeFormat.Bytes(Entry.Size),10}   {Entry.Original}";
        public string TickName => Texts.Current.ChooseHeldFile(Entry.Original);

        public bool Ticked
        {
            get => _ticked;
            set
            {
                _ticked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ticked)));
                changed();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public override string ToString() => Line;
    }

    /// <summary>Programs whose caches a place holds: when one runs, its files in use are left alone (L-03), and the
    /// review says so in advance. Process names as Windows lists them; the shown name.</summary>
    private static readonly Dictionary<string, (string Process, string Shown)[]> AppsOf = new()
    {
        ["chrome-cache"] = [("chrome", "Chrome")],
        ["edge-cache"] = [("msedge", "Edge")],
        ["firefox-cache"] = [("firefox", "Firefox")],
        ["vscode-cache"] = [("Code", "VS Code")],
        ["teams-web-cache"] = [("ms-teams", "Teams")],
        ["chat-media-cache"] = [("Discord", "Discord"), ("slack", "Slack")],
        ["internet-cache"] = [("msedge", "Edge")],
    };

    private CancellationTokenSource? _cancel;
    private CancellationTokenSource? _work;
    private IReadOnlyList<CleanupItem>? _shown;
    private List<Row> _rows = [];
    private IReadOnlyList<PlannedFile> _planned = [];
    private IReadOnlyList<PlannedFile> _safe = [];
    private List<ReviewRow> _choices = [];
    private bool _bulk;
    private bool _leftovers;
    private bool _keptCopyTicked;
    private bool _adminReview;
    private bool _adminLeftovers; // Program Files leftovers: ticked one by one, Recycle Bin only
    private bool _adminDrivers;   // old drivers: ticked one by one, removed with Windows' own call
    private Preselection? _preselect;
    private BatchResult? _lastResult;
    private string _windowsDrive = "C:";
    private bool _filling;
    private int _review; // increased by Back: a listing still running for an older review then shows nothing

    public CleanupPage()
    {
        InitializeComponent();
        App.ThemeChanged += () => { if (_shown is { } items) Show(items); }; // a new colour mode rebuilds the rows that carry colours (inbox 11)
        App.State.HoldingChanged += () => _ = ShowHoldingAsync();
        var t = Texts.Current;
        Heading.Text = t.CleanupHeading;
        Intro.Text = t.CleanupIntro;
        ActNote.Text = t.CleanupActNote;
        LookButton.Content = t.CleanupLook;
        StopButton.Content = t.Stop;
        ReviewButton.Content = t.ReviewButton;
        SafeLabel.Text = t.RiskTile(CleanupRisk.Safe);
        CheckLabel.Text = t.RiskTile(CleanupRisk.CheckFirst);
        YoursLabel.Text = t.RiskTile(CleanupRisk.YourFiles);
        AdminLabel.Text = t.RiskTile(CleanupRisk.AdminOnly);
        AutomationProperties.SetName(Groups, t.CleanupHeading);
        HoldingHeading.Text = t.HoldingHeading;
        HoldingExplain.Text = t.HoldingExplain; // review F-09: what the holding area is, before anything else
        HoldingEmpty.Text = t.HoldingEmpty;
        ConflictLabel.Text = t.RestoreConflictLabel;
        AutomationProperties.SetName(ConflictChoice, t.RestoreConflictLabel);
        ConflictChoice.Items.Add(new ComboBoxItem { Content = t.RestoreKeepBoth, Tag = RestoreConflict.KeepBoth });
        ConflictChoice.Items.Add(new ComboBoxItem { Content = t.RestoreSkip, Tag = RestoreConflict.Skip });
        ConflictChoice.SelectedIndex = 0;
        AutomationProperties.SetName(HeldList, t.HoldingHeading);
        LogButton.Content = t.ShowLog;
        AutomationProperties.SetName(LogText, t.ShowLog);
        ExpiredRemove.Content = t.RemoveExpired;
        ReviewHeading.Text = t.ReviewHeading;
        SaveListButton.Content = t.SaveList;
        CopyReportButton.Content = t.CopyReport;
        AutomationProperties.SetName(ReviewList, t.ReviewHeading);
        WayHeading.Text = t.WayHeading;
        AutomationProperties.SetName(WayGroup, t.WayHeading);
        WayPermanentText.Text = t.WayPermanent;
        RememberWay.Content = t.RememberWay;
        DriveLabel.Text = t.HoldingDriveLabel;
        AutomationProperties.SetName(DriveChoice, t.HoldingDriveLabel);
        BackButton.Content = t.Back;
        WorkStop.Content = t.Stop;
        HoldStop.Content = t.Stop;
        TickAllSafe.Content = t.TickAllSafe;
        OpenBinButton.Content = t.WindowsWayButton(WindowsWay.RecycleBin);
        // A key held down never presses the button that just got the focus (Review, then Back, then Review …).
        PreviewKeyDown += (_, e) => { if (e.IsRepeat && e.Key is Key.Enter or Key.Space && Keyboard.FocusedElement is Button) e.Handled = true; };
        ShowWhichButton.Content = t.ShowWhich;
        UndoButton.Content = t.RestoreBatch;
        AutomationProperties.SetName(ResultText, t.ResultHeading);
        AutomationProperties.SetName(WorkBar, t.ResultHeading);
        _windowsDrive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))?.TrimEnd('\\') ?? "C:";
        UpdateTicked();
        Loaded += async (_, _) => await ShowHoldingAsync();
    }

    // ----- Look -----------------------------------------------------------------------------------------------------

    private async void OnLook(object sender, RoutedEventArgs e) => await LookAsync();

    private void OnStop(object sender, RoutedEventArgs e)
    {
        if (_cancel is not { IsCancellationRequested: false } look) return;
        look.Cancel();
        ShowStopping(StopButton);
        Status.Text = Texts.Current.StoppingNote;
    }

    /// <summary>Inbox 102: Stop answers at once; the button is off and says so until the work has really ended.</summary>
    private static void ShowStopping(Button button)
    {
        button.IsEnabled = false;
        button.Content = Texts.Current.Stopping;
    }

    private static void ReadyToStop(Button button)
    {
        button.IsEnabled = true;
        button.Content = Texts.Current.Stop;
    }

    /// <summary>Review R-05: the user's folders on a network or substituted drive, named in one line.</summary>
    private async Task ShowAwayAsync(TextSet t, CancellationTokenSource look)
    {
        IReadOnlyList<string> away = [];
        try { away = ExamplePc.Active ? [] : await Task.Run(CleanupProbe.AwayUserFolders); }
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("cleanup", "network folders not checked", ex); }
        if (_cancel != look && _cancel is not null) return; // a newer look owns the line
        AwayNote.Text = away.Count == 0 ? "" : t.NotLookedAtAway(string.Join(", ", away));
        AwayNote.Visibility = away.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    public async Task LookAsync()
    {
        var t = Texts.Current;
        _cancel?.Cancel();
        var mine = new CancellationTokenSource();
        _cancel = mine;
        LookButton.IsEnabled = false;
        ReadyToStop(StopButton);
        ReviewButton.IsEnabled = false;
        var found = new List<CleanupItem>();
        var next = 0;
        Status.Text = t.CleanupLooking(PlaceName(t, CleanupCatalog.All[0].Id));
        AwayNote.Visibility = Visibility.Collapsed;
        _ = ShowAwayAsync(t, mine); // a network folder can take long to answer: never on the window's thread
        var progress = new Progress<CleanupItem>(item =>
        {
            if (_cancel != mine) return;
            found.Add(item);
            next++;
            if (!mine.IsCancellationRequested) Status.Text = next < CleanupCatalog.All.Count ? t.CleanupLooking(PlaceName(t, CleanupCatalog.All[next].Id)) : "";
            Show(found);
        });
        try
        {
            await CleanupProbe.MeasureAllAsync(progress, mine.Token);
            if (_cancel == mine) Status.Text = t.CleanupDone(DateTimeOffset.Now);
        }
        catch (OperationCanceledException)
        {
            if (_cancel == mine) Status.Text = t.CleanupStopped;
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            if (_cancel == mine) Status.Text = t.LookFailed(ex.Message); // never fail silently, in words that fit (review F-07)
        }
        finally
        {
            if (_cancel == mine)
            {
                LookButton.IsEnabled = true;
                // A button that is turned off loses the focus: after Stop it goes to Look, unless the user moved on.
                if (StopButton.IsKeyboardFocused || (mine.IsCancellationRequested && System.Windows.Input.Keyboard.FocusedElement is null or Window)) LookButton.Focus();
                StopButton.IsEnabled = false;
                StopButton.Content = t.Stop;
                _cancel = null;
                App.State.SetCleanup(found, stopped: found.Count < CleanupCatalog.All.Count);
                UpdateTicked();
            }
            mine.Dispose();
        }
    }

    private static string PlaceName(TextSet t, string id) => t.CleanupPlaces.TryGetValue(id, out var w) ? w.Name : id;

    private void Show(IReadOnlyList<CleanupItem> items)
    {
        _shown = items;
        var t = Texts.Current;
        var ticked = _rows.Where(r => r.Ticked).Select(r => r.Item.Location.Id).ToHashSet(StringComparer.Ordinal);
        var totals = CleanupSummary.ByRisk(items);
        SafeFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.Safe]);
        CheckFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.CheckFirst]);
        YoursFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.YourFiles]);
        AdminFigure.Text = SizeFormat.Bytes(totals[CleanupRisk.AdminOnly]);
        Tiles.Visibility = Visibility.Visible;
        _rows = [];
        Groups.ItemsSource = items.Where(i => !i.IsEmpty || i.FoldersInUse > 0)
            .GroupBy(i => i.Location.Group).OrderBy(g => g.Key)
            .Select(g => new Group(t.CleanupGroupName(g.Key), g.OrderByDescending(i => i.Bytes).Select(i => ToRow(i, ticked)).ToList(),
                g.Any(i => AdminCatalog.Has(i.Location.Id))))
            .ToList();
        Groups.Visibility = Visibility.Visible; // an empty list has no size (accessibility check)
        UpdateTicked();
    }

    private Row ToRow(CleanupItem i, IReadOnlySet<string> ticked)
    {
        var t = Texts.Current;
        var words = t.CleanupPlaces.TryGetValue(i.Location.Id, out var w) ? w : new CleanupText(i.Location.Id, "", "");
        var (chip, icon, brush) = i.Location.Risk switch
        {
            CleanupRisk.Safe => ("ChipFine", "IconCheck", "Fine"),
            CleanupRisk.CheckFirst => ("ChipAttention", "IconWarning", "Attention"),
            CleanupRisk.YourFiles => ("ChipStyle", "IconFolder", "Ink"),
            _ => ("ChipStyle", "IconShield", "Muted"),
        };
        var size = i.NotReadable ? t.SizeNotReadable : $"{SizeFormat.Bytes(i.Bytes)}";
        var detail = string.Join(Environment.NewLine, i.Entries.Take(12).Select(e => e switch
        {
            { Copies: { } c, Size: { } s } => $"{t.CopiesLine(c, SizeFormat.Bytes(s))}   {e.Path}",
            { Size: { } s, Changed: { } d } => $"{SizeFormat.Bytes(s),10}   {e.Path}   ({t.ChangedOn(d.ToLocalTime())})",
            { Size: { } s } => $"{SizeFormat.Bytes(s),10}   {e.Path}",
            _ => e.Path,
        }));
        if (detail.Length == 0) // never an empty block (inbox 38)
            detail = i.NotReadable ? t.PlaceNotReadable : i.IsEmpty ? t.NothingFoundIn(i.Location.Id) : "";
        if (i.LimitReached) detail = t.DuplicateLimit + (detail.Length > 0 ? Environment.NewLine + detail : "");
        if (i.FoldersInUse > 0) detail = t.FoldersInUse(i.FoldersInUse) + (detail.Length > 0 ? Environment.NewLine + detail : "");
        var canTick = ((PlanBuilder.CanPlan(i.Location) || YourFilesPlanner.Handles(i.Location)) && i.Bytes > 0)
            || (AdminCatalog.Has(i.Location.Id) && (i.Bytes > 0 || i.NotReadable)); // admin places: often not readable without rights
        // A place that holds something but has no tick box says why, and opens Windows' own way where there is one
        // (review F-01, D-059).
        var why = !canTick && !i.IsEmpty && !i.NotReadable && CleanupWays.WhyNot(i.Location) is { } key ? t.NoTickWhy(key) : "";
        var way = why.Length > 0 ? CleanupWays.Way(i.Location) : WindowsWay.None;
        var row = new Row(i, words.Name, words.Explain, t.IfRemoved + words.Loss, size, t.RiskWord(i.Location.Risk), detail,
            (Style)FindResource(chip), (Geometry)FindResource(icon), (Brush)FindResource(brush), canTick, $"{t.TickPlace(words.Name)}, {size}, {t.RiskWord(i.Location.Risk)}")
        {
            Ticked = canTick && ticked.Contains(i.Location.Id),
            ActionLabel = way == WindowsWay.None ? null : i.Location.Id == "windows-old" ? t.OpenStorageSettings : t.WindowsWayButton(way),
            ActionName = way == WindowsWay.None ? null : i.Location.Id == "windows-old" ? t.OpenStorageName : t.WindowsWayName(way, words.Name),
            Way = way,
            WhyNoTick = why,
        };
        _rows.Add(row);
        return row;
    }

    private void OnTick(object sender, RoutedEventArgs e) => UpdateTicked();

    private static bool IsSafeTick(Row r) => r.CanTick && r.Item.Location.Risk == CleanupRisk.Safe && !AdminCatalog.Has(r.Item.Location.Id);

    /// <summary>Second review F-13: every Safe place at once; nothing else is ticked or unticked, and nothing is removed.</summary>
    private void OnTickAllSafe(object sender, RoutedEventArgs e)
    {
        foreach (var r in _rows.Where(IsSafeTick)) r.Ticked = true;
        UpdateTicked();
    }

    private void UpdateTicked()
    {
        var t = Texts.Current;
        var ticked = _rows.Where(r => r.Ticked && r.CanTick).ToList();
        TickedText.Text = ticked.Count == 0 ? t.NothingTicked : t.TickedSummary(ticked.Count, SizeFormat.Bytes(ticked.Sum(r => r.Item.Bytes)));
        ReviewButton.IsEnabled = ticked.Count > 0 && _cancel is null;
        SelectedList.ItemsSource = ticked;
        TickAllSafe.Visibility = _rows.Any(IsSafeTick) ? Visibility.Visible : Visibility.Collapsed;
        TickAllSafe.IsEnabled = _rows.Any(r => IsSafeTick(r) && !r.Ticked) || TickAllSafe.IsKeyboardFocused;
        SelectedToggle.IsEnabled = ticked.Count > 0;
        if (ticked.Count == 0) SelectedList.Visibility = Visibility.Collapsed;
        SelectedToggle.Content = SelectedList.Visibility == Visibility.Visible ? t.HideSelected : t.ShowSelected;
        SelectionBar.Visibility = _rows.Count > 0 && MainView.Visibility == Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>"Show selected": the ticked places, each with a button to untick it, right above the bar.</summary>
    private void OnToggleSelected(object sender, RoutedEventArgs e)
    {
        SelectedList.Visibility = SelectedList.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        UpdateTicked();
    }

    private void OnUntickFromBar(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Row row }) return;
        row.Ticked = false;
        UpdateTicked();
        if (SelectedList.Visibility == Visibility.Visible && ReviewButton.IsEnabled) SelectedToggle.Focus(); // focus never lost
        else LookButton.Focus(); // the last one unticked: the bar's buttons are off now
    }

    /// <summary>The review (or its progress or result) is on screen instead of the list.</summary>
    public bool InReview => ReviewView.Visibility == Visibility.Visible;

    private double _mainOffset; // where the list was when Review opened: Back returns there (inbox 41)

    // ----- Review -----------------------------------------------------------------------------------------------------

    private async void OnReview(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var places = _rows.Where(r => r.Ticked && r.CanTick).Select(r => r.Item.Location).ToList();
        if (places.Count == 0) return;
        var admin = places.Where(p => AdminCatalog.Has(p.Id)).ToList();
        var kinds = places.Select(p => p.Id == OldDrivers.PlaceId ? 3 : p.Id == AdminCatalog.ProgramLeftovers ? 2 : AdminCatalog.Has(p.Id) ? 1 : 0).Distinct().Count();
        if (kinds > 1)
        {
            TickedText.Text = t.AdminSeparate; // one prompt per batch: Windows' places are a batch of their own
            return;
        }
        if (admin.Count > 0 && ExamplePc.Active) return; // never the real prompt or the real PC in the Example PC (review 0.10, 1)
        _adminReview = admin.Count > 0;
        _adminLeftovers = false;
        _adminDrivers = false;
        if (_adminReview)
        {
            await ReviewAdmin(t, admin);
            return;
        }
        var mine = ++_review;
        ShowReview(state: "listing");
        ReviewHeading.Text = t.ReviewHeading;
        ReviewSummary.Text = t.ReviewListing;
        ReviewList.ItemsSource = null;
        YourFilesPlanner.Result yours;
        try
        {
            var tokens = CleanupProbe.Tokens();
            var now = DateTimeOffset.Now;
            var safePlaces = places.Where(PlanBuilder.CanPlan).ToList();
            var yourPlaces = places.Where(YourFilesPlanner.Handles).ToList();
            var (safe, found) = ExamplePc.Active // website pictures: invented files, nothing on this PC is read
                ? (ExamplePc.Planned(safePlaces), new YourFilesPlanner.Result([], []))
                : await Task.Run(() => (
                    PlanBuilder.Files(safePlaces, tokens, now, running: ProcessProbe.RunningNames()),
                    YourFilesPlanner.Plan(yourPlaces, tokens, now, Protection.Guard())));
            if (mine != _review) return; // the user went back meanwhile
            _safe = safe;
            yours = found;
        }
        catch (Exception ex)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            if (mine != _review) return; // an older review's failure never covers a newer list
            ReviewSummary.Text = t.ReviewFailed(ex.Message); // never fail silently
            return;
        }
        if (_safe.Count == 0 && yours.Files.Count == 0 && yours.Groups.Count == 0 && yours.CopiedFolders.Count == 0)
        {
            ReviewSummary.Text = t.ReviewNothing;
            ShowReview(state: "empty");
            return;
        }
        var rows = ListRows(t, places, _safe, yours, Protection.Guard());
        _choices = rows.Where(r => r.Choosable || r.Group is not null).ToList(); // every copy of a group follows "Keep this one"
        ShowRows(rows);
        _planned = _safe;

        // Which ways can take this batch, and which one is pre-selected (D-040, D-044): the drives and each drive's
        // Recycle Bin are read once; the ways are judged on what is planned now, again at every tick (D-01, inbox 64).
        var sources = _safe.Concat(yours.Files).Concat(yours.Groups.SelectMany(g => (g.Files ?? []).Append(g.KeeperFile))).Select(f => f.Path)
            .Concat(yours.CopiedFolders.SelectMany(g => g.Folders)).Select(p => p[..2].ToUpperInvariant()).Distinct().ToList();
        var (drives, bins) = await Task.Run(() => (Protection.Drives(_windowsDrive),
            (IReadOnlyDictionary<string, BinRoom?>)sources.ToDictionary(d => d, ShellRecycleBin.Room)));
        if (mine != _review) return;
        _drives = drives;
        _bins = bins;
        _userChoseWay = false;
        _remembered = App.State.Settings.Load().RemoveWay;
        _filling = true;
        ShowWays(holding: true, recycle: true, permanent: true);
        WayPermanent.IsChecked = false; // never pre-selected
        RememberWay.IsChecked = _remembered is "holding" or "recycle";
        _filling = false;
        Recompute(); // judges the ways on what is planned and pre-selects (Rejudge)

        var open = places.SelectMany(p => AppsOf.TryGetValue(p.Id, out var apps) ? apps : Array.Empty<(string Process, string Shown)>())
            .Where(a => Running(a.Process)).Select(a => a.Shown).Distinct().ToList();
        AppsOpen.Text = open.Count == 0 ? "" : Texts.Current.AppOpenNote(string.Join(", ", open));
        AppsCard.Visibility = open.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ShowReview(state: "review");
    }

    /// <summary>The list the user reviews: per place a heading line, then every file. Safe places' files are included;
    /// the user's own files are offered one by one (none ticked), duplicates by group with the copy that stays.</summary>
    private static List<ReviewRow> ListRows(TextSet t, IReadOnlyList<CleanupLocation> places, IReadOnlyList<PlannedFile> safe, YourFilesPlanner.Result yours,
        SafetyGuard guard)
    {
        var rows = new List<ReviewRow>(safe.Count + yours.Files.Count + places.Count * 2);
        static string Line(PlannedFile f) => $"{SizeFormat.Bytes(f.Size),10}   {f.Path}";
        static string Shown(PlannedFile f) => ReviewLine.Shown(SizeFormat.Bytes(f.Size), f.Path); // name first (F-06, U-04)
        foreach (var place in places)
        {
            var mine = safe.Where(f => f.PlaceId == place.Id).ToList();
            var offered = yours.Files.Where(f => f.PlaceId == place.Id).ToList();
            var groupsHere = place.Scanner == CleanupCatalog.Duplicates ? yours.Groups.Count + yours.CopiedFolders.Count : 0; // a group may offer only after "Keep this one"
            if (mine.Count + offered.Count + groupsHere == 0) continue;
            rows.Add(new ReviewRow(string.Create(Texts.EnglishFormat, $"{PlaceName(t, place.Id)} · {mine.Count + offered.Count:N0} · {SizeFormat.Bytes(mine.Sum(f => f.Size) + offered.Sum(f => f.Size))}")));
            rows.AddRange(mine.Select(f => new ReviewRow("   " + Line(f), f) { Shown = "   " + Shown(f), Where = ReviewLine.Where(f.Path, f.Root) }));
            if (place.Scanner == CleanupCatalog.Duplicates)
            {
                if (yours.LimitReached) rows.Add(new ReviewRow("   " + t.DuplicateLimit));
                // Copied folders first (inbox 49): one row per copy, one tick box for all its files; the copy that stays
                // and "Keep this one" as for single files.
                foreach (var g in yours.CopiedFolders)
                {
                    var choice = new FolderChoice(g, guard.Refuse, guard.RefuseFolder);
                    rows.Add(new ReviewRow("   " + t.CopiedFolderLine(g.Folders.Count, g.Files.Count, SizeFormat.Bytes(g.Size))));
                    foreach (var folder in g.Folders.OrderBy(f => f == choice.Keeper ? 0 : 1))
                    {
                        var first = g.FilesOf[folder][0];
                        var stands = first with { Path = folder, Size = g.Size, KeepCopy = null, CopyFolder = folder };
                        var why = choice.WhyNot(folder);
                        var head = new ReviewRow($"   {SizeFormat.Bytes(g.Size),10}   {folder}\\  ({t.FolderFiles(g.Files.Count)})", stands, group: g.Id,
                            keeper: folder == choice.Keeper, removable: why is null, whyNot: why is null ? null : WhyNotText(t, why), copied: choice)
                        {
                            // Name first, like files: closed, the name is what tells one copy from another.
                            Inside = g.Files.Count, FoldOf = folder, Shown = "   " + ReviewLine.Shown(SizeFormat.Bytes(g.Size), folder),
                            Where = $"{t.FolderFiles(g.Files.Count)} · {ReviewLine.Where(folder, first.Root)}",
                        };
                        rows.Add(head);
                        // Every file of the copy is in the list under it (inbox 64, D-06), one click away (D-076).
                        rows.AddRange(g.FilesOf[folder].Select(f => new ReviewRow("         " + Line(f) + "   " + t.InCopiedFolder)
                            { Shown = "         " + Shown(f), Where = ReviewLine.Where(f.Path, folder) + "   " + t.InCopiedFolder, Parent = head }));
                    }
                }
                foreach (var g in yours.Groups)
                {
                    // Every copy is listed: the one that stays, those that can be ticked, and those Cetox may never
                    // touch (they say why; "Keep this one" still works on them). Inbox 37.
                    var choice = new DuplicateChoice(g, offered, guard.Refuse);
                    if (!choice.Copies.Any(c => choice.WhyNot(c) is null)) continue;
                    rows.Add(new ReviewRow("   " + t.DuplicateGroupLine(choice.Copies.Count, SizeFormat.Bytes(g.Size))));
                    foreach (var copy in choice.Copies.OrderBy(c => c == choice.Keeper ? 0 : 1))
                    {
                        var file = (g.Files ?? []).Concat(offered).Concat([g.KeeperFile]).First(f => string.Equals(f.Path, copy, StringComparison.OrdinalIgnoreCase));
                        var why = choice.WhyNot(copy);
                        rows.Add(new ReviewRow("   " + Line(file), file with { KeepCopy = copy == choice.Keeper ? null : choice.Keeper }, group: g.Id,
                            keeper: copy == choice.Keeper, removable: why is null, whyNot: why is null ? null : WhyNotText(t, why)) { Shown = "   " + Shown(file), Where = ReviewLine.Where(file.Path, file.Root) });
                    }
                }
            }
            else if (place.Scanner is CleanupCatalog.Leftovers or AdminCatalog.ProgramLeftovers)
            {
                foreach (var folder in offered.GroupBy(f => f.Root, StringComparer.OrdinalIgnoreCase))
                {
                    var head = new ReviewRow(string.Create(Texts.EnglishFormat, $"   {SizeFormat.Bytes(folder.Sum(f => f.Size)),10}   {folder.Key}\\  ({t.FolderFiles(folder.Count())})"), folder: folder.Key, folderHeader: true)
                        {
                            Inside = folder.Count(), FoldOf = folder.Key, Shown = "   " + ReviewLine.Shown(SizeFormat.Bytes(folder.Sum(f => f.Size)), folder.Key),
                            Where = $"{t.FolderFiles(folder.Count())} · {ReviewLine.Where(folder.Key, null)}",
                        };
                    rows.Add(head);
                    rows.AddRange(folder.Select(f => new ReviewRow("      " + Line(f), f, folder: folder.Key)
                        { Shown = "      " + Shown(f), Where = ReviewLine.Where(f.Path, folder.Key), Parent = head }));
                }
            }
            else rows.AddRange(offered.Select(f => new ReviewRow("   " + Line(f), f) { Shown = "   " + Shown(f), Where = ReviewLine.Where(f.Path, f.Root) }));
        }
        return rows;
    }

    /// <summary>
    /// Windows' own places (FR-16): listed by the administrator helper after Windows' prompt (a normal account may not
    /// even look inside them), then deleted for good by the same helper, which waits for the user's decision. Without administrator rights
    /// on this account, a report for IT instead (0.9 plan, section 6).
    /// </summary>
    private async Task ReviewAdmin(TextSet t, IReadOnlyList<CleanupLocation> places)
    {
        var mine = ++_review;
        EndAdminSession();
        _choices = [];
        _safe = [];
        _planned = [];
        DriveRow.Visibility = Visibility.Collapsed; // nothing of a previous normal review stays on screen (review 0.9, 12)
        AppsCard.Visibility = WarnCard.Visibility = Visibility.Collapsed;
        LeftoversNote.Visibility = Visibility.Collapsed;
        ReviewHeading.Text = t.ReviewHeading;
        ReviewList.ItemsSource = null;
        _adminPlaces = places;
        // Every account gets Windows' own prompt (D-056): an administrator says Yes, a standard account asks for an
        // administrator's name and password. Cetox never sees them. No at the prompt: nothing changed, the note for IT.
        if (places.Any(p => p.Id == OldDrivers.PlaceId))
        {
            await ReviewDrivers(t, mine);
            return;
        }
        // Program leftovers go to the Recycle Bin of the account that moves them: on a standard account that would be
        // the administrator's, out of reach, so the helper refuses; say so before any prompt (review 0.10, 4).
        if (places.Any(p => p.Id == AdminCatalog.ProgramLeftovers) && !AdminBridge.CanElevate())
        {
            ShowReview(state: "report");
            ReviewSummary.Text = t.LeftoversNeedAdminAccount + " " + t.AdminReportIntro;
            ReviewList.ItemsSource = AdminReport(t, places).Select(l => new ReviewRow(l)).ToList();
            return;
        }
        ShowReview(state: "listing");
        ReviewSummary.Text = t.AdminListing;
        var found = await AdminBridge.OpenAsync(CancellationToken.None);
        if (mine != _review)
        {
            found.Session?.Dispose(); // the user went back meanwhile: the helper ends, nothing changed
            return;
        }
        if (found.Session is not { } session)
        {
            if (AdminBridge.NothingRan(found.Problem)) ShowAdminReport(t, found.Problem);
            else
            {
                Cetox.Core.Diagnostics.Diag.Problem("admin", "listing: " + (found.Problem ?? "no reason given"));
                ReviewSummary.Text = t.AdminFailed(found.Problem ?? "");
            }
            return;
        }
        var ids = places.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        _adminSession = session;
        var files = session.Files.Where(f => ids.Contains(f.PlaceId)).ToList();
        _adminLeftovers = ids.Contains(AdminCatalog.ProgramLeftovers);
        if (files.Count == 0)
        {
            EndAdminSession();
            ReviewSummary.Text = t.ReviewNothing;
            ShowReview(state: "empty");
            return;
        }
        // Windows' own files are all included; program leftovers are ticked by the user, folder by folder or file by file.
        _safe = _adminLeftovers ? [] : files;
        var rows = ListRows(t, places, _safe, new YourFilesPlanner.Result(_adminLeftovers ? files : [], []), new SafetyGuard([], []));
        _choices = rows.Where(r => r.Choosable).ToList();
        ShowRows(rows);
        _filling = true;
        WayHolding.IsChecked = false;
        // Leftovers go only to the Recycle Bin, so it must have room (review 0.9, 3); the helper checks again.
        var binFits = !_adminLeftovers || files.GroupBy(f => f.Path[..2], StringComparer.OrdinalIgnoreCase)
            .All(g => ShellRecycleBin.Fits(g.Key, g.Sum(f => f.Size), g.Max(f => f.Size)));
        // Each kind has exactly one way (AdminProtocol.Check): only that one is shown, with the sentence why (review
        // F-03, U-01), so nothing looks pre-selected and no choice is shown without words or with a stale reason.
        ShowWays(holding: false, recycle: _adminLeftovers, permanent: !_adminLeftovers);
        WayRecycleText.Text = binFits ? t.WayRecycle : t.WayRecycleNone;
        WayRecycle.IsEnabled = _adminLeftovers && binFits;
        WayPermanent.IsEnabled = !_adminLeftovers;
        WayRecycle.IsChecked = _adminLeftovers && binFits;
        WayPermanent.IsChecked = !_adminLeftovers; // the only way there is, said in WhyText
        WhyText.Text = _adminLeftovers ? (binFits ? t.AdminLeftoversWhy : t.AdminLeftoversNoRoom) : t.AdminWayWhy;
        if (session.LeftOut > 0) WhyText.Text += " " + t.AdminNamesLeftOut(session.LeftOut);
        WhyText.Visibility = Visibility.Visible;
        _filling = false;
        ShowReview(state: "review");
        Recompute();
    }

    /// <summary>The helper that made the list on screen, waiting with administrator rights for the user's decision.</summary>
    private AdminSession? _adminSession;

    /// <summary>Closes the pipe, which ends the helper. Called whenever its list is no longer on screen.</summary>
    private void EndAdminSession()
    {
        _adminSession?.Dispose();
        _adminSession = null;
    }

    /// <summary>Only the ways that apply are shown (review F-03, U-01); the drive choice and "remember" belong to the
    /// normal review only.</summary>
    private void ShowWays(bool holding, bool recycle, bool permanent)
    {
        WayHolding.Visibility = holding ? Visibility.Visible : Visibility.Collapsed;
        WayRecycle.Visibility = recycle ? Visibility.Visible : Visibility.Collapsed;
        WayPermanent.Visibility = permanent ? Visibility.Visible : Visibility.Collapsed;
        RememberWay.Visibility = holding && recycle && permanent ? Visibility.Visible : Visibility.Collapsed;
        if (!holding) DriveRow.Visibility = Visibility.Collapsed;
    }

    /// <summary>Old drivers: Windows' driver store can be read without rights; each package gets its own tick box.</summary>
    private async Task ReviewDrivers(TextSet t, int mine)
    {
        _adminDrivers = true;
        ShowReview(state: "listing");
        ReviewSummary.Text = t.ReviewListing;
        IReadOnlyList<DriverPackage> old;
        try { old = await Task.Run(DriverStore.Old); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            if (mine == _review) ReviewSummary.Text = t.ReviewFailed(ex.Message); // never fail silently
            return;
        }
        if (mine != _review) return;
        if (old.Count == 0)
        {
            ReviewSummary.Text = t.ReviewNothing;
            ShowReview(state: "empty");
            return;
        }
        var infFolder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF");
        var rows = new List<ReviewRow> { new(PlaceName(t, OldDrivers.PlaceId)) };
        rows.AddRange(old.Select(p => new ReviewRow("   " + t.DriverLine(SizeFormat.Bytes(p.Size), p.Original, p.Provider,
                p.Date == DateTime.MinValue ? "?" : p.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), p.Inf),
            new PlannedFile(Path.Join(infFolder, p.Inf), p.Size, p.Date, OldDrivers.PlaceId, infFolder, UserChose: true))));
        _choices = rows.Where(r => r.Choosable).ToList();
        ShowRows(rows);
        _filling = true;
        ShowWays(holding: false, recycle: false, permanent: true); // Windows' own call is the only way (review F-03, U-01)
        WayHolding.IsChecked = WayRecycle.IsChecked = false;
        WayPermanent.IsEnabled = true;
        WayPermanent.IsChecked = true;
        WhyText.Text = t.DriversWhy;
        WhyText.Visibility = Visibility.Visible;
        _filling = false;
        ShowReview(state: "review");
        Recompute();
    }

    private IReadOnlyList<CleanupLocation> _adminPlaces = [];

    /// <summary>"Copy note for IT" (review F-12): the same note as after declining the prompt, copied straight away, with
    /// no administrator prompt at all; for a colleague whose work laptop has no administrator password.</summary>
    private void OnCopyNoteForIt(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        if ((sender as FrameworkElement)?.DataContext is not Group group) return;
        var places = group.Rows.Select(r => r.Item.Location).Where(l => AdminCatalog.Has(l.Id)).ToList();
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, AdminReport(t, places)));
            Status.Text = t.NoteForItCopied;
        }
        catch (System.Runtime.InteropServices.ExternalException) { Status.Text = t.ClipboardBusy; }
    }

    /// <summary>No at Windows' prompt (D-056): nothing changed, and the note for IT to copy.</summary>
    private void ShowAdminReport(TextSet t, string? problem)
    {
        ShowReview(state: "report");
        ReviewSummary.Text = (problem == AdminBridge.Declined ? t.AdminDeclined : t.AdminBlocked((problem ?? "")[Math.Min(AdminBridge.BlockedPrefix.Length, problem?.Length ?? 0)..])) + " " + t.AdminReportIntro;
        ReviewList.ItemsSource = AdminReport(t, _adminPlaces).Select(l => new ReviewRow(l)).ToList();
    }

    /// <summary>What IT needs to know: each place, where it is and how big it is (as far as this account can see).</summary>
    private List<string> AdminReport(TextSet t, IReadOnlyList<CleanupLocation> places)
    {
        var lines = new List<string> { t.AdminReportTitle, "" };
        var tokens = new Dictionary<string, string> { ["Windows"] = Environment.GetFolderPath(Environment.SpecialFolder.Windows) };
        foreach (var place in places)
        {
            var admin = AdminCatalog.Places.FirstOrDefault(p => p.Id == place.Id);
            var item = _rows.FirstOrDefault(r => r.Item.Location.Id == place.Id)?.Item;
            var size = item is { NotReadable: false } ? SizeFormat.Bytes(item.Bytes) : t.SizeNotReadable;
            lines.Add($"- {PlaceName(t, place.Id)} ({size})" + (admin?.OlderThan is null ? "" : $", {t.AdminReportOlder}"));
            if (admin is not null) lines.AddRange(admin.Folders.Concat(admin.Files).Select(f => "    " + AdminCatalog.Expand(f, tokens)));
            else lines.AddRange((item?.Entries ?? []).Select(e => "    " + e.Path)); // old drivers, program leftovers: what the look found
        }
        lines.Add("");
        lines.Add(t.AdminReportHow);
        return lines;
    }

    private void OnCopyReport(object sender, RoutedEventArgs e)
    {
        var text = string.Join(Environment.NewLine, AllRows().Select(o => o.ToString()));
        try
        {
            Clipboard.SetText(text);
            ReviewSummary.Text = Texts.Current.ReportCopied;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            ReviewSummary.Text = Texts.Current.ClipboardBusy; // never fail silently
        }
    }

    /// <summary>Windows' own way for a place Cetox does not remove (Q47 A, review F-01): Storage settings, the Recycle
    /// Bin, or the Downloads folder (opened by Explorer with its full path, never a bare name, review X-06).</summary>
    private void OnRowAction(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Row row) return;
        try
        {
            var start = row.Way switch
            {
                WindowsWay.RecycleBin => new ProcessStartInfo("shell:RecycleBinFolder") { UseShellExecute = true },
                WindowsWay.Downloads => new ProcessStartInfo(System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"))
                {
                    ArgumentList = { System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") },
                },
                _ => new ProcessStartInfo("ms-settings:storagesense") { UseShellExecute = true },
            };
            Process.Start(start)?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            Status.Text = Texts.Current.OpenWayFailed(ex.Message);
        }
    }

    /// <summary>Why a copy has no tick box, in plain words (from the safety guard's reason).</summary>
    private static string WhyNotText(TextSet t, string why) => why switch
    {
        Reasons.ProtectedFolder => t.CopyProtected,
        Reasons.MainFolder => t.CopyIsMainFolder,
        _ => t.CopyNotRemovable(why),
    };

    /// <summary>A tick box in the review list: one file, or a leftover folder (all its files).</summary>
    private void OnReviewTick(object sender, RoutedEventArgs e)
    {
        if (_bulk || sender is not CheckBox { DataContext: ReviewRow row } box) return;
        var on = box.IsChecked == true;
        if (row.Ticked == on) return; // a reused row showing its own state
        row.Ticked = on;
        if (row.IsFolderHeader)
        {
            _bulk = true;
            foreach (var r in _choices.Where(r => r.Folder == row.Folder && !r.IsFolderHeader)) r.Ticked = on;
            _bulk = false;
        }
        Recompute();
    }

    /// <summary>The review's rows; the files of a closed folder are in the list but not on screen (D-076).</summary>
    private void ShowRows(List<ReviewRow> rows)
    {
        _allRows = rows;
        ReviewList.ItemsSource = OnScreen(rows);
    }

    private List<ReviewRow> _allRows = [];

    private static List<ReviewRow> OnScreen(List<ReviewRow> rows) => rows.Where(r => r.Parent is null or { Open: true }).ToList();

    /// <summary>Every row, also those of closed folders: what "Save list" and "Copy" take.</summary>
    private IEnumerable<object> AllRows() => ActButton.Visibility == Visibility.Visible ? _allRows : (ReviewList.ItemsSource as System.Collections.IEnumerable)?.Cast<object>() ?? [];

    private void OnFold(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ReviewRow row }) Fold(row, !row.Open, toButton: true);
    }

    /// <summary>Right opens a folder's row and Left closes it, as in Explorer; on a file inside, Left goes to its folder.</summary>
    private void OnFoldKey(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key is not (System.Windows.Input.Key.Left or System.Windows.Input.Key.Right) || (e.OriginalSource as FrameworkElement)?.DataContext is not ReviewRow row) return;
        var open = e.Key == System.Windows.Input.Key.Right;
        var target = !open && row.Parent is { } parent ? parent : row;
        if (target.Inside == 0 || (target == row && target.Open == open)) return;
        e.Handled = true;
        Fold(target, open, toButton: e.OriginalSource is Button);
    }

    private void Fold(ReviewRow row, bool open, bool toButton)
    {
        // Nothing above the row changes, so the same scroll position keeps it where it was; the keyboard stays on it too.
        var scroller = Inner<ScrollViewer>(ReviewList, _ => true);
        var offset = scroller?.VerticalOffset ?? 0;
        row.Open = open;
        ReviewList.ItemsSource = OnScreen(_allRows);
        ReviewList.UpdateLayout();
        scroller?.ScrollToVerticalOffset(offset);
        ReviewList.UpdateLayout();
        ReviewList.ScrollIntoView(row); // only moves when the row is not in view (Left on a file far below its folder)
        _ = Dispatcher.InvokeAsync(() =>
        {
            if (ReviewList.ItemContainerGenerator.ContainerFromItem(row) is not ListBoxItem item) return;
            if (toButton && Inner<Button>(item, b => Equals(b.Content, row.FoldLabel)) is { } button) button.Focus();
            else item.Focus();
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>The first control of a kind inside another one, as it is drawn.</summary>
    private static T? Inner<T>(DependencyObject from, Func<T, bool> fits) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++)
        {
            var child = VisualTreeHelper.GetChild(from, i);
            if (child is T found && fits(found)) return found;
            if (Inner(child, fits) is { } deeper) return deeper;
        }
        return null;
    }

    /// <summary>"Keep this one" on a duplicate: this copy stays instead; the one that stayed can now be ticked.</summary>
    private void OnKeepThis(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ReviewRow row } || row.Group is not { } group || row.Candidate is not { } chosen) return;
        _bulk = true;
        row.Copied?.Keep(chosen.Path); // a copied folder: its files now name their twins in this copy
        foreach (var r in _choices.Where(r => r.Group == group))
            r.SetKeeper(ReferenceEquals(r, row), chosen.Path);
        _bulk = false;
        Recompute();
    }

    /// <summary>Inbox 70: the cards are centred in what the scroll bar leaves; the floating bar gets the same room, so
    /// both edges line up at any window width, with and without a scroll bar.</summary>
    private void OnMainScroll(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource != MainView) return; // not a list inside a card
        var pad = (Thickness)FindResource("PagePadding");
        var m = SelectionBar.Margin;
        var right = pad.Right + Math.Max(0, MainView.ActualWidth - MainView.ViewportWidth);
        if (Math.Abs(m.Right - right) > 0.1 || Math.Abs(m.Left - pad.Left) > 0.1) SelectionBar.Margin = new Thickness(pad.Left, m.Top, right, m.Bottom);
    }

    private void OnSelectionBarSize(object sender, SizeChangedEventArgs e) => FitUnderBar();

    private void OnSelectionBarShown(object sender, DependencyPropertyChangedEventArgs e) => FitUnderBar();

    /// <summary>Keyboard focus on something behind the floating bar: scrolled up until it is above the bar (review
    /// 0.11, 8; WCAG 2.4.11 focus not hidden).</summary>
    private void OnMainFocus(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is not FrameworkElement element || !SelectionBar.IsVisible) return;
        _ = Dispatcher.InvokeAsync(() =>
        {
            if (!element.IsVisible || !MainView.IsAncestorOf(element)) return;
            var box = element.TransformToAncestor(MainView).TransformBounds(new Rect(element.RenderSize));
            var limit = MainView.ViewportHeight - SelectionBar.ActualHeight - SelectionBar.Margin.Bottom - 8;
            if (box.Bottom > limit) MainView.ScrollToVerticalOffset(MainView.VerticalOffset + box.Bottom - limit);
        }, System.Windows.Threading.DispatcherPriority.Background); // after the list brought it into view
    }

    /// <summary>The warning card must never push the action button or Back out of a small window: the ways get the height
    /// that the heading, the smallest list and the buttons leave, and scroll inside it (helper review 0.13 c, 1).</summary>
    private void OnReviewSize(object sender, SizeChangedEventArgs e)
    {
        var pad = (Thickness)FindResource("PagePadding");
        var room = ActualHeight - pad.Top - pad.Bottom - ReviewHeading.ActualHeight - ReviewTop.ActualHeight - 80 - 12 - ActRow.ActualHeight - 8;
        WayScroll.MaxHeight = Math.Max(60, room);
    }

    /// <summary>The floating bar (inbox 48): the list's bottom margin is the bar's height, so the last card can be
    /// scrolled fully above it; without the bar, the page's normal margin.</summary>
    private void FitUnderBar()
    {
        var pad = (Thickness)FindResource("PagePadding");
        var extra = SelectionBar.IsVisible ? SelectionBar.ActualHeight + SelectionBar.Margin.Bottom + 12 : 0;
        MainContent.Margin = new Thickness(pad.Left, pad.Top, pad.Right, pad.Bottom + extra);
    }

    /// <summary>The plan is the Safe places' files plus every ticked file, each duplicate naming the copy that stays.</summary>
    private void Recompute()
    {
        var t = Texts.Current;
        foreach (var folder in _choices.Where(r => r.Parent is not null).GroupBy(r => r.Parent!))
        {
            var (some, all) = (folder.Count(r => r.Ticked), folder.Count());
            folder.Key.Ticked = some == all; // the closed row always tells the truth about what is inside (review 0.15)
            folder.Key.TickedInside = some == 0 || some == all ? "" : t.TickedInside(some, all);
        }
        var ticked = _choices.Where(r => r.Ticked).SelectMany(r => r.Planned).ToList();
        // One entry per file; a duplicate's entry (naming the copy that stays) wins over the same file ticked as a big
        // old file, so the "one copy stays" check always sees it (review 0.10, 11).
        _planned = _safe.Concat(ticked.OrderBy(f => f.KeepCopy is null ? 1 : 0)).DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList();
        var places = _planned.Select(f => f.PlaceId).Distinct().Count();
        // A file ticked as a big old file may be the copy of a duplicate that stays: never both (Q45 A).
        _keptCopyTicked = DuplicateRules.RemovesAKeptCopy(_planned);
        ReviewSummary.Text = (_planned.Count == 0 ? t.ReviewTickSome : t.ReviewSummary(_planned.Count, SizeFormat.Bytes(_planned.Sum(f => f.Size)), places))
            + (_choices.Count > 0 ? " " + t.YourFilesNote : "");
        var leftovers = _leftovers = _planned.Any(f => f.PlaceId == CleanupCatalog.Leftovers);
        if (!_adminReview) WayPermanent.IsEnabled = !leftovers; // leftovers: holding area or Recycle Bin only (Q46 A)
        if (!_adminReview && leftovers && WayPermanent.IsChecked == true)
        {
            WayPermanent.IsChecked = false;
            if (WayHolding.IsEnabled) WayHolding.IsChecked = true;
            else if (WayRecycle.IsEnabled) WayRecycle.IsChecked = true;
        }
        LeftoversNote.Text = leftovers ? t.LeftoversNoPermanent : "";
        LeftoversNote.Visibility = leftovers ? Visibility.Visible : Visibility.Collapsed;
        if (!_adminReview && !_filling) Rejudge(t);
        UpdateHoldingText();
    }

    private IReadOnlyDictionary<string, BinRoom?> _bins = new Dictionary<string, BinRoom?>();

    /// <summary>
    /// Review D-01 (inbox 64): after every tick the holding area and the Recycle Bin are judged on what is planned
    /// now. A way that no longer fits is switched off (never "Delete permanently" chosen for the user); one that fits
    /// again comes back, without being chosen.
    /// </summary>
    private void Rejudge(TextSet t)
    {
        var judged = WayChooser.Judge(_drives, _windowsDrive, _planned, _bins);
        _preselect = judged.Preselect;
        _filling = true;
        var keep = HoldDrive;
        DriveChoice.Items.Clear();
        foreach (var d in judged.HoldDrives) DriveChoice.Items.Add(d);
        DriveChoice.SelectedItem = keep is not null && judged.HoldDrives.Contains(keep) && _userChoseWay ? keep
            : judged.Preselect.HoldingDrive ?? (keep is not null && judged.HoldDrives.Contains(keep) ? keep : judged.HoldDrives.FirstOrDefault());
        DriveRow.Visibility = judged.HoldDrives.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        WayHolding.IsEnabled = judged.HoldDrives.Count > 0;
        WayRecycle.IsEnabled = judged.RecycleFits;
        WayRecycleText.Text = judged.RecycleFits ? t.WayRecycle : t.WayRecycleNone;
        // The reason always describes the ticked files as they are now (helper review 0.13 b, 2).
        WhyText.Text = judged.Preselect.Why switch
        {
            PreselectWhy.NoOtherDrive => t.WhyNoOtherDrive,
            PreselectWhy.OtherDrivesFull => t.WhyOtherDrivesFull(SizeFormat.Bytes(_planned.Sum(f => f.Size))),
            _ => "", // "nothing fits" and encryption are in the warning card (D-068)
        };
        WhyText.Visibility = WhyText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!_userChoseWay)
        {
            // Until the user picks a way, Cetox's pre-selection follows what is ticked, D-060 first (an encrypted
            // source: the Recycle Bin), then a remembered choice, then the recommended way; never "Delete permanently".
            var way = judged.Preselect.Why == PreselectWhy.EncryptedSource ? RemoveWay.RecycleBin : _remembered switch
            {
                "holding" when judged.HoldDrives.Count > 0 => RemoveWay.HoldingArea,
                "recycle" when judged.RecycleFits => RemoveWay.RecycleBin,
                _ => judged.Preselect.Way,
            };
            WayHolding.IsChecked = way == RemoveWay.HoldingArea && WayHolding.IsEnabled;
            WayRecycle.IsChecked = way == RemoveWay.RecycleBin && WayRecycle.IsEnabled;
            if (WayPermanent.IsChecked == true && way is not null) WayPermanent.IsChecked = false;
        }
        else
        {
            if (WayHolding.IsChecked == true && !WayHolding.IsEnabled) WayHolding.IsChecked = false;
            if (WayRecycle.IsChecked == true && !WayRecycle.IsEnabled) WayRecycle.IsChecked = false;
        }
        _filling = false;
    }

    private static bool Running(string process)
    {
        try
        {
            var found = Process.GetProcessesByName(process);
            foreach (var p in found) p.Dispose();
            return found.Length > 0;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private void OnWay(object sender, RoutedEventArgs e)
    {
        if (!_filling && sender is RadioButton { IsChecked: true }) _userChoseWay = true; // from now on Cetox never re-picks
        UpdateAct();
    }

    /// <summary>The user picked a way himself in this review: Rejudge then only switches off ways that no longer fit.</summary>
    private bool _userChoseWay;

    private string? _remembered;

    private void OnDrive(object sender, SelectionChangedEventArgs e)
    {
        if (_filling) return;
        UpdateHoldingText();
    }

    private string? HoldDrive => DriveChoice.SelectedItem as string;

    private IReadOnlyList<DriveSpace> _drives = [];

    private void UpdateHoldingText()
    {
        var t = Texts.Current;
        WayHoldingText.Text = HoldDrive is { } d
            ? ReviewWords.Holding(t, d, _planned, _leftovers ? Math.Max(30, App.State.HoldingDays) : App.State.HoldingDays) : t.WayHoldingNone;
        UpdateAct();
    }

    /// <summary>D-068: a message that changes what the user should do stands in its own card above the ways, with an icon
    /// and the "worth a look" colours; it follows the ticks, the way and the holding drive.</summary>
    private void UpdateWarning()
    {
        var text = _adminReview ? "" : ReviewWords.Warning(Texts.Current, _drives, _planned, ChosenWay, HoldDrive, _preselect,
            WayRecycle.IsEnabled, _keptCopyTicked);
        if (WarnText.Text != text) WarnText.Text = text;
        WarnCard.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private RemoveWay? ChosenWay =>
        WayHolding.IsChecked == true ? RemoveWay.HoldingArea : WayRecycle.IsChecked == true ? RemoveWay.RecycleBin
        : WayPermanent.IsChecked == true ? RemoveWay.Permanent : null;

    private void UpdateAct()
    {
        UpdateWarning();
        var t = Texts.Current;
        var size = SizeFormat.Bytes(_planned.Sum(f => f.Size));
        if (_planned.Count == 0 || _keptCopyTicked)
        {
            ActButton.Content = _keptCopyTicked ? t.KeptCopyTickedShort : t.ReviewTickSome;
            ActButton.IsEnabled = false;
            return;
        }
        if (_adminReview)
        {
            ActButton.Content = _adminDrivers ? t.ActDrivers(_planned.Count) : _adminLeftovers ? t.ActAdminRecycle(size) : t.ActAdmin(size);
            ActButton.IsEnabled = ChosenWay == (_adminLeftovers ? RemoveWay.RecycleBin : RemoveWay.Permanent);
            return;
        }
        ActButton.Content = ChosenWay switch
        {
            RemoveWay.HoldingArea when HoldDrive is { } d => t.ActHolding(size, d),
            RemoveWay.RecycleBin => t.ActRecycle(size),
            RemoveWay.Permanent => t.ActPermanent(size),
            _ => t.ActChoose,
        };
        ActButton.IsEnabled = ChosenWay is RemoveWay.RecycleBin or RemoveWay.Permanent || (ChosenWay == RemoveWay.HoldingArea && HoldDrive is not null);
    }

    /// <summary>Second review U-08: when the page swaps, the focus goes to what comes next, so the keyboard and a screen
    /// reader go on there. Only when this page had the focus: it is never taken from elsewhere.</summary>
    private void FocusNext(UIElement next)
    {
        if (!IsKeyboardFocusWithin && Keyboard.FocusedElement is not (null or Window)) return;
        _ = Dispatcher.InvokeAsync(() => { if (next.IsVisible && next.IsEnabled) Keyboard.Focus(next); }, System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>Esc is Back, wherever Back is on screen (never while files are worked on).</summary>
    private void OnReviewKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !BackButton.IsVisible || !BackButton.IsEnabled) return;
        e.Handled = true;
        OnBack(sender, e);
    }

    private void OnOpenBin(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("shell:RecycleBinFolder") { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            ReviewSummary.Text = Texts.Current.OpenWayFailed(ex.Message);
        }
    }

    private void ShowReview(string state)
    {
        FocusNext(state switch { "review" => ReviewList, "work" => WorkStop, "result" => ShowWhichButton, _ => BackButton });
        if (MainView.Visibility == Visibility.Visible) _mainOffset = MainView.VerticalOffset;
        MainView.Visibility = Visibility.Collapsed;
        SelectionBar.Visibility = Visibility.Collapsed;
        ReviewView.Visibility = Visibility.Visible;
        var review = state == "review";
        WayPanel.Visibility = WayScroll.Visibility = review ? Visibility.Visible : Visibility.Collapsed; // an empty scroll area has no place on screen (Axe)
        ActButton.Visibility = review ? Visibility.Visible : Visibility.Collapsed;
        SaveListButton.Visibility = review || state == "result" ? Visibility.Visible : Visibility.Collapsed;
        CopyReportButton.Visibility = state == "report" ? Visibility.Visible : Visibility.Collapsed;
        RememberWay.Visibility = _adminReview ? Visibility.Collapsed : Visibility.Visible;
        WorkPanel.Visibility = state == "work" ? Visibility.Visible : Visibility.Collapsed;
        WorkStop.Visibility = state == "work" ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = state == "work" ? Visibility.Collapsed : Visibility.Visible;
        ResultPanel.Visibility = state == "result" ? Visibility.Visible : Visibility.Collapsed;
        // Review U-08: on the result the list is only as tall as its rows (none: no box at all); elsewhere it fills.
        var result = state == "result";
        ListRow.Height = result ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        ListRow.MinHeight = result ? 0 : 80; // lower than before: the warning card must not push the buttons out of view
        ReviewList.MaxHeight = result ? 360 : double.PositiveInfinity;
        ReviewList.Visibility = result && ReviewList.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ShowWhichButton.Visibility = state == "result" ? Visibility.Visible : Visibility.Collapsed;
        UndoButton.Visibility = state == "result" && _lastResult is { Way: RemoveWay.HoldingArea } r && r.Count(Outcome.Done) > 0
            ? Visibility.Visible : Visibility.Collapsed;
        OpenBinButton.Visibility = state == "result" && _lastResult is { Way: RemoveWay.RecycleBin } b && b.Count(Outcome.Done) > 0
            ? Visibility.Visible : Visibility.Collapsed;
        if (review) UpdateAct();
    }

    private void OnSaveList(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { FileName = "cetox-list.txt", DefaultExt = ".txt", Filter = "Text|*.txt" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            File.WriteAllLines(dialog.FileName, AllRows().Select(o => o.ToString() ?? ""));
            ReviewSummary.Text = Texts.Current.ListSaved(dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
            ReviewSummary.Text = Texts.Current.ListSaveFailed(ex.Message); // never fail silently
        }
    }

    private async void OnBack(object sender, RoutedEventArgs e)
    {
        _review++;
        EndAdminSession();
        var after = _lastResult is not null;
        _lastResult = null;
        if (after) foreach (var r in _rows) r.Ticked = false; // after a cleaning, a fresh start: nothing ticked
        ReviewView.Visibility = Visibility.Collapsed;
        MainView.Visibility = Visibility.Visible;
        UpdateTicked();
        // Back to the same place in the list, with the same ticks (inbox 41); after the layout of the shown list.
        var offset = _mainOffset;
        _ = Dispatcher.InvokeAsync(() => MainView.ScrollToVerticalOffset(offset), System.Windows.Threading.DispatcherPriority.Loaded);
        FocusNext(after ? StopButton : ReviewButton.IsEnabled ? ReviewButton : LookButton);
        if (after) await LookAsync(); // the sizes changed: look again
    }

    // ----- Act --------------------------------------------------------------------------------------------------------

    private async void OnAct(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        if (ChosenWay is not { } way || _planned.Count == 0 || _keptCopyTicked) return;
        var leftoversTicked = _planned.Any(f => f.PlaceId == CleanupCatalog.Leftovers);
        if (leftoversTicked && way == RemoveWay.Permanent) return; // never straight to permanent deletion (Q46 A)
        if (!_adminReview && (RememberWay.IsChecked == true || App.State.Settings.Load().RemoveWay is not null)) // review 0.9, 5
        {
            var store = App.State.Settings;
            var settings = store.Load();
            settings.RemoveWay = RememberWay.IsChecked == true ? way switch
            {
                RemoveWay.HoldingArea => "holding",
                RemoveWay.RecycleBin => "recycle",
                _ => settings.RemoveWay, // "delete permanently" is never remembered (D-044)
            } : null;
            store.Save(settings);
        }
        var gate = ActionLock.TryTake(); // one Cetox window at a time works on files (review 0.5, 8)
        if (gate is null)
        {
            ReviewSummary.Text = App.State.UpdateDownloading ? t.UpdateInProgress : t.OtherWindowWorking;
            return;
        }
        if (_adminReview)
        {
            try { await ActAdmin(t); }
            finally { gate.Dispose(); }
            return;
        }
        try
        {
            var drive = way == RemoveWay.HoldingArea ? HoldDrive : null;
            var owner = new System.Windows.Interop.WindowInteropHelper(Window.GetWindow(this)).Handle;
            // The plan is exactly the reviewed list, confirmed by this button (FR-10).
            var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, drive, _planned, DateTimeOffset.Now, Confirmed: true,
                KeepDays: leftoversTicked ? 30 : null); // leftovers stay at least 30 days in the holding area (Q46 A)
            var freeBefore = FreeSpace(plan);
            var binBefore = way == RemoveWay.RecycleBin ? BinItems(plan) : null;
            var extra = new List<string>();
            ShowReview(state: "work");
            WorkBar.Maximum = plan.Files.Count;
            WorkBar.Value = 0;
            WorkText.Text = t.Working(0, plan.Files.Count);
            _work = new CancellationTokenSource();
            var stop = _work.Token;
            ReadyToStop(WorkStop);
            _sayWork = said => WorkText.Text = said;
            var progress = new Progress<int>(done =>
            {
                WorkBar.Value = done;
                if (!stop.IsCancellationRequested) WorkText.Text = t.Working(done, plan.Files.Count);
            });
            string? notStarted = null;
            BatchResult? result = null;
            App.State.Busy++;
            try
            {
                result = await Task.Run<BatchResult?>(() =>
                {
                    var holding = App.State.Holding;
                    // The account's holding folder stays pinned (cannot be renamed or swapped) for the whole batch (second review, 3).
                    using var pin = drive is null ? null : holding.Start(plan);
                    if (drive is not null && pin is null)
                    {
                        // Name the real cause: the list on this PC's own drive, or the holding drive (review D-05).
                        notStarted = holding.TooManyFiles ? t.NotStartedTooMany(plan.Files.Count)
                            : holding.ListNotWritten ? t.NotStartedHoldingList : t.NotStartedHolding(drive);
                        return null;
                    }
                    var runner = new ActionRunner(new FileActions(new ShellRecycleBin(owner), stop: stop), App.State.ActionLog, Protection.Guard());
                    var r = runner.Run(plan, stop, progress);
                    if (drive is not null && !holding.Finish(r, drive, plan.Made)) extra.Add(t.HoldingListNotSaved(drive)); // review 0.5, 1
                    if (binBefore is not null && BinCount.Shortfall(binBefore, ShellRecycleBin.Items, r.Count(Outcome.Done)) is > 0 and var missing)
                    {
                        extra.Add(t.RecycleMaybePermanent(missing)); // review 0.5, 6
                        App.State.ActionLog.Append(ActionLogFormat.Note("recycle-check", plan.Id, DateTimeOffset.Now, [$"bin gained {missing} fewer items than handed over"]));
                    }
                    if (LogReserve.TakeUsed()) extra.Add(t.ReserveUsed); // the drive was full; said, then made again later
                    LogReserve.Make();
                    return r;
                });
            }
            catch (Exception ex)
            {
                Cetox.Core.Diagnostics.Diag.Problem("cleanup", "shown to the user", ex);
                notStarted = t.CleaningFailed(ex.Message); // never fail silently
            }
            finally
            {
                App.State.Busy--;
            }
            _work.Dispose();
            _work = null;
            _lastResult = result;
            ShowResult(t, plan, result, notStarted, freeBefore, extra);
            App.State.NotifyHolding();
        }
        finally
        {
            gate.Dispose(); // released however the method ends (second review, nit)
        }
    }

    /// <summary>Windows' own files: the approved list goes to the administrator helper that made it (no second prompt);
    /// its log lines are written here before it touches a file. Old drivers get their one prompt here.</summary>
    private async Task ActAdmin(TextSet t)
    {
        var way = _adminLeftovers ? RemoveWay.RecycleBin : RemoveWay.Permanent;
        if (ChosenWay != way || _planned.Count == 0) return;
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, null, _planned, DateTimeOffset.Now, Confirmed: true);
        var freeBefore = FreeSpace(plan);
        var binBefore = way == RemoveWay.RecycleBin ? BinItems(plan) : null; // the same account's bin: the helper refuses another's
        ShowReview(state: "work");
        WorkStop.Visibility = Visibility.Collapsed; // the helper's batch is short and cannot be stopped from here
        WorkBar.IsIndeterminate = true;
        WorkText.Text = _adminDrivers ? t.AdminWaiting : t.AdminWorking;
        App.State.Busy++;
        AdminBridge.BatchRun run;
        var restart = false;
        try
        {
            if (_adminDrivers)
            {
                var (outcomes, problem) = await AdminBridge.DriversAsync(_planned.Select(f => Path.GetFileName(f.Path)).ToList(), App.State.ActionLog, CancellationToken.None);
                restart = outcomes?.Any(o => o.NeedsRestart) == true;
                run = outcomes is null ? new AdminBridge.BatchRun(null, problem) : new AdminBridge.BatchRun(new BatchResult(plan.Id, plan.Way,
                    _planned.Select(f => outcomes.FirstOrDefault(o => o.Inf.Equals(Path.GetFileName(f.Path), StringComparison.OrdinalIgnoreCase)) is { } o
                        ? new FileResult(f.Path, f.Size, o.Done ? Outcome.Done : Outcome.Failed, o.Why)
                        : new FileResult(f.Path, f.Size, Outcome.Failed, problem ?? "unknown")).ToList(), Started: true, LogComplete: true), problem);
            }
            else if (_adminSession is { } session) run = await session.RunAsync(plan, App.State.ActionLog);
            else run = new AdminBridge.BatchRun(null, t.AdminListExpired);
        }
        catch (Exception ex)
        {
            run = new AdminBridge.BatchRun(null, ex.Message); // never fail silently
        }
        finally
        {
            App.State.Busy--;
            EndAdminSession(); // one list, one batch
            WorkBar.IsIndeterminate = false;
        }
        if (run.Result is null && AdminBridge.NothingRan(run.Problem))
        {
            ShowAdminReport(t, run.Problem); // nothing changed; the note for IT
            return;
        }
        if (run.Problem is { } said) Cetox.Core.Diagnostics.Diag.Info("admin", "batch: " + said);
        var notStarted = run.Result is not null ? null : t.AdminFailed(run.Problem ?? "");
        var extra = run.Result is not null && run.Problem is { } p && p != AdminBridge.Declined ? new List<string> { t.AdminFailed(p) } : [];
        if (restart) extra.Add(t.DriversRestart);
        if (binBefore is not null && run.Result is { } moved && BinCount.Shortfall(binBefore, ShellRecycleBin.Items, moved.Count(Outcome.Done)) is > 0 and var missing)
        {
            extra.Add(t.RecycleMaybePermanent(missing));
            App.State.ActionLog.Append(ActionLogFormat.Note("recycle-check", plan.Id, DateTimeOffset.Now, [$"bin gained {missing} fewer items than handed over"]));
        }
        _lastResult = run.Result;
        ShowResult(t, plan, run.Result, notStarted, freeBefore, extra);
        App.State.NotifyHolding();
    }

    /// <summary>Items in the Recycle Bin of each drive the batch touches; null when Windows does not say for one.</summary>
    private static Dictionary<string, long>? BinItems(CleanupPlan plan)
    {
        var items = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in plan.Files.Select(f => f.Path[..2]).Distinct(StringComparer.OrdinalIgnoreCase))
            if (ShellRecycleBin.Items(d) is { } n) items[d] = n;
            else return null;
        return items;
    }

    /// <summary>
    /// Runs a restore or removal under the action lock, with the window kept open meanwhile; null (and the reason said
    /// through <paramref name="say"/>) when another Cetox window is working. The progress reporter is made here, on the
    /// window's thread, before the work moves to a background thread, so <paramref name="report"/> always runs on the
    /// window's thread. A reporter made on a background thread updated the window from there, and Windows ended Cetox
    /// (owner's 0.5.0 test, step 9; fixed in 0.5.1).
    /// </summary>
    /// <param name="stopButton">Shown while the work runs; it stops between two files or inside a big one, and what is
    /// left stays held (review P-03).</param>
    private async Task<IReadOnlyList<FileResult>?> Locked(Button stopButton, Func<IProgress<int>, CancellationToken, IReadOnlyList<FileResult>> work, Action<int> report, Action<string> say)
    {
        using var gate = ActionLock.TryTake();
        if (gate is null)
        {
            say(App.State.UpdateDownloading ? Texts.Current.UpdateInProgress : Texts.Current.OtherWindowWorking);
            return null;
        }
        using var stop = new CancellationTokenSource();
        var asked = stop.Token;
        var progress = new Progress<int>(n => { if (!asked.IsCancellationRequested) report(n); }); // on the window's thread: see above
        _work = stop;
        _sayWork = say;
        ReadyToStop(stopButton);
        stopButton.Visibility = Visibility.Visible;
        App.State.Busy++;
        try { return await Task.Run(() => work(progress, stop.Token)); }
        finally
        {
            App.State.Busy--;
            _work = null;
            stopButton.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>The result line of a restore or removal; "nothing done" when the log line could not be written first.</summary>
    private static string Said(IReadOnlyList<FileResult> results, Func<int, int, string> text) =>
        results.Count > 0 && results.All(r => r is { Outcome: Outcome.Stopped, Reason: Reasons.Log })
            ? Texts.Current.NotStartedLog
            : text(results.Count(r => r.Outcome == Outcome.Done), results.Count(r => r.Outcome != Outcome.Done));

    private Action<string>? _sayWork; // the line that tells how the running work goes

    private void OnWorkStop(object sender, RoutedEventArgs e)
    {
        if (_work is not { IsCancellationRequested: false } work) return;
        work.Cancel();
        if (sender is Button button) ShowStopping(button);
        _sayWork?.Invoke(Texts.Current.StoppingNote);
    }

    private static Dictionary<string, long> FreeSpace(CleanupPlan plan)
    {
        var free = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in plan.Files.Select(f => f.Path[..2]).Distinct(StringComparer.OrdinalIgnoreCase))
            try { free[d] = new DriveInfo(d + "\\").AvailableFreeSpace; } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        return free;
    }

    private void ShowResult(TextSet t, CleanupPlan plan, BatchResult? result, string? notStarted, Dictionary<string, long> freeBefore, IReadOnlyList<string> extra)
    {
        var lines = new List<string>();
        if (notStarted is not null) lines.Add(notStarted);
        else if (result is { Started: false }) lines.Add(t.NotStartedLog);
        else if (result is not null)
        {
            var done = result.Count(Outcome.Done);
            var size = SizeFormat.Bytes(result.Bytes(Outcome.Done));
            lines.Add(result.Way switch
            {
                RemoveWay.HoldingArea => t.ResultHeld(done, size, plan.HoldingDrive ?? ""),
                RemoveWay.RecycleBin => t.ResultRecycled(done, size),
                _ => t.ResultDeleted(done, size),
            });
            lines.AddRange(result.LeftLines(t)); // "not where the list says" apart from "changed" (R-05)
            lines.AddRange(CopiedFolderLines(t, plan, result));
            foreach (var (d, before) in freeBefore)
                try { lines.Add(t.FreedMeasured(d, new DriveInfo(d + "\\").AvailableFreeSpace - before)); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
            if (!result.LogComplete) lines.Add(t.LogIncomplete);
        }
        lines.AddRange(extra);
        ResultText.Text = string.Join(Environment.NewLine, lines);
        // The chip: a tick when everything planned went; "worth a look" when something stayed or nothing started.
        var clean = notStarted is null && result is { Started: true, LogComplete: true } && extra.Count == 0
            && result.Files.All(f => f.Outcome == Outcome.Done) && (result.Folders ?? []).All(f => f.Outcome == Outcome.Done);
        ResultChip.Style = (Style)FindResource(clean ? "ChipFine" : "ChipAttention");
        ResultIcon.Data = (Geometry)FindResource(clean ? "IconCheck" : "IconWarning");
        ResultIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, clean ? "Fine" : "Attention");
        ReviewHeading.Text = t.ResultHeading; // "Done": the review's words no longer fit
        ReviewSummary.Text = "";
        // The review list now shows what happened to each file, problems first (Show which).
        ReviewList.ItemsSource = result is null ? null : WhichLines(t, result, problemsOnly: true).Select(l => new ReviewRow(l)).ToList();
        _showAll = false;
        ShowWhichButton.Content = t.ShowWhich;
        ShowReview(state: "result");
    }

    private bool _showAll;

    /// <summary>Per copied folder (inbox 49): how many of its files went, its empty folders, and why anything stayed.</summary>
    private static IEnumerable<string> CopiedFolderLines(TextSet t, CleanupPlan plan, BatchResult result)
    {
        foreach (var copy in plan.Files.Where(f => f.CopyFolder is not null).GroupBy(f => f.CopyFolder!, StringComparer.OrdinalIgnoreCase))
        {
            var paths = copy.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var mine = result.Files.Where(r => paths.Contains(r.Path)).ToList();
            bool Under(FileResult f) => string.Equals(f.Path, copy.Key, StringComparison.OrdinalIgnoreCase)
                || f.Path.StartsWith(copy.Key + "\\", StringComparison.OrdinalIgnoreCase);
            var folders = (result.Folders ?? []).Where(Under).ToList();
            var why = ActionLogFormat.WhyLeft(t, mine.Select(r => new ActionLogFormat.ResultLine(r.Path, r.Size, r.Outcome, r.Reason, r.HeldAt)));
            yield return t.CopiedFolderResult(copy.Key, mine.Count(r => r.Outcome == Outcome.Done), mine.Count,
                folders.Count(f => f.Outcome == Outcome.Done), folders.Count(f => f.Outcome != Outcome.Done), why);
        }
    }

    private static List<string> WhichLines(TextSet t, BatchResult result, bool problemsOnly) =>
        result.Files.Select(f => (f, Folder: false)).Concat((result.Folders ?? []).Select(f => (f, Folder: true)))
            .Where(x => !problemsOnly || x.f.Outcome != Outcome.Done)
            .OrderBy(x => x.f.Outcome == Outcome.Done)
            .Select(x => $"{(x.f.Outcome == Outcome.Done ? t.WayName(result.Way) : BatchResult.LeftWord(t, x.f))}   {x.f.Path}"
                + (x.Folder ? "\\   (" + t.EmptyFolder + ")" : "") + (x.f.Reason is { } r ? "   (" + t.ReasonWords(r) + ")" : ""))
            .ToList();

    private void OnShowWhich(object sender, RoutedEventArgs e)
    {
        if (_lastResult is not { } result) return;
        _showAll = !_showAll;
        ReviewList.ItemsSource = WhichLines(Texts.Current, result, problemsOnly: !_showAll).Select(l => new ReviewRow(l)).ToList();
        ReviewList.Visibility = ReviewList.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ShowWhichButton.Content = _showAll ? Texts.Current.HideWhich : Texts.Current.ShowWhich;
    }

    private async void OnUndo(object sender, RoutedEventArgs e)
    {
        if (_lastResult is not { } result) return;
        // Off before the first wait: neither a second click nor Esc can come between (helper review 0.14, 5).
        UndoButton.IsEnabled = false;
        BackButton.IsEnabled = false;
        try { await UndoAsync(result); }
        finally
        {
            UndoButton.IsEnabled = true;
            BackButton.IsEnabled = true;
        }
    }

    private async Task UndoAsync(BatchResult result)
    {
        var before = ResultText.Text;
        var batch = (await Task.Run(() => App.State.Holding.Batches())).FirstOrDefault(m => m.BatchId == result.BatchId);
        if (batch is null)
        {
            ResultText.Text = before + Environment.NewLine + Texts.Current.UndoNotFound; // never silent (review 0.5, 1)
            return;
        }
        var conflict = ConflictChoice.SelectedItem is ComboBoxItem { Tag: RestoreConflict c } ? c : RestoreConflict.KeepBoth;
        var back = await Locked(WorkStop, (progress, stop) => App.State.Holding.Restore(batch, conflict, progress: progress, stop: stop),
            n => ResultText.Text = before + Environment.NewLine + Texts.Current.Working(n, batch.Files.Count), say => ResultText.Text = before + Environment.NewLine + say);
        if (back is null) return;
        ResultText.Text = before + Environment.NewLine + Said(back, Texts.Current.RestoredResult);
        UndoButton.Visibility = Visibility.Collapsed;
        App.State.NotifyHolding();
    }

    // ----- Holding area and log ---------------------------------------------------------------------------------------

    private async Task ShowHoldingAsync()
    {
        var t = Texts.Current;
        var (batches, expired, away) = await Task.Run(() =>
        {
            var all = App.State.Holding.Batches();
            return (all, App.State.ExpiredHeld(all), App.State.Holding.Unreachable());
        });
        HeldList.ItemsSource = batches.Select(b => new HeldRow(b, t.HoldingBatchLine(b.Made, b.Drive, b.Files.Count, SizeFormat.Bytes(b.Bytes)))).ToList();
        HeldList.Visibility = batches.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        HoldingEmpty.Visibility = batches.Count == 0 && away.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        // Never "nothing is held" while batches wait on a drive that cannot be reached (review D-02); batches found
        // again after a reinstall (D-061) and a recovery that failed (review D-06) are said here too.
        var notes = new List<string>();
        var missing = away.Where(a => !a.DriveThere).ToList();
        var gone = away.Where(a => a.DriveThere).ToList();
        if (missing.Count > 0) notes.Add(t.HoldingUnreachable(missing.Count, string.Join(", ", missing.Select(a => a.Batch.Drive).Distinct(StringComparer.OrdinalIgnoreCase))));
        if (gone.Count > 0) notes.Add(t.HoldingFolderGone(gone.Count, string.Join(", ", gone.Select(a => a.Batch.Drive).Distinct(StringComparer.OrdinalIgnoreCase))));
        _gone = gone.Select(a => a.Batch).ToList();
        HoldingForget.Content = t.ForgetBatches;
        HoldingForget.Visibility = gone.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (App.State.FoundAgain > 0)
        {
            notes.Add(t.HoldingFoundAgain(App.State.FoundAgain));
            App.State.FoundAgain = 0; // shown once
        }
        if (App.State.RecoveryProblem is { } problem) notes.Add(t.RecoveryFailedNote(problem));
        HoldingNotice.Text = string.Join(Environment.NewLine, notes);
        HoldingNotice.Visibility = notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ConflictRow.Visibility = batches.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _expired = expired;
        // The card names each batch it would remove (review D-03); "Show files" on that batch lists its files.
        ExpiredText.Text = expired.Count == 0 ? "" : t.ExpiredCard(expired.Count, SizeFormat.Bytes(expired.Sum(b => b.Bytes)), App.State.HoldingDays)
            + Environment.NewLine + t.ExpiredListHeading + Environment.NewLine
            + string.Join(Environment.NewLine, expired.Select(b => "   " + t.HoldingBatchLine(b.Made, b.Drive, b.Files.Count, SizeFormat.Bytes(b.Bytes))));
        ExpiredCard.Visibility = expired.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (App.State.Reconciled is { Count: > 0 } found)
        {
            var all = found.SelectMany(f => f.Results).ToList();
            ReconciledNote.Text = t.Reconciled(DateTimeOffset.Now, all.Count(r => r.Outcome == Outcome.Done),
                all.Count(r => r.Outcome is not (Outcome.Done or Outcome.Failed)), all.Count(r => r.Outcome == Outcome.Failed));
            ReconciledNote.Visibility = Visibility.Visible;
            App.State.Reconciled = []; // shown once
        }
        if (LogText.Visibility == Visibility.Visible) LogText.Text = LogSummary(t);
    }

    private IReadOnlyList<HoldingManifest> _expired = [];
    private IReadOnlyList<HoldingManifest> _gone = [];

    /// <summary>After a restore or removal (review 0.12, 7): the reserve given up for its log lines is said, and made again.</summary>
    private static string ReserveNote()
    {
        var used = LogReserve.TakeUsed();
        _ = Task.Run(() => LogReserve.Make());
        return used ? " " + Texts.Current.ReserveUsed : "";
    }

    /// <summary>"Forget these batches" (review 0.12, 3): only Cetox's lists of batches it can no longer reach go.</summary>
    private async void OnForgetBatches(object sender, RoutedEventArgs e)
    {
        var listed = _gone;
        if (listed.Count == 0) return;
        HoldingForget.IsEnabled = false;
        try
        {
            var forgotten = await Task.Run(() => listed.Count(b => App.State.Holding.Forget(b)));
            HoldingResult.Text = Texts.Current.BatchesForgotten(forgotten, listed.Count);
        }
        finally { HoldingForget.IsEnabled = true; }
        App.State.NotifyHolding();
    }

    private async void OnExpiredRemove(object sender, RoutedEventArgs e)
    {
        var listed = _expired; // exactly the listed batches (Q36 A), even if another expires meanwhile
        if (listed.Count == 0) return;
        ExpiredRemove.IsEnabled = false;
        var total = listed.Sum(b => b.Files.Count);
        IReadOnlyList<FileResult>? removed;
        try { removed = await Locked(HoldStop, (progress, stop) => App.State.Holding.Remove(listed, progress, stop), Working(total), say => HoldingResult.Text = say); }
        finally { ExpiredRemove.IsEnabled = true; } // also after an error (short review 0.5.1)
        if (removed is null) return;
        HoldingResult.Text = Said(removed, Texts.Current.RemovedResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    /// <summary>"Working: n of total files…" in the holding area's result line while a restore or removal runs.</summary>
    private Action<int> Working(int total) => n => HoldingResult.Text = Texts.Current.Working(n, total);

    private static HeldRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as HeldRow;

    private async void OnRestoreHeld(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        var conflict = ConflictChoice.SelectedItem is ComboBoxItem { Tag: RestoreConflict c } ? c : RestoreConflict.KeepBoth;
        HeldList.IsEnabled = false;
        IReadOnlyList<FileResult>? back;
        try { back = await Locked(HoldStop, (progress, stop) => App.State.Holding.Restore(row.Batch, conflict, progress: progress, stop: stop), Working(row.Batch.Files.Count), say => HoldingResult.Text = say); }
        finally { HeldList.IsEnabled = true; }
        if (back is null) return;
        HoldingResult.Text = Said(back, Texts.Current.RestoredResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    private void OnRemoveHeld(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        row.ShowFiles = true; // the last step lists what goes (review D-03)
        row.Confirm = true;
    }

    private void OnHeldFiles(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) row.ShowFiles = !row.ShowFiles;
    }

    /// <summary>Only the ticked files of one batch come back (review D-03); the rest stay held.</summary>
    private async void OnRestoreSelected(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        var only = row.Files.Where(f => f.Ticked).Select(f => f.Entry.Original).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (only.Count == 0) return;
        var conflict = ConflictChoice.SelectedItem is ComboBoxItem { Tag: RestoreConflict c } ? c : RestoreConflict.KeepBoth;
        HeldList.IsEnabled = false;
        IReadOnlyList<FileResult>? back;
        try { back = await Locked(HoldStop, (progress, stop) => App.State.Holding.Restore(row.Batch, conflict, only, progress, stop), Working(only.Count), say => HoldingResult.Text = say); }
        finally { HeldList.IsEnabled = true; }
        if (back is null) return;
        HoldingResult.Text = Said(back, Texts.Current.RestoredResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    private void OnRemoveHeldNo(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) row.Confirm = false;
    }

    private async void OnRemoveHeldYes(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        HeldList.IsEnabled = false;
        IReadOnlyList<FileResult>? removed;
        try { removed = await Locked(HoldStop, (progress, stop) => App.State.Holding.Remove([row.Batch], progress, stop), Working(row.Batch.Files.Count), say => HoldingResult.Text = say); }
        finally { HeldList.IsEnabled = true; }
        if (removed is null) return;
        HoldingResult.Text = Said(removed, Texts.Current.RemovedResult) + (App.State.Holding.ListSaved ? "" : Texts.Current.ListNotSaved) + ReserveNote();
        App.State.NotifyHolding();
    }

    private void OnShowLog(object sender, RoutedEventArgs e)
    {
        var t = Texts.Current;
        var show = LogText.Visibility != Visibility.Visible;
        LogText.Text = show ? LogSummary(t) : "";
        LogText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        LogStays.Text = t.LogStays; // what stays on the PC is said where the log is shown (helper review 0.13 c, 7)
        LogStays.Visibility = LogText.Visibility;
        LogButton.Content = show ? t.HideLog : t.ShowLog;
        CopyLog.Content = t.CopyLog;
        CopyLog.Visibility = LogText.Visibility;
        LogCopied.Visibility = Visibility.Collapsed;
    }

    /// <summary>The same lines as shown, newest first, hidden like the diagnostic copy.</summary>
    private void OnCopyLog(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(AppState.Hidden(LogSummary(Texts.Current))); // like the diagnostic copy (review X-05)
            LogCopied.Text = Texts.Current.LogCopied;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            LogCopied.Text = Texts.Current.ClipboardBusy; // never silent; the button can be pressed again
        }
        LogCopied.Visibility = Visibility.Visible;
    }

    /// <summary>The log shown inside Cetox (no other program is started, L-01): one line per batch, newest first.</summary>
    internal static string LogSummary(TextSet t)
    {
        var lines = ActionLogFormat.Parse(App.State.ActionLog.ReadAll());
        var started = lines.Where(l => l.Type == "started").GroupBy(l => l.Batch, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        // Notes that tell of something the user should know (review D-06, D-07): a recovery that failed, files left in a
        // holding folder, batches found again, a Recycle Bin that took fewer items, old drivers whose outcome is unknown.
        var closed = lines.Where(l => l.Type == "reconciled").Select(l => l.Batch).ToHashSet(StringComparer.Ordinal);
        var shown = lines.Where(l => l.Type is "finished" or "reconciled" or "startup-off" or "startup-on"
                || ActionLogFormat.ShownNotes.Contains(l.Type) && !(l.Type == OldDrivers.Intention && closed.Contains(l.Batch)))
            .Reverse().Take(200).Select(l =>
        {
            if (ActionLogFormat.ShownNotes.Contains(l.Type))
                return t.NoteLogLine(l.Time, l.Type, (l.Files ?? []).Select(f => f.Path).ToList());
            if (l.Type is "startup-off" or "startup-on") // startup apps turned off or on (FR-14): names only, no paths
            {
                var names = (l.Files ?? []).Select(f => f.Path).ToList();
                return t.StartupLogLine(l.Time, l.Type == "startup-on", names);
            }
            var results = l.Results ?? [];
            var what = l.Type == "finished" ? t.WayName(l.Way ?? RemoveWay.Permanent) : t.ReasonWords(l.Note ?? "");
            if (l.Type == "finished" && started.TryGetValue(l.Batch, out var s) && s.Drive is { } d) what += " " + d;
            var done = results.Count(r => r.Outcome == Outcome.Done);
            var why = ActionLogFormat.WhyLeft(t, results, File.Exists);
            return t.LogLine(l.Time, what, results.Count, string.Create(Texts.EnglishFormat, $"{done:N0} ✓ · {results.Count - done:N0} —") + (why.Length > 0 ? ": " + why : ""));
        }).ToList();
        return shown.Count == 0 ? t.LogEmpty : string.Join(Environment.NewLine, shown);
    }
}

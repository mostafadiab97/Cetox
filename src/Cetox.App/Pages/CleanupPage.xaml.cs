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
    /// <summary>One place in the list. <see cref="Ticked"/> is the user's tick (Safe and "Check first" places with files can be ticked; never by Cetox).</summary>
    public sealed class Row(CleanupItem item, string name, string about, string sizeText, string riskWord, string note, string detail,
        Brush iconBrush, bool canTick, string tickName) : INotifyPropertyChanged
    {
        private bool _ticked;

        public CleanupItem Item { get; } = item;
        public string Name { get; } = name;

        /// <summary>What the place holds and what removing it costs, in one paragraph.</summary>
        public string About { get; } = about;
        public string SizeText { get; } = sizeText;
        public string RiskWord { get; } = riskWord;

        /// <summary>What the user must know at once: folders left alone, a limit, nothing found (never cut off, LOK-15).</summary>
        public string Note { get; } = note;
        public Visibility NoteVisibility => Note.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

        /// <summary>The largest files or the folders, one click away, so that the first places fit on the screen (LOK-14).</summary>
        public string Detail { get; } = detail;
        public Visibility DetailVisibility => Detail.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        public Visibility OpenVisibility => Open ? Visibility.Visible : Visibility.Collapsed;
        public string DetailsLabel => Texts.Current.PlaceDetails;
        public string DetailsName => Texts.Current.PlaceDetailsName(Name, Open);
        public string DetailsId => "Details-" + Item.Location.Id;

        public bool Open
        {
            get => _open;
            set
            {
                _open = value;
                foreach (var changed in new[] { nameof(Open), nameof(OpenVisibility), nameof(DetailsName) }) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(changed));
            }
        }

        private bool _open;

        /// <summary>A line above every place but the first.</summary>
        public Thickness Line { get; set; }
        public Brush IconBrush { get; } = iconBrush;
        public bool CanTick { get; } = canTick;
        public Visibility TickVisibility => CanTick ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NoTickVisibility => CanTick ? Visibility.Collapsed : Visibility.Visible;
        public string TickName { get; } = tickName;
        public string TickId => "Tick-" + Item.Location.Id;

        public bool Ticked
        {
            get => _ticked;
            set { _ticked = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Ticked))); }
        }

        public string Spoken => string.Join(" ", new[] { $"{Name}: {SizeText}, {RiskWord}.", About, Note, WhyNoTick }.Where(p => p.Length > 0));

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
        LookButton.Content = t.CleanupLook;
        StopButton.Content = t.Stop;
        ReviewButton.Content = t.ReviewButton;
        foreach (var c in Tabs) c.Label.Text = t.RiskTile(c.Risk);
        AutomationProperties.SetName(Categories, t.CategoriesName);
        AutomationProperties.SetName(Places, t.CleanupHeading);
        TickedHeading.Text = t.TickedHeading;
        AutomationProperties.SetName(TickedCard, t.TickedHeading);
        AutomationProperties.SetName(HoldingCard, t.HoldingHeading);
        ReviewFirst.Text = t.ReviewFirst;
        NoteForIt.Content = t.CopyNoteForIt;
        PlacesBack.Content = t.PlacesBack;
        CopyLog.Content = t.CopyLog;
        DuplicateSizeLabel.Text = t.DuplicateSizeLabel;
        AutomationProperties.SetName(DuplicateSize, t.DuplicateSizeLabel);
        foreach (var mb in DuplicateSizes.Choices) DuplicateSize.Items.Add(new ComboBoxItem { Content = t.DuplicateSizeChoice(mb), Tag = mb });
        _duplicatesFrom = _lookedFrom = App.State.DuplicatesFromMb;
        DuplicateSize.SelectedIndex = Array.IndexOf(DuplicateSizes.Choices, _duplicatesFrom);
        DuplicateAbout.Text = t.DuplicatesAbout(_duplicatesFrom);
        HoldingHeading.Text = t.HoldingHeading;
        HoldingEmpty.Text = HoldingViewEmpty.Text = t.HoldingEmpty;
        NewestRestore.Content = t.Restore;
        NewestFiles.Content = t.HeldFilesButton;
        ConflictLabel.Text = t.RestoreConflictLabel;
        AutomationProperties.SetName(ConflictChoice, t.RestoreConflictLabel);
        ConflictChoice.Items.Add(new ComboBoxItem { Content = t.RestoreKeepBoth, Tag = RestoreConflict.KeepBoth });
        ConflictChoice.Items.Add(new ComboBoxItem { Content = t.RestoreSkip, Tag = RestoreConflict.Skip });
        ConflictChoice.SelectedIndex = 0;
        AutomationProperties.SetName(HeldList, t.HoldingHeading);
        LogButton.Content = t.ShowLog;
        AutomationProperties.SetName(LogText, t.LogHeading); // never the words of a button (inbox 160)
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
        AutomationProperties.SetName(ResultText, t.ResultName);
        AutomationProperties.SetName(WorkBar, t.ProgressName);
        _windowsDrive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))?.TrimEnd('\\') ?? "C:";
        OpenCategory(CleanupRisk.Safe); // by Cetox: Windows would choose the first tab later and it would count as the user's choice
        ShowCategory();
        UpdateTicked();
        ShowOther(null); // the log is closed at first: the first "Show log" opens it (inbox 156)
        MainPart.IsVisibleChanged += (_, _) => TellReaders();
        Loaded += async (_, _) => await ShowHoldingAsync();
    }

    // ----- The smallest size of single duplicates (DUP-10) --------------------------------------------------------------

    private int _duplicatesFrom, _lookedFrom;

    /// <summary>Everything the last look found, also duplicates of another size than chosen now.</summary>
    private IReadOnlyList<CleanupItem> _found = [];

    private void OnDuplicateSize(object sender, SelectionChangedEventArgs e)
    {
        if (DuplicateSize.SelectedItem is not ComboBoxItem { Tag: int mb } || mb == _duplicatesFrom) return;
        var t = Texts.Current;
        _duplicatesFrom = mb;
        DuplicateAbout.Text = t.DuplicatesAbout(mb);
        var store = App.State.Settings;
        var settings = store.Load();
        settings.DuplicatesFromMb = mb;
        var saved = store.Save(settings);
        // What was found by another size is never shown or ticked as if it were by this one (NEV-06). Choosing the size
        // of the last look again brings its result back.
        if (_found.Count > 0)
        {
            var fits = Fitting(_found);
            Show(fits);
            App.State.SetCleanup(fits, App.State.CleanupStopped, duplicatesLeftOut: OtherSize);
        }
        var note = !saved ? t.SettingsNotSaved : OtherSize ? t.DuplicatesOtherSize(mb) : ""; // never fail silently
        DuplicateNote.Text = note;
        DuplicateNote.Visibility = note.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private bool OtherSize => _lookedFrom != _duplicatesFrom && _found.Any(i => i.Location.Scanner == CleanupCatalog.Duplicates);

    private IReadOnlyList<CleanupItem> Fitting(IReadOnlyList<CleanupItem> items) =>
        _lookedFrom == _duplicatesFrom ? items : items.Where(i => i.Location.Scanner != CleanupCatalog.Duplicates).ToList();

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
        try { away = await Task.Run(App.Pc.AwayUserFolders); }
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("cleanup", "network folders not checked", ex); }
        if (_cancel != look && _cancel is not null) return; // a newer look owns the line
        AwayNote.Text = away.Count == 0 ? "" : t.NotLookedAtAway(string.Join(", ", away));
        AwayNote.Visibility = away.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <param name="afterCleaning">The look after a cleaning never says that nothing was changed (NEV-06, inbox 160).</param>
    public async Task LookAsync(bool afterCleaning = false)
    {
        var t = Texts.Current;
        _cancel?.Cancel();
        ShowOther(null);
        _choseCategory = _complete = false;
        _looking = true;
        var mine = new CancellationTokenSource();
        _cancel = mine;
        LookButton.IsEnabled = false;
        ReadyToStop(StopButton);
        ReviewButton.IsEnabled = false;
        var found = new List<CleanupItem>();
        _found = found;
        _lookedFrom = _duplicatesFrom;
        DuplicateSize.IsEnabled = false; // one look, one size
        DuplicateNote.Visibility = Visibility.Collapsed;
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
            await App.Pc.Cleanup(progress, mine.Token, DuplicateSizes.Bytes(_lookedFrom));
            if (_cancel == mine)
            {
                _complete = true;
                Status.Text = afterCleaning ? t.CleanupDoneAfter(DateTimeOffset.Now) : t.CleanupDone(DateTimeOffset.Now);
            }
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
                DuplicateSize.IsEnabled = true;
                // A button that is turned off loses the focus: after Stop it goes to Look, unless the user moved on.
                if (StopButton.IsKeyboardFocused || (mine.IsCancellationRequested && System.Windows.Input.Keyboard.FocusedElement is null or Window)) LookButton.Focus();
                StopButton.IsEnabled = false;
                StopButton.Content = t.Stop;
                _cancel = null;
                _looking = false;
                App.State.SetCleanup(found, stopped: found.Count < CleanupCatalog.All.Count);
                // LOK-13. A tab the user opened stays: during this look in any case, from before it while it holds something.
                if (!_choseCategory && !(_everChose && found.Any(i => i.Location.Risk == Category && !i.IsEmpty))) OpenCategory(CleanupTabs.OpenAfterLook(found));
                ShowCategory();
                UpdateTicked();
            }
            mine.Dispose();
        }
    }

    private static string PlaceName(TextSet t, string id) => t.PlaceName(id);

    private void Show(IReadOnlyList<CleanupItem> items)
    {
        _shown = items;
        var t = Texts.Current;
        var ticked = _rows.Where(r => r.Ticked).Select(r => r.Item.Location.Id).ToHashSet(StringComparer.Ordinal);
        var open = _rows.Where(r => r.Open).Select(r => r.Item.Location.Id).ToHashSet(StringComparer.Ordinal);
        _rows = items.Where(i => !i.IsEmpty || i.FoldersInUse > 0 || i.Linked > 0 || i.FoldersNotRead > 0 || i.NamesLeftOut > 0 || i.LeftAlone > 0).OrderByDescending(i => i.Bytes).Select(i => ToRow(i, ticked)).ToList();
        foreach (var r in _rows) r.Open = open.Contains(r.Item.Location.Id);
        ShowCategory();
        UpdateTicked();
    }

    // ----- The four categories as tabs (D-084, LOK-13) ------------------------------------------------------------------

    private sealed record Tab(CleanupRisk Risk, TabItem Item, TextBlock Label, TextBlock Figure, TextBlock Ticks);

    private Tab[] Tabs => _tabs ??=
    [
        new(CleanupRisk.Safe, SafeTab, SafeLabel, SafeFigure, SafeTicks), new(CleanupRisk.CheckFirst, CheckTab, CheckLabel, CheckFigure, CheckTicks),
        new(CleanupRisk.YourFiles, YoursTab, YoursLabel, YoursFigure, YoursTicks), new(CleanupRisk.AdminOnly, AdminTab, AdminLabel, AdminFigure, AdminTicks),
    ];

    private Tab[]? _tabs;
    private bool _choseCategory, _everChose, _opening;
    private bool _looking, _complete;

    /// <summary>Whether every place of a category was looked at. While it was not, the page never says "nothing found" (NEV-06).</summary>
    private bool Looked(CleanupRisk risk) => _shown is { } shown && !(risk == CleanupRisk.YourFiles && OtherSize)
        && (_complete || CleanupCatalog.All.Where(l => l.Risk == risk).All(l => shown.Any(i => i.Location.Id == l.Id)));

    private CleanupRisk Category => Tabs.FirstOrDefault(c => c.Item.IsSelected)?.Risk ?? CleanupRisk.Safe;

    private void OpenCategory(CleanupRisk risk)
    {
        _opening = true;
        Tabs.First(c => c.Risk == risk).Item.IsSelected = true;
        _opening = false;
    }

    private void OnCategory(object sender, SelectionChangedEventArgs e)
    {
        if (e.OriginalSource != Categories) return; // a drop-down inside a tab
        e.Handled = true; // the window's menu listens for the same event
        if (!_opening) _choseCategory = _everChose = true;
        // One view for all four: it moves to the open tab, so a screen reader finds it there.
        foreach (var c in Tabs.Where(c => !c.Item.IsSelected && c.Item.Content is not null)) c.Item.Content = null;
        if (Categories.SelectedItem is TabItem { Content: null } tab) tab.Content = CategoryView;
        ShowCategory();
    }

    /// <summary>Only the places of the open category; ticks in the others stay.</summary>
    private void ShowCategory()
    {
        var t = Texts.Current;
        var rows = _rows.Where(r => r.Item.Location.Risk == Category).ToList();
        for (var i = 0; i < rows.Count; i++) rows[i].Line = new Thickness(0, i == 0 ? 0 : 1, 0, 0);
        Places.ItemsSource = rows;
        PlacesCard.Visibility = rows.Count > 0 ? Visibility.Visible : Visibility.Collapsed; // an empty list has no size (accessibility check)
        CategoryEmpty.Text = Looked(Category) ? t.CategoryEmpty : _looking ? t.CategoryLooking : t.CategoryNotLooked;
        CategoryEmpty.Visibility = rows.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        DuplicateCard.Visibility = Category == CleanupRisk.YourFiles ? Visibility.Visible : Visibility.Collapsed;
        NoteForIt.Visibility = Category == CleanupRisk.AdminOnly && rows.Any(r => AdminCatalog.Has(r.Item.Location.Id)) ? Visibility.Visible : Visibility.Collapsed;
        TellReaders();
    }

    private bool _telling;

    /// <summary>Windows keeps a picture of the page for screen readers and does not renew it for a part that was hidden while
    /// it changed: after a second look, or behind the review, a reader found the old list or none. So it is renewed after
    /// every change, once the page is laid out. Costs nothing when no reader runs.</summary>
    private void TellReaders()
    {
        if (_telling) return;
        _telling = true;
        _ = Dispatcher.InvokeAsync(() =>
        {
            _telling = false;
            if (MainPart.IsVisible && System.Windows.Automation.Peers.UIElementAutomationPeer.FromElement(this) is { } page) Renew(page);
        }, System.Windows.Threading.DispatcherPriority.Loaded);

        static void Renew(System.Windows.Automation.Peers.AutomationPeer peer)
        {
            peer.ResetChildrenCache();
            foreach (var child in peer.GetChildren() ?? []) Renew(child);
        }
    }

    /// <summary>Home and End go to the ends of the list, as before; without this the tabs would take them and change the category.</summary>
    private void OnPlacesKey(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Home or Key.End) || e.OriginalSource is TextBox or ComboBox or ComboBoxItem) return;
        if (e.Key == Key.Home) MainView.ScrollToTop();
        else MainView.ScrollToEnd();
        e.Handled = true;
    }

    private void OnDetails(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row }) row.Open = !row.Open;
    }

    // ----- The main part: the places, or the held batches, or the log -----------------------------------------------------

    /// <summary><paramref name="view"/> instead of the places; null: the places.</summary>
    private void ShowOther(FrameworkElement? view)
    {
        HoldingView.Visibility = view == HoldingView ? Visibility.Visible : Visibility.Collapsed;
        LogView.Visibility = view == LogView ? Visibility.Visible : Visibility.Collapsed;
        OtherView.Visibility = view is null ? Visibility.Collapsed : Visibility.Visible;
        Categories.Visibility = view is null ? Visibility.Visible : Visibility.Collapsed;
        OtherHeading.Text = view == LogView ? Texts.Current.LogHeading : Texts.Current.HoldingHeading;
        LogButton.Content = view == LogView ? Texts.Current.HideLog : Texts.Current.ShowLog;
        if (view is null) return;
        MainView.ScrollToTop();
    }

    private void OnPlacesBack(object sender, RoutedEventArgs e)
    {
        var from = LogView.Visibility == Visibility.Visible ? LogButton : NewestFiles;
        ShowOther(null);
        FocusNext(from.IsVisible ? from : LookButton); // where the user came from
    }

    /// <summary>Esc closes the held batches or the log, as it does in the review.</summary>
    private void OnOtherKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        e.Handled = true;
        OnPlacesBack(sender, e);
    }

    /// <summary>Beside the list in a window of the usual size; in a narrow one the two cards stand side by side under it.</summary>
    /// <param name="width">The page's width (the website picture gives its own).</param>
    public void FitSide(double width)
    {
        var narrow = _narrow = width < 860;
        Grid.SetRow(SideView, narrow ? 1 : 0);
        Grid.SetColumn(SideView, narrow ? 0 : 1);
        Grid.SetColumnSpan(SideView, narrow ? 2 : 1);
        Grid.SetColumnSpan(MainView, narrow ? 2 : 1);
        MainView.Margin = new Thickness(0);
        ((FrameworkElement)MainView.Content).Margin = (Thickness)FindResource(narrow ? "PagePadding" : "Space40_32_20_32");
        SideView.Width = narrow ? double.NaN : 320;
        FitEdge();
        Grid.SetColumnSpan(TickedCard, narrow ? 1 : 2);
        Grid.SetColumnSpan(HoldingCard, narrow ? 1 : 2);
        Grid.SetRow(HoldingCard, narrow ? 0 : 1);
        Grid.SetColumn(HoldingCard, narrow ? 1 : 0);
        HoldingCard.Margin = (Thickness)FindResource(narrow ? "Left12" : "Above12");
        // What is ticked and Review always stay in view (LOK-12); only the long parts scroll.
        HoldingScroll.MaxHeight = narrow ? Math.Clamp(ActualHeight * 0.33, 130, 230) : double.PositiveInfinity;
        TickedHeading.Visibility = ReviewFirst.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
        SelectedScroll.MaxHeight = narrow ? 56 : 200;
        // Side by side the cards are equally high, and low: their main buttons stand beside the text (inbox 150).
        FitTicked();
        Grid.SetRow(LogButton, narrow ? 0 : 2);
        Grid.SetColumn(LogButton, narrow ? 1 : 0);
        Grid.SetColumnSpan(LogButton, narrow ? 1 : 2);
        LogButton.Margin = narrow ? (Thickness)FindResource("Left12Below8") : default;
        LogButton.VerticalAlignment = narrow ? VerticalAlignment.Top : VerticalAlignment.Stretch;
        if (narrow) LogButton.Padding = (Thickness)FindResource("Sides8"); // the heading keeps its line
        else LogButton.ClearValue(PaddingProperty);
    }

    /// <summary>Review beside the text in a narrow window, below it otherwise and when the text is a whole sentence.</summary>
    private void FitTicked()
    {
        var beside = _narrow && TickedText.Text.Length <= 40;
        Grid.SetColumnSpan(TickedText, beside ? 1 : 2);
        Grid.SetRow(ReviewButton, beside ? 0 : 1);
        Grid.SetColumn(ReviewButton, beside ? 1 : 0);
        Grid.SetColumnSpan(ReviewButton, beside ? 1 : 2);
        TickedText.Margin = beside ? default : (Thickness)FindResource("Below8");
        ReviewButton.Margin = beside ? (Thickness)FindResource("Left12") : default;
    }

    private bool _narrow;

    /// <summary>Under the list, the cards end where the list ends, with and without its scroll bar (inbox 70).</summary>
    private void FitEdge()
    {
        var m = (Thickness)FindResource(_narrow ? "Space40_12_40_20" : "Space0_32_40_32");
        if (_narrow) m.Right += Math.Max(0, MainView.ActualWidth - MainView.ViewportWidth);
        if (SideCards.Margin != m) SideCards.Margin = m;
    }

    private void OnMainScroll(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource == MainView && e.ViewportWidthChange != 0) FitEdge();
    }

    private void OnPageSize(object sender, SizeChangedEventArgs e)
    {
        FitSide(ActualWidth);
        OnReviewSize(sender, e);
    }

    private Row ToRow(CleanupItem i, IReadOnlySet<string> ticked)
    {
        var t = Texts.Current;
        var words = t.CleanupPlaces.TryGetValue(i.Location.Id, out var w) ? w : new CleanupText(i.Location.Id, "", "");
        var brush = i.Location.Risk switch { CleanupRisk.Safe => "Fine", CleanupRisk.CheckFirst => "Attention", CleanupRisk.YourFiles => "Ink", _ => "Muted" };
        var size = i.NotReadable ? t.SizeNotReadable : $"{SizeFormat.Bytes(i.Bytes)}";
        var detail = string.Join(Environment.NewLine, i.Entries.Take(12).Select(e => e switch
        {
            { Copies: { } c, Size: { } s } => $"{t.CopiesLine(c, SizeFormat.Bytes(s))}   {e.Path}",
            { Size: { } s, Changed: { } d } => $"{SizeFormat.Bytes(s),10}   {e.Path}   ({t.ChangedOn(d.ToLocalTime())})",
            { Size: { } s } => $"{SizeFormat.Bytes(s),10}   {e.Path}",
            _ => e.Path,
        }));
        var notes = new List<string>();
        if (i.FoldersInUse > 0) notes.Add(t.FoldersInUse(i.FoldersInUse));
        if (i.FoldersNotRead > 0) notes.Add(i.Location.Risk == CleanupRisk.AdminOnly ? t.FoldersNotReadAdmin(i.FoldersNotRead) : t.FoldersNotRead(i.FoldersNotRead));
        if (i.LeftAlone > 0) notes.Add(t.DownloadsLeftAlone(i.LeftAlone));
        if (i.NamesLeftOut > 0) notes.Add(t.NamesLeftOut(i.NamesLeftOut));
        if (i.Linked > 0) notes.Add(t.LinkedPlace(i.Linked));
        if (i.LimitReached) notes.Add(t.DuplicateLimit);
        if (detail.Length == 0) // never an empty block (inbox 38)
        {
            if (i.NotReadable) notes.Add(t.PlaceNotReadable);
            else if (i.IsEmpty && i.Linked == 0 && i.FoldersNotRead == 0 && i.LeftAlone == 0) notes.Add(i.Location.Scanner == CleanupCatalog.Duplicates ? t.NoDuplicatesFrom(_lookedFrom) : t.NothingFoundIn(i.Location.Id));
        }
        var canTick = ((PlanBuilder.CanPlan(i.Location) || YourFilesPlanner.Handles(i.Location)) && i.Bytes > 0)
            || (AdminCatalog.Has(i.Location.Id) && (i.Bytes > 0 || i.NotReadable)); // admin places: often not readable without rights
        // A place that holds something but has no tick box says why, and opens Windows' own way where there is one
        // (review F-01, D-059).
        var why = !canTick && !i.IsEmpty && !i.NotReadable && CleanupWays.WhyNot(i.Location) is { } key ? t.NoTickWhy(key) : "";
        var way = why.Length > 0 ? CleanupWays.Way(i.Location) : WindowsWay.None;
        return new Row(i, words.Name, $"{words.Explain} {t.IfRemoved}{words.Loss}", size, t.RiskWord(i.Location.Risk), string.Join(Environment.NewLine, notes), detail,
            (Brush)FindResource(brush), canTick, $"{t.TickPlace(words.Name)}, {size}, {t.RiskWord(i.Location.Risk)}")
        {
            Ticked = canTick && ticked.Contains(i.Location.Id),
            ActionLabel = way == WindowsWay.None ? null : i.Location.Id == "windows-old" ? t.OpenStorageSettings : t.WindowsWayButton(way),
            ActionName = way == WindowsWay.None ? null : i.Location.Id == "windows-old" ? t.OpenStorageName : t.WindowsWayName(way, words.Name),
            Way = way,
            WhyNoTick = why,
        };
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
        FitTicked();
        ReviewButton.IsEnabled = ticked.Count > 0 && _cancel is null;
        if (SelectedList.ItemsSource is not List<Row> listed || !listed.SequenceEqual(ticked))
        {
            SelectedList.ItemsSource = ticked;
            TellReaders();
        }
        SelectedList.Visibility = ticked.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        TickAllSafe.IsEnabled = _rows.Any(r => IsSafeTick(r) && !r.Ticked) || TickAllSafe.IsKeyboardFocused;
        var totals = CleanupSummary.ByRisk(_shown ?? []);
        foreach (var c in Tabs)
        {
            var here = _rows.Where(r => r.Item.Location.Risk == c.Risk).ToList();
            var known = here.Count > 0 || Looked(c.Risk);
            c.Figure.Text = !known ? "–" : SizeFormat.Bytes(totals[c.Risk]);
            c.Ticks.Text = here.Count == 0 ? (Looked(c.Risk) ? t.CategoryNothing : _looking ? t.CategoryLookingShort : t.CategoryNotLookedShort) : t.CategoryTicked(here.Count(r => r.Ticked), here.Any(r => r.CanTick));
            AutomationProperties.SetName(c.Item, t.CategoryName(c.Risk, !known ? "" : c.Figure.Text, c.Ticks.Text));
        }
    }

    private void OnUntickFromSide(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Row row }) return;
        row.Ticked = false;
        UpdateTicked();
        FocusNext(ReviewButton.IsEnabled ? ReviewButton : LookButton); // the pressed button is gone: focus never lost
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
            FitTicked();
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
        ShowReview(ReviewState.Listing);
        ReviewHeading.Text = t.ReviewHeading;
        ReviewSummary.Text = t.ReviewListing;
        ReviewList.ItemsSource = null;
        YourFilesPlanner.Result yours;
        try
        {
            var tokens = CleanupProbe.Tokens();
            var now = DateTimeOffset.Now;
            var from = DuplicateSizes.Bytes(_duplicatesFrom);
            var safePlaces = places.Where(PlanBuilder.CanPlan).ToList();
            var yourPlaces = places.Where(YourFilesPlanner.Handles).ToList();
            var (safe, found) = ExamplePc.Active // website pictures: invented files, nothing on this PC is read
                ? (ExamplePc.Planned(safePlaces), new YourFilesPlanner.Result([], []))
                : await Task.Run(() => (
                    PlanBuilder.Files(safePlaces, tokens, now, running: ProcessProbe.RunningNames(), elsewhere: FileActions.IsElsewhere),
                    YourFilesPlanner.Plan(yourPlaces, tokens, now, Protection.Guard(), duplicatesFrom: from)));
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
            ShowReview(ReviewState.Empty);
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
        var (drives, bins, off) = await Task.Run(() => (Protection.Drives(_windowsDrive),
            (IReadOnlyDictionary<string, BinRoom?>)sources.ToDictionary(d => d, ShellRecycleBin.Room), sources.ToDictionary(d => d, ShellRecycleBin.Off)));
        if (mine != _review) return;
        _lastCopies = new LastCopies(); // what the review before read may have changed since
        _drives = drives;
        _bins = bins;
        _binsOff = off;
        _userChoseWay = false;
        _remembered = App.State.Settings.Load().RemoveWay;
        _filling = true;
        ShowWays(holding: true, recycle: true, permanent: true);
        WayPermanent.IsChecked = false; // never pre-selected
        RememberWay.IsChecked = _remembered is "holding" or "recycle";
        _filling = false;
        Recompute(); // judges the ways on what is planned and pre-selects (Rejudge)

        var open = places.SelectMany(p => CleanupCatalog.AppsOf(p.Id))
            .Where(a => Running(a.Process)).Select(a => a.Shown).Distinct().ToList();
        AppsOpen.Text = open.Count == 0 ? "" : Texts.Current.AppOpenNote(string.Join(", ", open));
        AppsCard.Visibility = open.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ShowReview(ReviewState.Review);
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
            // One by one, each with its date: old downloads (CHK-03) and big old files.
            else rows.AddRange(offered.Select(f => (File: f, Changed: t.ChangedOn(f.ChangedUtc.ToLocalTime()))).Select(x =>
                new ReviewRow($"   {Line(x.File)}   ({x.Changed})", x.File) { Shown = "   " + Shown(x.File), Where = $"{x.Changed} · {ReviewLine.Where(x.File.Path, x.File.Root)}" }));
        }
        return rows;
    }

    /// <summary>The helper that made the list on screen, waiting with administrator rights for the user's decision.</summary>
    private AdminSession? _adminSession;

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

    private IReadOnlyList<CleanupLocation> _adminPlaces = [];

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
    /// Bin.</summary>
    private void OnRowAction(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Row row) return;
        try
        {
            var start = row.Way switch
            {
                WindowsWay.RecycleBin => new ProcessStartInfo("shell:RecycleBinFolder") { UseShellExecute = true },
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
            if (toButton && Inner<Button>(item, b => b.Name == "FoldButton") is { } button) button.Focus();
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

    /// <summary>The warning card must never push the action button or Back out of a small window: the ways get the height
    /// that the heading, the smallest list and the buttons leave, and scroll inside it (helper review 0.13 c, 1).</summary>
    private void OnReviewSize(object sender, SizeChangedEventArgs e)
    {
        var pad = (Thickness)FindResource("PagePadding");
        var room = ActualHeight - pad.Top - pad.Bottom - ReviewHeading.ActualHeight - ReviewTop.ActualHeight - 80 - 12 - ActRow.ActualHeight - 8;
        WayScroll.MaxHeight = Math.Max(60, room);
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
        _planned = PlanBuilder.Together(_safe, ticked);
        var places = _planned.Select(f => f.PlaceId).Distinct().Count();
        // A file ticked as a big old file may be the copy of a duplicate that stays: never both (Q45 A).
        _keptCopyTicked = DuplicateRules.RemovesAKeptCopy(_planned);
        ReviewSummary.Text = (_planned.Count == 0 ? t.ReviewTickSome : t.ReviewSummary(_planned.Count, SizeFormat.Bytes(_planned.Sum(f => f.Size)), places))
            + (_choices.Count > 0 ? " " + t.YourFilesNote : "") + (_choices.Any(r => r.Group is not null) ? " " + t.DuplicatesNote : "");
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
        WatchLastCopies();
        UpdateHoldingText();
    }

    private LastCopies _lastCopies = new();
    private CancellationTokenSource _comparing = new();
    private Task _compared = Task.CompletedTask;

    /// <summary>DUP-11: the card that no copy of ticked files stays. It is there at the tick, from the sizes alone, and says that Cetox
    /// still compares; the contents are read off the window's thread, each file once per review.</summary>
    private void WatchLastCopies()
    {
        _comparing.Cancel();
        if (WorkPanel.IsVisible) return; // the files are going: nothing reads them now
        var t = Texts.Current;
        var maybe = _adminReview || ExamplePc.Active ? [] : LastCopies.MayBe(_planned);
        if (maybe.Count == 0)
        {
            SayLastCopies("");
            return;
        }
        var sizes = maybe.Select(g => g[0].Size).ToHashSet();
        var known = _choices.SelectMany(r => r.Candidate is { } own && r.Copied is null ? r.Planned.Append(own) : r.Planned)
            .Where(f => sizes.Contains(f.Size)).Select(f => (f.Path, f.Size)).Concat(DuplicateCache.KnownOf(sizes)).ToList();
        if (_lastCopies.Remembered(_planned, known) is { } at)
        {
            Say(at);
            return;
        }
        SayLastCopies(t.NoCopyMayStay(LastCopies.Names(t, maybe)));
        var (planned, copies, mine) = (_planned, _lastCopies, _comparing = new CancellationTokenSource());
        var before = _compared;
        _compared = Compare();

        async Task Compare()
        {
            await before; // one reading at a time
            try
            {
                var found = await Task.Run(() => copies.Find(planned, known, mine.Token), mine.Token);
                if (!mine.IsCancellationRequested) Say(found);
            }
            catch (OperationCanceledException) { } // another tick, Back, or the work began
            catch (Exception ex)
            {
                Cetox.Core.Diagnostics.Diag.Problem("cleanup", "ticked files not compared", ex);
                if (!mine.IsCancellationRequested) SayLastCopies(t.NoCopyNotCompared(LastCopies.Names(t, maybe)));
            }
        }

        void Say(IReadOnlyList<IReadOnlyList<PlannedFile>> found)
        {
            var open = _lastCopies.NotCompared(_planned);
            string[] said = [found.Count == 0 ? "" : t.NoCopyStays(LastCopies.Names(t, found)), open.Count == 0 ? "" : t.NoCopyNotCompared(LastCopies.Names(t, open))];
            SayLastCopies(string.Join(Environment.NewLine, said.Where(s => s.Length > 0)));
        }
    }

    private void SayLastCopies(string text)
    {
        if (LastCopyText.Text != text) LastCopyText.Text = text;
        LastCopyCard.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private IReadOnlyDictionary<string, BinRoom?> _bins = new Dictionary<string, BinRoom?>();
    private IReadOnlyDictionary<string, BinOff?> _binsOff = new Dictionary<string, BinOff?>();

    /// <summary>Why the Recycle Bin cannot take the files: a rule, its own settings, or too little room (WAY-07).</summary>
    private static string WhyNoBin(TextSet t, IEnumerable<BinOff?> off) => off.ToList() is var all && all.Contains(BinOff.Rule) ? t.WayRecycleRule
        : all.Contains(BinOff.Setting) ? t.WayRecycleOff : t.WayRecycleNone;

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
        DriveChoice.SelectedItem = judged.HoldDrive(keep, _userChoseWay);
        DriveRow.Visibility = judged.HoldDrives.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        WayHolding.IsEnabled = judged.HoldDrives.Count > 0;
        WayRecycle.IsEnabled = judged.RecycleFits;
        WayRecycleText.Text = judged.RecycleFits ? t.WayRecycle
            : WhyNoBin(t, _planned.Select(f => f.Path[..2].ToUpperInvariant()).Distinct().Select(d => _binsOff.GetValueOrDefault(d)));
        // The reason always describes the ticked files as they are now (helper review 0.13 b, 2).
        WhyText.Text = _planned.Count == 0 ? "" : judged.Preselect.Why switch // with nothing ticked there is no reason to give (WAY-05)
        {
            PreselectWhy.NoOtherDrive => t.WhyNoOtherDrive,
            PreselectWhy.ListNoRoom => t.WhyListNoRoom(SizeFormat.Bytes(HoldingParts.OwnRoom(_planned)), judged.RecycleFits),
            PreselectWhy.OtherDrivesFull => t.WhyOtherDrivesFull(SizeFormat.Bytes(_planned.Sum(f => f.Size))),
            _ => "", // "nothing fits" and encryption are in the warning card (D-068)
        };
        WhyText.Visibility = WhyText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!_userChoseWay)
        {
            // Until the user picks a way, Cetox's pre-selection follows what is ticked, D-060 first (an encrypted
            // source: the Recycle Bin), then a remembered choice, then the recommended way; never "Delete permanently".
            var way = judged.Way(_remembered);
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
        if (_adminReview && ChosenWay is null)
        {
            ActButton.Content = t.ActChoose; // the user selects it, also when it is the only way (WAY-03, D-088)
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
        // When the focused button goes away, Windows gives the focus to the page's entry in the menu: that is still this page (inbox 157).
        if (!IsKeyboardFocusWithin && Keyboard.FocusedElement is not (null or Window or TabItem { IsSelected: true })) return;
        _ = Dispatcher.InvokeAsync(() => { if (next.IsVisible && next.IsEnabled) Keyboard.Focus(next); }, System.Windows.Threading.DispatcherPriority.Input);
    }

    /// <summary>Esc pressed while nothing on this page has the focus (after a click, for example): the window passes it on.</summary>
    public void OnEscape(KeyEventArgs e)
    {
        if (ReviewView.IsVisible) OnReviewKey(this, e);
        else if (OtherView.IsVisible) OnOtherKey(this, e);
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

    /// <summary>What the review sheet shows: the files being listed, nothing to do, the review, a note for IT, the work, the result.</summary>
    private enum ReviewState { Listing, Empty, Review, Report, Work, Result }

    private void ShowReview(ReviewState state)
    {
        FocusNext(state switch { ReviewState.Review => ReviewList, ReviewState.Work => WorkStop, ReviewState.Result => ShowWhichButton, _ => BackButton });
        if (MainPart.Visibility == Visibility.Visible) _mainOffset = MainView.VerticalOffset;
        MainPart.Visibility = Visibility.Collapsed;
        ReviewView.Visibility = Visibility.Visible;
        var review = state == ReviewState.Review;
        WayPanel.Visibility = WayScroll.Visibility = review ? Visibility.Visible : Visibility.Collapsed; // an empty scroll area has no place on screen (Axe)
        ActButton.Visibility = review ? Visibility.Visible : Visibility.Collapsed;
        SaveListButton.Visibility = review || state == ReviewState.Result ? Visibility.Visible : Visibility.Collapsed;
        CopyReportButton.Visibility = state == ReviewState.Report ? Visibility.Visible : Visibility.Collapsed;
        RememberWay.Visibility = _adminReview ? Visibility.Collapsed : Visibility.Visible;
        WorkPanel.Visibility = state == ReviewState.Work ? Visibility.Visible : Visibility.Collapsed;
        WorkStop.Visibility = state == ReviewState.Work ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = state == ReviewState.Work ? Visibility.Collapsed : Visibility.Visible;
        ResultPanel.Visibility = state == ReviewState.Result ? Visibility.Visible : Visibility.Collapsed;
        // Review U-08: on the result the list is only as tall as its rows (none: no box at all); elsewhere it fills.
        var result = state == ReviewState.Result;
        ListRow.Height = result ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        ListRow.MinHeight = result ? 0 : 80; // lower than before: the warning card must not push the buttons out of view
        ReviewList.MaxHeight = result ? 360 : double.PositiveInfinity;
        ReviewList.Visibility = result && ReviewList.Items.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ShowWhichButton.Visibility = state == ReviewState.Result ? Visibility.Visible : Visibility.Collapsed;
        UndoButton.Visibility = state == ReviewState.Result && _lastResult is { Way: RemoveWay.HoldingArea } r && r.Count(Outcome.Done) > 0
            ? Visibility.Visible : Visibility.Collapsed;
        OpenBinButton.Visibility = state == ReviewState.Result && _lastResult is { Way: RemoveWay.RecycleBin } b && b.Count(Outcome.Done) > 0
            ? Visibility.Visible : Visibility.Collapsed;
        if (review) UpdateAct();
    }

    private void OnSaveList(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), FileName = "cetox-list.txt", DefaultExt = ".txt", Filter = Texts.Current.TextFiles + "|*.txt" };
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
        _comparing.Cancel();
        EndAdminSession();
        var after = _lastResult is not null;
        _lastResult = null;
        if (after) foreach (var r in _rows) r.Ticked = false; // after a cleaning, a fresh start: nothing ticked
        ReviewView.Visibility = Visibility.Collapsed;
        MainPart.Visibility = Visibility.Visible;
        UpdateTicked();
        // Back to the same place in the list, with the same ticks (inbox 41); after the layout of the shown list.
        var offset = _mainOffset;
        _ = Dispatcher.InvokeAsync(() => MainView.ScrollToVerticalOffset(offset), System.Windows.Threading.DispatcherPriority.Loaded);
        FocusNext(after ? StopButton : ReviewButton.IsEnabled ? ReviewButton : LookButton);
        if (after) await LookAsync(afterCleaning: true); // the sizes changed: look again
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
        _comparing.Cancel(); // the warning was there from the tick on; nothing reads the files while they go
        try
        {
            var drive = way == RemoveWay.HoldingArea ? HoldDrive : null;
            var owner = new System.Windows.Interop.WindowInteropHelper(Window.GetWindow(this)).Handle;
            // The plan is exactly the reviewed list, confirmed by this button (FR-10).
            var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, drive, _planned, DateTimeOffset.Now, Confirmed: true,
                KeepDays: leftoversTicked ? 30 : null); // leftovers stay at least 30 days in the holding area (Q46 A)
            var freeBefore = new Dictionary<string, long>();
            var extra = new List<string>();
            ShowReview(ReviewState.Work);
            WorkBar.Maximum = plan.Files.Count;
            WorkBar.Value = 0;
            WorkText.Text = t.Working(0, plan.Files.Count);
            _work = new CancellationTokenSource();
            var stop = _work.Token;
            ReadyToStop(WorkStop);
            _sayWork = said => WorkText.Text = said;
            var progress = new Throttled(new Progress<int>(done => // not one message per file (review P-04)
            {
                WorkBar.Value = done;
                if (!stop.IsCancellationRequested) WorkText.Text = t.Working(done, plan.Files.Count);
            }), last: plan.Files.Count);
            await _compared; // the plan is fixed and the work is on screen already: no tick and no Back can come between
            string? notStarted = null;
            var brokeOff = false;
            BatchResult? result = null;
            // What the look could not see is said in the result too (LOK-05, ACT-03).
            var cleaned = plan.Files.Select(f => f.PlaceId).ToHashSet(StringComparer.Ordinal);
            // Places that read the same folders of the user (old downloads, duplicates) count each closed folder once.
            if (_rows.Where(r => cleaned.Contains(r.Item.Location.Id)).GroupBy(r => r.Item.Location.Group == CleanupGroup.YourFiles ? "" : r.Item.Location.Id)
                    .Sum(g => g.Max(r => r.Item.FoldersNotRead)) is > 0 and var unread) extra.Add(t.FoldersNotRead(unread));
            App.State.Busy++;
            try
            {
                result = await Task.Run<BatchResult?>(() =>
                {
                    freeBefore = FreeSpace(plan); // asked here, off the window's thread (review S-04)
                    var binBefore = way == RemoveWay.RecycleBin ? BinItems(plan) : null;
                    var holding = App.State.Holding;
                    var runner = new ActionRunner(new FileActions(new ShellRecycleBin(owner), stop: stop), App.State.ActionLog, Protection.Guard());
                    if ((drive is null ? runner.Run(plan, stop, progress) : holding.Run(plan, runner, stop, progress)) is not { } r)
                    {
                        // Name the real cause: the list on this PC's own drive, or the holding drive (review D-05).
                        notStarted = holding.ListNotWritten ? t.NotStartedHoldingList : t.NotStartedHolding(drive!);
                        return null;
                    }
                    if (drive is not null && !holding.ListSaved) extra.Add(t.HoldingListNotSaved(drive)); // review 0.5, 1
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
                brokeOff = true;
            }
            finally
            {
                App.State.Busy--;
            }
            _work.Dispose();
            _work = null;
            _lastResult = result;
            ShowResult(t, plan, result, notStarted, freeBefore, extra, brokeOff);
            App.State.NotifyHolding();
        }
        finally
        {
            gate.Dispose(); // released however the method ends (second review, nit)
        }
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
        // On the window's thread: see above. The last count need not be said: the result line follows it (review P-04).
        var progress = new Throttled(new Progress<int>(n => { if (!asked.IsCancellationRequested) report(n); }), last: int.MaxValue);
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

    private Action<string>? _sayWork; // the line that tells how the running work goes

    /// <summary>Windows is shutting down or signing the user out (review R-12): stop as with the Stop button, at the next file.</summary>
    public void StopWork() => _work?.Cancel();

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

    /// <summary>What Windows says is free now on each drive, against before the batch.</summary>
    private static IEnumerable<(string Drive, long Bytes)> Freed(Dictionary<string, long> before)
    {
        foreach (var (d, was) in before)
        {
            long now;
            try { now = new DriveInfo(d + "\\").AvailableFreeSpace; } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { continue; }
            yield return (d, now - was);
        }
    }

    private void ShowResult(TextSet t, CleanupPlan plan, BatchResult? result, string? notStarted, Dictionary<string, long> freeBefore, IReadOnlyList<string> extra, bool brokeOff = false)
    {
        var lines = ResultLines.Sheet(t, plan, result, notStarted, Freed(freeBefore), extra);
        ResultText.Text = string.Join(Environment.NewLine, lines);
        // The chip: a tick when everything planned went; "worth a look" when something stayed or nothing started.
        var clean = ResultLines.AllWent(result, notStarted, extra);
        ResultChip.Style = (Style)FindResource(clean ? "ChipFine" : "ChipAttention");
        ResultIcon.Data = (Geometry)FindResource(clean ? "IconCheck" : "IconWarning");
        ResultIcon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, clean ? "Fine" : "Attention");
        ReviewHeading.Text = ResultLines.Heading(t, result, notStarted, brokeOff); // the review's words no longer fit
        ReviewSummary.Text = "";
        // The review list now shows what happened to each file, problems first (Show which).
        ReviewList.ItemsSource = result is null ? null : ResultLines.Which(t, result, problemsOnly: true).Select(l => new ReviewRow(l)).ToList();
        _showAll = false;
        ShowWhichButton.Content = t.ShowWhich;
        ShowReview(ReviewState.Result);
    }

    private bool _showAll;

    private void OnShowWhich(object sender, RoutedEventArgs e)
    {
        if (_lastResult is not { } result) return;
        _showAll = !_showAll;
        ReviewList.ItemsSource = ResultLines.Which(Texts.Current, result, problemsOnly: !_showAll).Select(l => new ReviewRow(l)).ToList();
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
        ResultText.Text = before + Environment.NewLine + ResultLines.Said(Texts.Current, back, Texts.Current.RestoredResult);
        UndoButton.Visibility = Visibility.Collapsed;
        App.State.NotifyHolding();
    }
}

using System.IO;
using Cetox.Core;
using Cetox.Core.Processes;
using Cetox.Core.Reports;
using Cetox.Core.Space;
using Cetox.Core.Startup;
using Cetox.Windows;

namespace Cetox.App;

/// <summary>What the pages have measured so far, shared so the report can include it. Lives only in memory: Cetox
/// keeps no scan results on disk.</summary>
public sealed class AppState
{
    public SpaceScanResult? LastScan { get; set; }
    /// <summary>The startup list as read, with what could not be read; null: not read yet.</summary>
    public StartupReading? StartupRead { get; set; }

    public IReadOnlyList<StartupItem>? Startup => StartupRead?.Items;
    public IReadOnlyList<AppUsage>? Running { get; set; }
    public IReadOnlyList<Cetox.Core.Status.StatusCheck>? Status { get; private set; }

    /// <summary>The opt-in network lines, kept apart so a new status reading never drops them from the report.</summary>
    public IReadOnlyList<Cetox.Core.Status.StatusCheck>? Network { get; set; }

    /// <summary>The last "what could be cleaned" look (0.3), for the report and the Overview.</summary>
    public IReadOnlyList<Cetox.Core.Cleanup.CleanupItem>? Cleanup { get; private set; }

    public event Action? CleanupChanged;

    /// <summary>Raised when the user picks another warning level, so the Overview redraws at once.</summary>
    public event Action? WarnLevelChanged;
    public void NotifyWarnLevel() => WarnLevelChanged?.Invoke();

    /// <summary>The action log of this PC (Q37 A) and the holding area on its drives (0.5).</summary>
    public ActionLogFile ActionLog => _actionLog.Value;

    /// <summary>At the end of the program: the second copy of the log gets a moment.</summary>
    public void FinishLog() { if (_actionLog.IsValueCreated) _actionLog.Value.WaitForCopy(TimeSpan.FromSeconds(3)); }
    private readonly Lazy<ActionLogFile> _actionLog = new(() => App.Pc.ActionLog()); // one object, whichever thread asks first

    public HoldingStore Holding => App.Pc.Holding(ActionLog);

    /// <summary>Operations on files running now (a batch, a restore, a removal): the window does not close meanwhile.</summary>
    public int Busy { get; set; }

    /// <summary>The drive that made the sign-in check open this window (Q61 A); null when the user opened Cetox.</summary>
    public DriveFacts? SignInDrive { get; set; }

    /// <summary>Raised after a batch, a restore or a removal, so the Overview and the Clean up page redraw.</summary>
    public event Action? HoldingChanged;
    public void NotifyHolding() => HoldingChanged?.Invoke();

    public int HoldingDays => Cetox.Core.Actions.HoldingExpiry.Days(Settings.Load().HoldingDays);

    /// <summary>Held batches older than the kept days, read on demand (a few small files).</summary>
    public IReadOnlyList<Cetox.Core.Actions.HoldingManifest> ExpiredHeld(IReadOnlyList<Cetox.Core.Actions.HoldingManifest>? all = null)
    {
        all ??= Holding.Batches();
        var due = Cetox.Core.Actions.HoldingExpiry.Expired(all.Select(m => m.Batch), DateTimeOffset.Now, HoldingDays).Select(b => b.Id).ToHashSet();
        return all.Where(m => due.Contains(m.BatchId)).ToList();
    }

    /// <summary>Batches Cetox stopped in the middle of, worked out at start (shown once on Clean up).</summary>
    public IReadOnlyList<Cetox.Core.Actions.BrokenOff> Reconciled { get; set; } = [];

    /// <summary>What the first window after a start has to say, whatever page it shows (inbox 152, 160).</summary>
    public event Action<IReadOnlyList<string>, bool>? StartNotice;

    /// <param name="aboutCleaning">The notice gets a button that opens Clean up.</param>
    public void NotifyStart(IReadOnlyList<string> lines, bool aboutCleaning) => StartNotice?.Invoke(lines, aboutCleaning);


    /// <summary>An update is downloading and holds the action lock (review 0.12, 2): cleaning says that, not "another window".</summary>
    public bool UpdateDownloading { get; set; }

    /// <summary>Held batches found again at start from the copy beside their files (D-061); shown once.</summary>
    public int FoundAgain { get; set; }

    /// <summary>Why checking earlier cleanings at start failed (review D-06); null when it worked. Shown until it works.</summary>
    public string? RecoveryProblem { get; set; }

    /// <summary>The last look was stopped before the end (the report says so; review 0.3, 14).</summary>
    public bool CleanupStopped { get; private set; }

    /// <summary>The size of duplicates was changed after the look, so its duplicates are not in <see cref="Cleanup"/>.</summary>
    public bool DuplicatesLeftOut { get; private set; }

    public void SetCleanup(IReadOnlyList<Cetox.Core.Cleanup.CleanupItem> items, bool stopped, bool duplicatesLeftOut = false)
    {
        DuplicatesLeftOut = duplicatesLeftOut;
        Cleanup = items;
        CleanupStopped = stopped;
        CleanupChanged?.Invoke();
    }

    /// <summary>Raised (on the window's thread) after each new Windows status reading.</summary>
    public event Action? StatusChanged;

    private Task<IReadOnlyList<Cetox.Core.Status.StatusCheck>>? _statusRead;

    /// <summary>One shared reading for the Overview and the status page: a second caller waits for the running read
    /// instead of starting another (review 0.2, finding 9). <paramref name="again"/> starts a fresh one.</summary>
    public Task<IReadOnlyList<Cetox.Core.Status.StatusCheck>> LoadStatusAsync(bool again)
    {
        if (again || _statusRead is null || _statusRead.IsFaulted) _statusRead = ReadStatusAsync();
        return _statusRead;
    }

    private async Task<IReadOnlyList<Cetox.Core.Status.StatusCheck>> ReadStatusAsync()
    {
        if (App.Pc.Status is not { } read) // the invented Example PC has no Windows status of its own
        {
            Status = [];
            StatusChanged?.Invoke();
            return Status;
        }
        var facts = await read();
        Status = Cetox.Core.Status.StatusPageModel.Build(Texts.Current, facts, App.Pc.Windows());
        StatusChanged?.Invoke();
        return Status;
    }
    public SettingsStore Settings { get; } = SettingsStore.ForCurrentUser();

    // ---------- Space history (0.4) ----------

    private readonly HistoryStore _historyStore = HistoryStore.ForCurrentUser();
    private Cetox.Core.Watch.SpaceHistory? _history;
    private bool _historyUnsaved;

    /// <summary>Loaded on first use; kept on this PC only.</summary>
    public Cetox.Core.Watch.SpaceHistory History => _history ??= ExamplePc.Active ? new() : _historyStore.Load();

    /// <summary>The user's warning level (FR-02).</summary>
    public int WarnPercent => Settings.Load().WarnBelowPercent is { } p && Cetox.Core.Watch.SpaceWarning.Choices.Contains(p) ? p : Cetox.Core.Watch.SpaceWarning.DefaultPercent;

    /// <summary>Notes today's free space of every drive and how much memory is in use now (HWA-01).</summary>
    public void RecordNow(IReadOnlyList<Cetox.Core.DriveFacts> drives)
    {
        if (ExamplePc.Active) return; // nothing of the Example PC is kept
        ReloadHistory();
        _drivesNoted = DateOnly.FromDateTime(DateTime.Now);
        History.Record(drives, DateTimeOffset.Now);
        History.RecordMemory(MemoryNow(), DateTimeOffset.Now);
        _historyUnsaved = !_historyStore.Save(History) && !_historyStore.ReadFailed; // a file only held for a moment is read again next time
    }

    public static MemoryFacts? MemoryNow() => App.Pc.Memory() is { } m ? new MemoryFacts(m.Total, m.Available) : null;

    private System.Windows.Threading.DispatcherTimer? _memoryTimer;
    private DateOnly? _drivesNoted;

    /// <summary>HWA-02: memory is measured every ten minutes while the window is open, never after it closed.</summary>
    public void KeepMeasuringMemory()
    {
        if (ExamplePc.Active || _memoryTimer is not null) return;
        _memoryTimer = new() { Interval = TimeSpan.FromMinutes(10) };
        _memoryTimer.Tick += async (_, _) =>
        {
            if (_drivesNoted != DateOnly.FromDateTime(DateTime.Now)) // open over midnight: the new day gets its free space too (review R-14)
            {
                try { RecordNow(await Task.Run(App.Pc.Drives)); }
                catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("history", "drives not noted", ex); }
                return;
            }
            ReloadHistory();
            History.RecordMemory(MemoryNow(), DateTimeOffset.Now);
            _historyUnsaved = !_historyStore.Save(History) && !_historyStore.ReadFailed;
        };
        _memoryTimer.Start();
    }

    /// <summary>The hardware advice of the last reading, for the page and the report; null before the first one.</summary>
    public IReadOnlyList<Cetox.Core.Hardware.Advice>? Advice { get; private set; }

    /// <summary>Reads the drives and works out the advice (HWA). Never throws: what cannot be read is said in the advice.</summary>
    public async Task<IReadOnlyList<Cetox.Core.Hardware.Advice>> LoadAdviceAsync()
    {
        IReadOnlyList<Cetox.Core.Hardware.DriveForAdvice>? drives = null;
        try { drives = await App.Pc.DrivesForAdvice(); }
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("advice", "drives not read", ex); }
        return Advice = Cetox.Core.Hardware.HardwareAdvisor.All(Texts.Current, History.Memory ?? [], MemoryNow(), DateOnly.FromDateTime(DateTime.Now), drives);
    }

    /// <summary>From how many MB single duplicates are listed (DUP-10).</summary>
    public int DuplicatesFromMb => Cetox.Core.Cleanup.DuplicateSizes.Chosen(Settings.Load().DuplicatesFromMb);

    /// <summary>The file again before adding to it: the sign-in check or another Cetox may have added a day since it was
    /// loaded, and saving the whole older history would drop that (second review O R-16).</summary>
    private void ReloadHistory()
    {
        if (ExamplePc.Active || _historyUnsaved) return; // a full disk: what is only in memory must not be lost
        var now = _historyStore.Load();
        if (!_historyStore.ReadFailed) _history = now;
    }

    /// <summary>Keeps the folder sizes of a finished scan, for "what grew".</summary>
    public void RecordScan(SpaceScanResult scan)
    {
        ReloadHistory();
        History.Record(scan);
        History.Record(App.Pc.Drives(), DateTimeOffset.Now);
        _historyUnsaved = !_historyStore.Save(History) && !_historyStore.ReadFailed; // a file only held for a moment is read again next time
    }
    public Updater Updater { get; } = new();

    /// <summary>The diagnostic log of this account (inbox 50): %LOCALAPPDATA%\Cetox\diagnostics, kept on this PC.</summary>
    public static Cetox.Core.Diagnostics.DiagnosticLog Diagnostics { get; } = new(System.IO.Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "diagnostics"));

    /// <summary>The diagnostic log for "Copy diagnostic log": paths, the user and the PC hidden (inbox 50).</summary>
    public static string DiagnosticCopy() => Hidden(Diagnostics.ReadAll());

    /// <summary>Any text about to leave the PC (a log, a crash record), hidden the one way (review X-05).</summary>
    public static string Hidden(string text) => Cetox.Core.Diagnostics.DiagnosticMask.Mask(Texts.Current, text,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.UserName, Environment.MachineName);

    public static string AppVersion =>
        typeof(AppState).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

    /// <summary>The report as text: the same sections as the PDF, the action log included (review F-10).</summary>
    public string BuildReport(bool hideFileNames = false, bool includePcName = false) =>
        HealthReport.Build(Texts.Current, ReportInputNow(hideFileNames, includePcName), LogForReport());

    private string[]? _reportLog;

    /// <summary>The action log for both reports, hidden like the diagnostic copy; read once and again in
    /// <see cref="CollectForReportAsync"/> on a background thread (the log can be several megabytes).</summary>
    private string[] LogForReport() => _reportLog ?? [Texts.Current.LogReading]; // never read on the window's thread

    /// <summary>The log as shown on the Clean up page. Many megabytes at worst: call it off the window's thread.</summary>
    public string LogSummary(Cetox.Core.TextSet t) => Cetox.Core.Actions.ActionLogFormat.Summary(t, ActionLog.EachWithOlder(), File.Exists);

    private static string[] ReadReportLog() => HealthReport.MaskLog(Texts.Current, App.State.LogSummary(Texts.Current),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.UserName, Environment.MachineName);

    /// <summary>
    /// Review F-10: the report reads the startup list, the running apps and the Windows status itself, so IT gets the
    /// same report whichever pages the user happened to open. A part that cannot be read says so in the report.
    /// </summary>
    public async Task CollectForReportAsync()
    {
        try { StartupRead ??= await Task.Run(App.Pc.Startup); }
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("report", "startup list not read", ex); }
        try { Running ??= await App.Pc.Running(TimeSpan.FromSeconds(1)); }
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("report", "running apps not read", ex); }
        try { if (Status is null) await LoadStatusAsync(again: false); }
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("report", "Windows status not read", ex); }
        if (Advice is null) await LoadAdviceAsync();
        try { _reportLog = await Task.Run(ReadReportLog); } // fresh, after any cleaning since the last report
        catch (Exception ex) { Cetox.Core.Diagnostics.Diag.Problem("report", "action log not read", ex); }
    }

    private ReportInput ReportInputNow(bool hideFileNames, bool includePcName = false) => new(
        AppVersion, DateTimeOffset.Now, App.Pc.Windows(), App.Pc.Drives(),
        LastScan, Startup, Running, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), hideFileNames,
        Status is null && Network is null ? null : [.. Status ?? [], .. Network ?? []], Cleanup, CleanupStopped,
        MemoryNow(),
        includePcName && !ExamplePc.Active ? Environment.MachineName : includePcName ? "EXAMPLE-PC" : null, Advice, DuplicatesLeftOut, StartupRead?.Unread,
        Environment.UserName, Environment.MachineName); // Q60 A: only when ticked

    /// <summary>The PDF report (inbox 42): the same information and privacy as the text report, plus the action log
    /// (scrubbed like "Copy log").</summary>
    public void WritePdfReport(Stream output, bool hideFileNames = false, bool includePcName = false)
    {
        var t = Texts.Current;
        var log = LogForReport();
        byte[]? coconut = null;
        try
        {
            using var s = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/coconut-blue-512.png"))?.Stream;
            if (s is not null)
            {
                using var copy = new MemoryStream();
                s.CopyTo(copy);
                coconut = copy.ToArray();
            }
        }
        catch (IOException) { } // the cover without the picture
        Cetox.Windows.Reports.PdfReport.Write(t, ReportOutline.Build(t, ReportInputNow(hideFileNames, includePcName), log), output, coconut);
    }
}

using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cetox.Core;
using Cetox.Core.Look;
using Cetox.Windows;

namespace Cetox.App;

public partial class App : Application
{
    /// <summary>One window per account (review R-08); held until Cetox ends.</summary>
    private static SingleInstance _instance = null!;

    /// <summary>This PC, or the Example PC: chosen once in <see cref="OnStartup"/>, before anything is read (review S-06).</summary>
    public static PcReaders Pc { get; private set; } = PcReaders.ThisPc;

    public static AppState State { get; } = new();

    /// <summary>The colour mode in use: Light, Dark or HighContrast (<see cref="ThemeRule"/>).</summary>
    public static string Mode { get; private set; } = "";

    /// <summary>The user's choice in the menu: System (follow Windows), Light or Dark (P-001).</summary>
    public static ThemeChoice Choice { get; private set; }

    /// <summary>Raised after the colour file changed while Cetox is open; pages that hand colours to their rows
    /// rebuild them, the glass and the title-bar icon follow.</summary>
    public static event Action? ThemeChanged;

    /// <summary>Which coconut picture fits the mode: "blue" (Light, light contrast theme) or "glow" (Dark, dark contrast
    /// theme). Used by the title-bar icon; the menu and About take theirs from the colour file.</summary>
    public static string CoconutName { get; private set; } = "blue";

    private static string? _forcedTheme;

    /// <summary>"--solid": no glass even where Windows offers it (UI tests photograph both looks).</summary>
    public static bool ForcedSolid { get; private set; }

    /// <summary>
    /// Command line, used by CI as end-to-end checks on the Windows runner (each writes only the file it is given):
    /// "Cetox.exe --report &lt;file&gt;" writes the report (with the startup list and running apps);
    /// "Cetox.exe --selftest &lt;file&gt;" runs the self-test and writes its results; exit code 1 if a test failed.
    /// "--scan &lt;folder&gt;" adds a space scan of that folder: to the report, or, with the window, opens the Space page and scans.
    /// "--theme light|dark" forces a colour mode and "--solid" turns the glass look off (tests and screenshots).
    /// </summary>
    /// <remarks>Until <see cref="_shown"/> an unexpected error ends Cetox (review R-10).</remarks>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Last safety net (review 0.1, finding 2): an unexpected error is shown and the window stays open; it never
        // closes the program silently. Errors of background tasks nobody waited for are marked as seen.
        // An error on a background thread cannot be caught here and ends the program: it is written to crash.log first,
        // and the next start says so (owner's 0.5.0 test, inbox 19).
        // The diagnostic log (inbox 50): on this PC only; "Copy diagnostic log" on About hides paths and names.
        Cetox.Core.Diagnostics.Diag.Use(AppState.Diagnostics);
        Cetox.Core.Diagnostics.Diag.Info("start", $"Cetox {AppState.AppVersion}; options: "
            + string.Join(' ', e.Args.Where(a => a.StartsWith("--", StringComparison.Ordinal))));
        AppDomain.CurrentDomain.UnhandledException += (_, ev) =>
        {
            if (ev.ExceptionObject is not Exception error) return;
            Cetox.Core.Diagnostics.Diag.Problem("crash", ev.IsTerminating ? "closing" : "background", error);
            CrashLog.ForCurrentUser().Write(error, AppState.AppVersion, closing: ev.IsTerminating);
        };
        DispatcherUnhandledException += (_, ev) =>
        {
            ev.Handled = true;
            Cetox.Core.Diagnostics.Diag.Problem("crash", "shown and kept open", ev.Exception);
            CrashLog.ForCurrentUser().Write(ev.Exception, AppState.AppVersion, closing: false);
            // Before the window is there, the program would go on unseen until sign-out (review R-10): it says what happened
            // and ends. The check at sign-in, which nobody started by hand, ends without a box; the next start says it.
            if (!_shown && e.Args.Contains("--watch")) { Shutdown(2); return; }
            MessageBox.Show(Texts.Current.UnexpectedError(ev.Exception.Message), Texts.Current.AppTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            if (!_shown) Shutdown(2);
        };
        TaskScheduler.UnobservedTaskException += (_, ev) =>
        {
            Cetox.Core.Diagnostics.Diag.Problem("crash", "a background task nobody waited for", ev.Exception);
            ev.SetObserved();
        };
        ApplyTheme(e.Args);
        var args = e.Args;
        UseSandbox(args);
        UseExamplePc(args);
        UseTestOffer(args);
        var report = Array.IndexOf(args, "--report");
        var pdf = Array.IndexOf(args, "--report-pdf"); // the PDF report without a window (CI), "--hide-names" as on the page
        var selftest = Array.IndexOf(args, "--selftest");
        var scan = Array.IndexOf(args, "--scan");
        var updates = Array.IndexOf(args, "--check-updates"); // CI: asks for an update and downloads it, installs nothing
        if (report >= 0 || selftest >= 0 || pdf >= 0 || updates >= 0)
        {
            var code = 0;
            try
            {
                if (report >= 0)
                {
                    if (scan >= 0) State.LastScan = await Cetox.Core.Space.SpaceScanner.ScanAsync(Arg(args, scan));
                    await State.CollectForReportAsync(); // startup, running apps, Windows status (review F-10)
                    File.WriteAllText(Arg(args, report), State.BuildReport());
                }
                if (pdf >= 0)
                {
                    await State.CollectForReportAsync();
                    using var file = File.Create(Arg(args, pdf));
                    State.WritePdfReport(file, hideFileNames: args.Contains("--hide-names"));
                }
                if (updates >= 0) File.WriteAllText(Arg(args, updates), await State.Updater.CheckAndDownloadOnlyAsync());
                if (selftest >= 0)
                {
                    var results = await SelfTest.RunAsync(State.Settings.Folder);
                    File.WriteAllText(Arg(args, selftest), SelfTest.Format(Texts.Current, AppState.AppVersion, results));
                    if (results.Any(r => !r.Passed)) code = 1;
                }
            }
            catch (Exception ex)
            {
                code = 2; // any failure gives exit code 2, so CI and scripts see it, and the cause is said (review S-03)
                Cetox.Core.Diagnostics.Diag.Problem("headless", "run without a window failed", ex);
                Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message);
            }
            Shutdown(code);
            return;
        }
        if (Environment.GetEnvironmentVariable("CETOX_UI_TEST") == "1" && args.Contains("--test-start-error"))
            throw new InvalidOperationException("made by a test: an error before the window");
        // Opt-in check at sign-in (FR-02): note the free space; open only when a drive is below the user's level.
        if (!ExamplePc.Active && Environment.ProcessPath is { } exe) SignInCheck.Repair(exe); // a moved copy points the check at itself again
        // One Cetox window per account (review R-08). A later start hands over to the first and ends; "--watch" with a
        // window open only notes the free space. A Cetox that is just closing (a restart) is waited for briefly.
        var watching = Array.IndexOf(args, "--watch") >= 0;
        var uiTest = Environment.GetEnvironmentVariable("CETOX_UI_TEST") == "1"; // tests start Cetox right after closing it
        // A closing Cetox lets go when its window closes, so half a second is enough to wait for a restart (review 0.12, 10).
        _instance = SingleInstance.Take(TimeSpan.FromMilliseconds(watching ? 0 : uiTest ? 20_000 : 500));
        if (!_instance.First)
        {
            // "--watch" with a window open does nothing: the open window keeps the space history (one writer).
            if (!watching) _instance.HandOver(scan >= 0 && scan + 1 < args.Length ? Path.GetFullPath(args[scan + 1]) : null);
            Shutdown(0);
            return;
        }
        if (watching)
        {
            Cetox.Core.Diagnostics.Diag.Info("sign-in", $"check started{AfterDesktop()}; Cetox itself began {SinceStart():0.0} s before this line");
            var drives = Pc.Drives();
            State.RecordNow(drives);
            // Only the Windows drive opens the window: a full USB backup disk is no reason to pop up at every sign-in.
            var system = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))?.TrimEnd('\\') ?? "C:";
            // Q61 A (D-066): below the user's level and below 30 GB, or below 5 GB; not within "Remind me in 7 days".
            var low = drives.FirstOrDefault(d => d.Name.Equals(system, StringComparison.OrdinalIgnoreCase)
                && Cetox.Core.Watch.SpaceWarning.OpensAtSignIn(d, State.WarnPercent, State.Settings.Load().SignInQuietUntil, DateTimeOffset.Now));
            if (low is null)
            {
                Shutdown(0);
                return;
            }
            State.SignInDrive = low;
            State.KeepMeasuringMemory();
        }
        else
        {
            State.RecordNow(Pc.Drives());
            State.KeepMeasuringMemory();
        }
        if (uiTest && Array.IndexOf(args, "--test-sign-in") >= 0) State.SignInDrive = new("C:", 237L << 30, 12L << 30); // screen tests: the notice
        var main = new MainWindow();
        MainWindow = main;
        if (State.SignInDrive is not null)
            main.ContentRendered += (_, _) => Cetox.Core.Diagnostics.Diag.Info("sign-in", $"window shown {SinceStart():0.0} s after Cetox began{AfterDesktop()}");
        main.Show();
        _shown = true;
        main.Closed += (_, _) => _instance.Dispose(); // the next Cetox may start at once, even while this one ends
        _instance.Listen(folder => _ = Dispatcher.InvokeAsync(() =>
        {
            if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal;
            main.Activate();
            if (folder is not null) main.OpenSpaceAndScan(folder);
        }));
        if (scan >= 0 && scan + 1 < args.Length) main.OpenSpaceAndScan(args[scan + 1]);
        // UI tests only (gated like the sandbox): the pointer rule checked inside Cetox, then Cetox ends.
        var pointer = Array.IndexOf(args, "--pointer-check");
        if (pointer >= 0 && pointer + 1 < args.Length && Environment.GetEnvironmentVariable("CETOX_UI_TEST") == "1")
        {
            await PointerCheck.RunAsync(main, Path.GetFullPath(args[pointer + 1]));
            return;
        }
        if (!ExamplePc.Active)
        {
            _ = Task.Run(() => LogReserve.Make()); // room for the log on a full drive later (review D-05)
            await RecoverAsync();
        } // the Example PC never touches the real holding area (review 0.10, 2)
    }

    /// <summary>Windows is shutting down, restarting or signing the user out.</summary>
    public static bool SessionEnds { get; private set; }

    private static readonly TimeSpan StopWithin = TimeSpan.FromSeconds(4);

    /// <summary>Review R-12: files being worked on when Windows ends the session. No box that holds up the shutdown: Cetox
    /// presses Stop, tells Windows why it needs a moment, and lets the running file finish. Windows calls a program stuck
    /// after five seconds, so it waits at most four; what is left then is set right at the next start, as before.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if (e.Cancel) return;
        SessionEnds = true;
        if (State is not { Busy: > 0 } || MainWindow is not MainWindow main) return;
        var window = new System.Windows.Interop.WindowInteropHelper(main).Handle;
        var told = ShutdownBlockReasonCreate(window, Texts.Current.StoppingNote);
        Cetox.Core.Diagnostics.Diag.Info("app", "the session ends while files are worked on: stopping");
        main.Cleanup.StopWork();
        var waited = System.Diagnostics.Stopwatch.StartNew();
        var frame = new System.Windows.Threading.DispatcherFrame(); // the work reports back to this thread, so it must go on
        var look = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        look.Tick += (_, _) => { if (State.Busy == 0 || waited.Elapsed > StopWithin) frame.Continue = false; };
        look.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        look.Stop();
        Cetox.Core.Diagnostics.Diag.Info("app", State.Busy == 0 ? "stopped before the session ended" : "still working when the session ended");
        if (told) ShutdownBlockReasonDestroy(window);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool ShutdownBlockReasonCreate(IntPtr window, string reason);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool ShutdownBlockReasonDestroy(IntPtr window);

    /// <summary>The window has been shown: from now on an unexpected error keeps it open.</summary>
    private bool _shown;

    private static double SinceStart()
    {
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        return (DateTime.Now - me.StartTime).TotalSeconds;
    }

    /// <summary>Item 93: how long after the desktop appeared (Explorer's start in this session), so Windows' own delay for
    /// startup programs and Cetox's share can be told apart in the diagnostic log.</summary>
    private static string AfterDesktop()
    {
        try
        {
            using var me = System.Diagnostics.Process.GetCurrentProcess();
            var began = System.Diagnostics.Process.GetProcessesByName("explorer").Where(p => p.SessionId == me.SessionId).Select(p => p.StartTime).DefaultIfEmpty().Min();
            return began == default ? "" : string.Create(Cetox.Core.Texts.EnglishFormat, $", {(DateTime.Now - began).TotalSeconds:0} s after the desktop appeared");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { return ""; }
    }

    /// <summary>
    /// A cleaning, restore or removal that Cetox stopped in the middle (crash, power cut) is worked out from the disk
    /// (0.5), after the window is shown so a big batch never delays it (second review, 4). Under the action lock: a
    /// second Cetox window never reconciles what the first one is running (review 0.5, 8). Any error is logged and
    /// never keeps the window from working (second review, 5); the next start tries again.
    /// </summary>
    private static async Task RecoverAsync()
    {
        using var gate = ActionLock.TryTake();
        if (gate is null) return;
        try
        {
            await Task.Run(() => State.ActionLog.KeepHistory()); // before anything is concluded from the log or written to it (inbox 71)
            State.Reconciled = await Task.Run(() => State.Holding.Reconcile());
            // At once: the log counts it as said from here on, whatever fails below (ACT-06).
            if (State.Reconciled.Count > 0) State.NotifyStart(State.Reconciled.Select(r => r.Line(Cetox.Core.Texts.Current)).ToList(), aboutCleaning: true);
            // Batches held before an uninstall, found again from the copy beside their files (D-061, review R-01).
            State.FoundAgain = await Task.Run(() => State.Holding.FindAgain().Count);
            await Task.Run(State.ActionLog.PutAsideIfLarge); // now, so that no cleaning waits for a large log (ACT-10)
            if (State.Reconciled.Count > 0 || State.FoundAgain > 0) State.NotifyHolding();
        }
        catch (Exception ex)
        {
            // Never only in the file (review D-06): the Clean up page says so too.
            State.RecoveryProblem = ex.Message;
            Cetox.Core.Diagnostics.Diag.Problem("recovery", "failed at start", ex);
            State.ActionLog.Append(Cetox.Core.Actions.ActionLogFormat.Note("recovery-failed", "-", DateTimeOffset.Now, [ex.GetType().Name + ": " + ex.Message]));
            State.NotifyHolding();
        }
    }

    /// <summary>The second copy of the log gets a moment to be finished; otherwise the next start makes up for it.</summary>
    protected override void OnExit(ExitEventArgs e)
    {
        State?.FinishLog();
        base.OnExit(e);
    }

    /// <summary>"--test-update version notes-file", only with CETOX_UI_TEST=1: the update banner with a made-up offer.</summary>
    private static void UseTestOffer(string[] args)
    {
        var i = Array.IndexOf(args, "--test-update");
        if (i < 0 || i + 2 >= args.Length || Environment.GetEnvironmentVariable("CETOX_UI_TEST") != "1") return;
        string? notes;
        try { notes = System.IO.File.ReadAllText(args[i + 2]); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { notes = null; }
        Cetox.App.MainWindow.TestOffer = new UpdateCheck(UpdateState.Available, args[i + 1], Notes: Cetox.Core.Updates.UpdateRules.NotesForBanner(notes));
    }

    /// <summary>
    /// "--example-pc" (website pictures, D-055, inbox 35): the pages show the invented Example PC instead of this PC.
    /// A hidden test switch, like "--theme": in no menu and no user document, and only with CETOX_UI_TEST=1 like the
    /// sandbox. In this mode nothing can be changed (no action log line is ever written, so no action runs).
    /// </summary>
    private static void UseExamplePc(string[] args)
    {
        if (!args.Contains("--example-pc") || Environment.GetEnvironmentVariable("CETOX_UI_TEST") != "1") return;
        ExamplePc.Active = true;
        Pc = ExamplePc.Readers;
    }

    /// <summary>
    /// "--sandbox &lt;folder&gt;" (UI tests only): every user-folder token points into that folder, so the end-to-end test
    /// cleans generated files and never the runner's real ones. Refused unless all three hold (review 0.5, S2): the test
    /// runner set CETOX_UI_TEST=1 for this process, the folder lies inside the user's own temporary folder, and it holds
    /// the marker file the test writes (".cetox-sandbox"). A shortcut alone can never switch it on.
    /// </summary>
    private static void UseSandbox(string[] args)
    {
        var i = Array.IndexOf(args, "--sandbox");
        if (i < 0 || i + 1 >= args.Length) return;
        if (Environment.GetEnvironmentVariable("CETOX_UI_TEST") != "1") return;
        var folder = Path.GetFullPath(args[i + 1]);
        if (!Cetox.Core.Actions.SafetyGuard.Inside(folder, Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\'))) return;
        if (!File.Exists(Path.Join(folder, ".cetox-sandbox"))) return;
        var real = CleanupProbe.Tokens();
        CleanupProbe.SandboxTokens = new Dictionary<string, string>(real, StringComparer.OrdinalIgnoreCase)
        {
            ["UserProfile"] = folder,
            ["Downloads"] = Path.Join(folder, "Downloads"),
            ["LocalAppData"] = Path.Join(folder, "AppData", "Local"),
            ["AppData"] = Path.Join(folder, "AppData", "Roaming"),
            ["Temp"] = Path.Join(folder, "AppData", "Local", "Temp"),
        };
    }

    private static string Arg(string[] args, int index) =>
        index + 1 < args.Length ? args[index + 1] : throw new ArgumentException(args[index] + " needs a file name.");

    /// <summary>First colour mode at start: reads "--theme" and "--solid" and the saved choice (order in ThemeRule).</summary>
    private void ApplyTheme(string[] args)
    {
        _forcedTheme = Array.IndexOf(args, "--theme") is var i && i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        ForcedSolid = Array.IndexOf(args, "--solid") >= 0;
        Choice = ThemeRule.Parse(State.Settings.Load().Theme);
        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(new ResourceDictionary()); // the colour file, set by RefreshTheme
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("Theme/Styles.xaml", UriKind.Relative) });
        RefreshTheme();
    }

    /// <summary>
    /// Works out the colour mode again (high contrast, "--theme", the user's choice, Windows' app mode) and, when it
    /// changed, swaps the colour file: every colour is a dynamic resource, so the open window repaints at once, no
    /// restart (owner's 0.4.0 test, step 2). Called at start, when Windows' settings change and when the user picks a
    /// mode in the menu.
    /// </summary>
    public static void RefreshTheme()
    {
        var mode = ThemeRule.Mode(SystemParameters.HighContrast, _forcedTheme, Choice, WindowsProbe.AppsUseDarkMode());
        if (mode == Mode) return;
        var resources = Current.Resources;
        resources.MergedDictionaries[0] = new ResourceDictionary { Source = new Uri($"Theme/{mode}.xaml", UriKind.Relative) };
        resources.Remove("Logo");
        resources.Remove("BannerLogo");
        // High contrast (D-039, inbox 10, 11): on a light contrast theme the blue coconut, on a dark one the glowing
        // coconut (the file's default).
        if (mode == ThemeRule.HighContrast && IsLight(SystemColors.WindowColor))
        {
            resources["Logo"] = new BitmapImage(new Uri("pack://application:,,,/Assets/coconut-blue-128.png"));
            resources["BannerLogo"] = new BitmapImage(new Uri("pack://application:,,,/Assets/coconut-blue-512.png"));
        }
        CoconutName = mode == ThemeRule.Light || (mode == ThemeRule.HighContrast && IsLight(SystemColors.WindowColor)) ? "blue" : "glow";
        var first = Mode.Length == 0;
        Mode = mode;
        if (!first) ThemeChanged?.Invoke();
    }

    /// <summary>The user picked System, Light or Dark in the menu: remembered in settings.json and shown at once.
    /// Returns false when the choice could not be saved (the caller says so; never silent).</summary>
    public static bool SetChoice(ThemeChoice choice)
    {
        Choice = choice;
        RefreshTheme();
        var store = State.Settings;
        var settings = store.Load();
        settings.Theme = ThemeRule.Store(choice);
        return store.Save(settings);
    }

    private static bool IsLight(Color c) => 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B > 127.5;
}

using System.IO;
using System.Windows;
using Cetox.Core;
using Cetox.Windows;

namespace Cetox.App;

public partial class App : Application
{
    public static AppState State { get; } = new();

    /// <summary>
    /// Command line, used by CI as end-to-end checks on the Windows runner (each writes only the file it is given):
    /// "Cetox.exe --report &lt;file&gt;" writes the report (with the startup list and running apps);
    /// "Cetox.exe --selftest &lt;file&gt;" runs the self-test and writes its results; exit code 1 if a test failed.
    /// "--scan &lt;folder&gt;" adds a space scan of that folder: to the report, or, with the window, opens the Space page and scans.
    /// </summary>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Last safety net (review 0.1, finding 2): an unexpected error is shown and the window stays open; it never
        // closes the program silently. Errors of background tasks nobody waited for are marked as seen.
        DispatcherUnhandledException += (_, ev) =>
        {
            ev.Handled = true;
            MessageBox.Show(Texts.Current.UnexpectedError(ev.Exception.Message), Texts.Current.AppTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        TaskScheduler.UnobservedTaskException += (_, ev) => ev.SetObserved();
        ApplyTheme(e.Args);
        var args = e.Args;
        var report = Array.IndexOf(args, "--report");
        var selftest = Array.IndexOf(args, "--selftest");
        var scan = Array.IndexOf(args, "--scan");
        if (report >= 0 || selftest >= 0)
        {
            var code = 0;
            try
            {
                if (report >= 0)
                {
                    if (scan >= 0) State.LastScan = await Cetox.Core.Space.SpaceScanner.ScanAsync(Arg(args, scan));
                    State.Startup = StartupProbe.Read();
                    State.Running = await ProcessProbe.MeasureAsync(TimeSpan.FromSeconds(1));
                    File.WriteAllText(Arg(args, report), State.BuildReport());
                }
                if (selftest >= 0)
                {
                    var results = await SelfTest.RunAsync(State.Settings.Folder);
                    File.WriteAllText(Arg(args, selftest), SelfTest.Format(Texts.Current, AppState.AppVersion, results));
                    if (results.Any(r => !r.Passed)) code = 1;
                }
            }
            catch (Exception)
            {
                code = 2; // any failure gives exit code 2, so CI and scripts see it
            }
            Shutdown(code);
            return;
        }
        // Opt-in check at sign-in (FR-02): note the free space; open only when a drive is below the user's level.
        if (Environment.ProcessPath is { } exe) SignInCheck.Repair(exe); // a moved copy points the check at itself again
        if (Array.IndexOf(args, "--watch") >= 0)
        {
            var drives = WindowsProbe.ReadDrives();
            State.RecordDrives(drives);
            // Only the Windows drive opens the window: a full USB backup disk is no reason to pop up at every sign-in.
            var system = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))?.TrimEnd('\\') ?? "C:";
            if (!drives.Any(d => d.Name.Equals(system, StringComparison.OrdinalIgnoreCase) && Cetox.Core.Watch.SpaceWarning.IsBelow(d, State.WarnPercent)))
            {
                Shutdown(0);
                return;
            }
        }
        else
        {
            State.RecordDrives(WindowsProbe.ReadDrives());
        }
        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        if (scan >= 0 && scan + 1 < args.Length) main.OpenSpaceAndScan(args[scan + 1]);
    }

    private static string Arg(string[] args, int index) =>
        index + 1 < args.Length ? args[index + 1] : throw new ArgumentException(args[index] + " needs a file name.");

    /// <summary>Colour mode: Windows high contrast always wins (the user's own colours, accessibility); otherwise
    /// "--theme light|dark" (tests and screenshots), otherwise the app mode chosen in Windows settings.</summary>
    private void ApplyTheme(string[] args)
    {
        var asked = Array.IndexOf(args, "--theme") is var i && i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        var mode = SystemParameters.HighContrast ? "HighContrast"
            : asked is "dark" ? "Dark"
            : asked is "light" ? "Light"
            : WindowsProbe.AppsUseDarkMode() ? "Dark" : "Light";
        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"Theme/{mode}.xaml", UriKind.Relative) });
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("Theme/Styles.xaml", UriKind.Relative) });
    }
}

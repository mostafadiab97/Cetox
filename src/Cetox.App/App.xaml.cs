using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cetox.Core;
using Cetox.Windows;

namespace Cetox.App;

public partial class App : Application
{
    public static AppState State { get; } = new();

    /// <summary>The colour mode in use: Light, Dark or HighContrast.</summary>
    public static string Mode { get; private set; } = "Light";

    /// <summary>"--solid": no glass even where Windows offers it (UI tests photograph both looks).</summary>
    public static bool ForcedSolid { get; private set; }

    /// <summary>
    /// Command line, used by CI as end-to-end checks on the Windows runner (each writes only the file it is given):
    /// "Cetox.exe --report &lt;file&gt;" writes the report (with the startup list and running apps);
    /// "Cetox.exe --selftest &lt;file&gt;" runs the self-test and writes its results; exit code 1 if a test failed.
    /// "--scan &lt;folder&gt;" adds a space scan of that folder: to the report, or, with the window, opens the Space page and scans.
    /// "--theme light|dark" forces a colour mode and "--solid" turns the glass look off (tests and screenshots).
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
        Mode = mode;
        ForcedSolid = Array.IndexOf(args, "--solid") >= 0;
        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"Theme/{mode}.xaml", UriKind.Relative) });
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("Theme/Styles.xaml", UriKind.Relative) });
        // High contrast (D-039): light tile and glowing coconut on a dark contrast theme (the file's default), dark tile
        // and blue coconut on a light one.
        if (mode == "HighContrast" && IsLight(SystemColors.WindowColor))
        {
            Resources["Logo"] = new BitmapImage(new Uri("pack://application:,,,/Assets/tile-dark-108.png"));
            Resources["BannerLogo"] = new BitmapImage(new Uri("pack://application:,,,/Assets/coconut-blue-512.png"));
        }
    }

    private static bool IsLight(Color c) => 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B > 127.5;
}

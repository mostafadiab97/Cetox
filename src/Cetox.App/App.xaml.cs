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
        ApplyTheme();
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
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                code = 2;
            }
            Shutdown(code);
            return;
        }
        var main = new MainWindow();
        MainWindow = main;
        main.Show();
        if (scan >= 0 && scan + 1 < args.Length) main.OpenSpaceAndScan(args[scan + 1]);
    }

    private static string Arg(string[] args, int index) =>
        index + 1 < args.Length ? args[index + 1] : throw new ArgumentException(args[index] + " needs a file name.");

    /// <summary>Windows high-contrast mode: use the user's system colours instead of the Cetox theme (accessibility).</summary>
    private void ApplyTheme()
    {
        var theme = SystemParameters.HighContrast ? "ThemeHighContrast.xaml" : "Theme.xaml";
        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(theme, UriKind.Relative) });
    }
}

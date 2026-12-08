using System.IO;
using System.Windows;
using Cetox.Core;

namespace Cetox.App;

public partial class App : Application
{
    /// <summary>
    /// "Cetox.exe --report &lt;file&gt;" writes the smoke-test report to that file and exits without a window.
    /// CI uses it as the end-to-end check on the Windows runner. It writes only the file the caller names.
    /// </summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args;
        var i = Array.IndexOf(args, "--report");
        if (i >= 0)
        {
            var code = 0;
            try
            {
                if (i + 1 >= args.Length) throw new ArgumentException("--report needs a file name.");
                File.WriteAllText(args[i + 1], BuildReport());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                code = 2;
            }
            Shutdown(code);
            return;
        }
        new MainWindow().Show();
    }

    internal static string AppVersion =>
        typeof(App).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

    internal static string BuildReport() =>
        SmokeReport.Build(Texts.Current, AppVersion, DateTimeOffset.Now, WindowsProbe.ReadWindows(), WindowsProbe.ReadDrives());
}

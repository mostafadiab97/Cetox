using System.Diagnostics;
using System.Globalization;
using System.Text;
using Cetox.Core;
using Cetox.Core.Space;

namespace Cetox.Windows;

public sealed record SelfTestResult(string Name, bool Passed, string Detail, TimeSpan Elapsed);

/// <summary>
/// The in-product self-test (engineering rule): each part of Cetox runs once on this PC and reports pass or fail with a
/// timing, so the owner can paste numbers into the chat. It reads only; the space test scans a small folder Cetox
/// creates under its own data folder and deletes again.
/// </summary>
public static class SelfTest
{
    public static async Task<IReadOnlyList<SelfTestResult>> RunAsync(string dataFolder, CancellationToken cancel = default)
    {
        var results = new List<SelfTestResult>
        {
            Run("Windows facts", () => { var w = WindowsProbe.ReadWindows(); return w.Build is null ? throw new InvalidOperationException("no build number") : $"build {w.Build}"; }),
            Run("Drives", () => { var d = WindowsProbe.ReadDrives(); return d.Count == 0 ? throw new InvalidOperationException("no fixed drive") : $"{d.Count} fixed drives"; }),
            Run("Startup list", () => $"{StartupProbe.Read().Count} items"),
            Run("Space scan (test folder)", () => ScanTestFolder(dataFolder)),
        };
        // CI proves that a failing check is reported as one (second review T-07); never outside the screen tests.
        if (Environment.GetEnvironmentVariable("CETOX_UI_TEST") == "1" && Environment.GetEnvironmentVariable("CETOX_TEST_SELFTEST_FAIL") == "1")
            results.Add(Run("A check that must fail", () => throw new InvalidOperationException("on purpose")));
        var watch = Stopwatch.StartNew();
        try
        {
            var apps = await ProcessProbe.MeasureAsync(TimeSpan.FromMilliseconds(500), cancel).ConfigureAwait(false);
            results.Add(new("Running apps", apps.Count > 0, $"{apps.Count} programs", watch.Elapsed));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            results.Add(new("Running apps", false, ex.GetType().Name, watch.Elapsed));
        }
        return results;
    }

    public static string Format(TextSet t, string appVersion, IReadOnlyList<SelfTestResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine(t.SelfTestTitle);
        sb.AppendLine($"{t.ReportVersion}: {appVersion}");
        foreach (var r in results)
            sb.AppendLine($"  {(r.Passed ? t.Passed : t.Failed),-7} {r.Name}: {r.Detail} ({r.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture)} ms)");
        return sb.ToString();
    }

    private static SelfTestResult Run(string name, Func<string> test)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            return new(name, true, test(), watch.Elapsed);
        }
        catch (Exception ex)
        {
            // A self-test reports every failure instead of stopping at the first one.
            return new(name, false, ex.GetType().Name + ": " + ex.Message, watch.Elapsed);
        }
    }

    private static string ScanTestFolder(string dataFolder)
    {
        var folder = Path.Join(dataFolder, "selftest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(folder, "sub"));
        try
        {
            File.WriteAllBytes(Path.Join(folder, "a.bin"), new byte[1000]);
            File.WriteAllBytes(Path.Join(folder, "sub", "b.bin"), new byte[3000]);
            var r = SpaceScanner.Scan(folder);
            if (r.Root.Size != 4000 || r.Root.FileCount != 2 || r.BiggestFiles[0].Size != 3000)
                throw new InvalidOperationException($"expected 4000 bytes in 2 files, got {r.Root.Size} in {r.Root.FileCount}");
            return "4000 bytes in 2 files, as expected";
        }
        finally
        {
            Directory.Delete(folder, recursive: true); // only the folder this test created
        }
    }
}

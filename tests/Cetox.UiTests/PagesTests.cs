using System.Diagnostics;
using Axe.Windows.Automation;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.UiTests;

/// <summary>
/// Opens Cetox, visits every page, saves a screenshot of each to CETOX_SCREENSHOTS (default: e2e-out) and runs the
/// Axe.Windows accessibility scan on each page. Any accessibility error fails the test (engineering rule).
/// Skipped (passes) when CETOX_EXE is not set, so `dotnet test` without a published app stays green.
/// </summary>
public sealed class PagesTests(ITestOutputHelper output) : IDisposable
{
    private static readonly string[] Tabs = ["TabOverview", "TabSpace", "TabStartup", "TabRunning", "TabReport", "TabAbout"];
    private Application? _app;
    private readonly UIA3Automation _automation = new();

    public void Dispose()
    {
        try { _app?.Close(); } catch (InvalidOperationException) { }
        _app?.Dispose();
        _automation.Dispose();
    }

    [Fact]
    public void Every_page_opens_and_has_no_accessibility_errors()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        if (string.IsNullOrEmpty(exe)) return;
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        var scanFolder = Environment.GetEnvironmentVariable("CETOX_SCAN_FOLDER");

        var start = new ProcessStartInfo(exe);
        if (!string.IsNullOrEmpty(scanFolder)) { start.ArgumentList.Add("--scan"); start.ArgumentList.Add(scanFolder); }
        _app = Application.Launch(start);
        // A freshly unpacked app is scanned by Windows Defender, so the first window can be slow (earlier project's lesson).
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        window.SetForeground();

        var problems = new List<string>();
        foreach (var id in Tabs)
        {
            var tab = window.FindFirstDescendant(cf => cf.ByAutomationId(id))?.AsTabItem();
            Assert.True(tab is not null, $"tab {id} not found");
            tab!.Select();
            WaitForPage(window, id);
            Capture.Element(window).ToFile(Path.Join(shots, $"{Array.IndexOf(Tabs, id) + 1}-{id}.png"));
            problems.AddRange(Scan(_app.ProcessId, id));
        }

        foreach (var p in problems) output.WriteLine(p);
        Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
    }

    private static void WaitForPage(Window window, string id)
    {
        // Pages that measure something show their result after a moment: give them time, then photograph.
        var wait = id switch { "TabRunning" => 3000, "TabSpace" => 2000, _ => 700 };
        Thread.Sleep(wait);
        if (id == "TabSpace")
        {
            var status = window.FindFirstDescendant(cf => cf.ByAutomationId("ScanStatus"));
            var until = DateTime.UtcNow.AddSeconds(90);
            while (DateTime.UtcNow < until && status?.Name is { } n && n.StartsWith("Scanning", StringComparison.Ordinal)) Thread.Sleep(500);
        }
    }

    private static IEnumerable<string> Scan(int processId, string page)
    {
        var config = Config.Builder.ForProcessId(processId).Build();
        var scanner = ScannerFactory.CreateScanner(config);
        var result = scanner.Scan(null);
        foreach (var window in result.WindowScanOutputs)
            foreach (var e in window.Errors)
                yield return $"{page}: {e.Rule?.Description} — {e.Element?.Properties?.GetValueOrDefault("ControlType")} \"{e.Element?.Properties?.GetValueOrDefault("Name")}\"";
    }
}

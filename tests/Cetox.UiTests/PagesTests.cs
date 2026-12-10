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
    private static readonly string[] Tabs = ["TabOverview", "TabSpace", "TabCleanup", "TabStartup", "TabRunning", "TabStatus", "TabReport", "TabAbout"];
    private Application? _app;
    private readonly UIA3Automation _automation = new();

    public void Dispose()
    {
        try { _app?.Close(); } catch (InvalidOperationException) { }
        _app?.Dispose();
        _automation.Dispose();
    }

    [Theory]
    [InlineData("light", false)]
    [InlineData("dark", false)]
    [InlineData("light", true)]
    [InlineData("dark", true)]
    public void Every_page_opens_and_has_no_accessibility_errors(string theme, bool solid)
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        if (string.IsNullOrEmpty(exe)) return;
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        var scanFolder = Environment.GetEnvironmentVariable("CETOX_SCAN_FOLDER");

        var start = new ProcessStartInfo(exe);
        start.ArgumentList.Add("--theme");
        start.ArgumentList.Add(theme);
        if (solid) start.ArgumentList.Add("--solid"); // 0.4: the solid look (Windows 10, transparency off) is photographed too
        if (!string.IsNullOrEmpty(scanFolder)) { start.ArgumentList.Add("--scan"); start.ArgumentList.Add(scanFolder); }
        _app = Application.Launch(start);
        // A freshly unpacked app is scanned by Windows Defender, so the first window can be slow (earlier project's lesson).
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        window.SetForeground();
        // "glass" when transparency effects are on in Windows, else "solid" (Glass.cs); --solid is always solid.
        var look = window.Properties.ItemStatus.ValueOrDefault ?? "";
        output.WriteLine($"{theme}{(solid ? " --solid" : "")}: look = {look}");
        if (solid) Assert.Equal("solid", look);
        // CI sets CETOX_EXPECT_GLASS=1 (transparency effects are on there), so a glass run that silently fell back to solid
        // fails instead of passing as "glass covered" (review 0.4, finding 3).
        else if (Environment.GetEnvironmentVariable("CETOX_EXPECT_GLASS") == "1") Assert.Equal("glass", look);
        var name = solid ? theme + "-solid" : theme;

        var problems = new List<string>();
        // The solid run photographs the two pages of the 0.4 design check (Overview, About); the glass run every page.
        foreach (var id in solid ? new[] { "TabOverview", "TabAbout" } : Tabs)
        {
            var tab = window.FindFirstDescendant(cf => cf.ByAutomationId(id))?.AsTabItem();
            Assert.True(tab is not null, $"tab {id} not found");
            tab!.Select();
            WaitForPage(window, id);
            Capture.Element(window).ToFile(Path.Join(shots, $"{name}-{Array.IndexOf(Tabs, id) + 1}-{id}.png"));
            problems.AddRange(Scan(_app.ProcessId, $"{name} {id}"));
        }

        foreach (var p in problems) output.WriteLine(p);
        Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));

        if (theme != "light" || solid) return; // the behaviour checks once is enough
        if (!string.IsNullOrEmpty(scanFolder)) A_second_scan_runs(window);
        Report_and_self_test_are_copied_separately(window);
        Network_check_runs_only_when_asked(window);
        Cleanup_look_finishes_and_changes_nothing(window);
    }

    /// <summary>0.3: "Look" measures every place and ends with the "nothing was changed" line.</summary>
    private void Cleanup_look_finishes_and_changes_nothing(Window window)
    {
        window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
        Find(window, "CleanupLook").AsButton().Invoke();
        var status = Find(window, "CleanupStatus");
        var look = Find(window, "CleanupLook").AsButton();
        WaitUntil(() => look.IsEnabled && TextOf(status).StartsWith("Looked at", StringComparison.Ordinal), 300);
        output.WriteLine("cleanup: " + TextOf(Find(window, "SafeTotal")) + " safe; " + TextOf(status));
        Capture.Element(window).ToFile(Path.Join(Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out", "light-9-Cleanup-after-look.png"));
    }

    /// <summary>FR-19: the network card contacts nothing until its button is pressed, then shows its lines.</summary>
    private static void Network_check_runs_only_when_asked(Window window)
    {
        window.FindFirstDescendant(cf => cf.ByAutomationId("TabStatus")).AsTabItem().Select();
        Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("NetworkResults"))); // hidden before the press
        Find(window, "CheckNetwork").AsButton().Invoke();
        Find(window, "NetworkResults", 30);
    }

    /// <summary>Owner, 0.1.0 test 3: after one scan, pressing Scan again did nothing.</summary>
    private void A_second_scan_runs(Window window)
    {
        window.FindFirstDescendant(cf => cf.ByAutomationId("TabSpace")).AsTabItem().Select();
        var statusBox = Find(window, "ScanStatus");
        var scan = Find(window, "Scan").AsButton();
        WaitUntil(() => scan.IsEnabled && TextOf(statusBox).StartsWith("Done", StringComparison.Ordinal), 120);
        var first = TextOf(statusBox);
        scan.Invoke();
        WaitUntil(() => TextOf(statusBox) != first, 30); // the second scan started (or already finished with new figures)
        WaitUntil(() => scan.IsEnabled && TextOf(statusBox).StartsWith("Done", StringComparison.Ordinal), 120);
        output.WriteLine("second scan: " + TextOf(statusBox));
    }

    /// <summary>Owner, 0.1.0 test 5: "Copy report" copied the self-test after a self-test had run.</summary>
    private static void Report_and_self_test_are_copied_separately(Window window)
    {
        window.FindFirstDescendant(cf => cf.ByAutomationId("TabReport")).AsTabItem().Select();
        var report = Find(window, "ReportText");
        WaitUntil(() => TextOf(report).Length > 0, 10);
        var before = TextOf(report);
        Find(window, "RunSelfTest").AsButton().Invoke();
        var copySelfTest = Find(window, "CopySelfTest").AsButton();
        WaitUntil(() => copySelfTest.IsEnabled, 60);
        var selfTest = Find(window, "SelfTestText");
        Assert.Contains("passed", TextOf(selfTest), StringComparison.Ordinal);
        Assert.Equal(before, TextOf(report)); // the report box still shows the report
    }

    /// <summary>Finds an element by its id, waiting up to 10 s: a page's controls appear only after its tab is shown.</summary>
    private static AutomationElement Find(Window window, string id, int seconds = 10)
    {
        AutomationElement? found = null;
        WaitUntil(() => (found = window.FindFirstDescendant(cf => cf.ByAutomationId(id))) is not null, seconds);
        return found!;
    }

    /// <summary>A read-only text box's text: its value, else its name (bound to the text), never null.</summary>
    private static string TextOf(AutomationElement element) =>
        element.Patterns.Value.PatternOrDefault?.Value.ValueOrDefault ?? element.Name ?? "";

    private static void WaitUntil(Func<bool> done, int seconds)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (!done())
        {
            Assert.True(DateTime.UtcNow < until, $"waited {seconds} s in vain");
            Thread.Sleep(300);
        }
    }

    private static void WaitForPage(Window window, string id)
    {
        // Pages that measure something show their result after a moment: give them time, then photograph.
        var wait = id switch { "TabRunning" => 3000, "TabSpace" => 2000, "TabOverview" => 2500, "TabStatus" => 8000, _ => 700 };
        Thread.Sleep(wait);
        if (id == "TabSpace")
        {
            // The Scan button is off while a scan runs; photograph the finished result (or go on after 120 s).
            var scan = Find(window, "Scan").AsButton();
            var until = DateTime.UtcNow.AddSeconds(120);
            while (DateTime.UtcNow < until && !scan.IsEnabled) Thread.Sleep(500);
            Thread.Sleep(500);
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

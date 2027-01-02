using System.Diagnostics;
using Axe.Windows.Automation;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.UiTests;

/// <summary>
/// Opens Cetox, visits every page, saves a screenshot of each to CETOX_SCREENSHOTS (default: e2e-out) and runs the
/// Axe.Windows accessibility scan on each page. Any accessibility error fails the test (engineering rule).
/// Skipped by name when CETOX_EXE is not set (see Screen.cs).
/// </summary>
[Collection("Cetox app")] // one Cetox at a time: the tests share the action lock and Windows' temporary folder
public sealed partial class PagesTests(ITestOutputHelper output) : IDisposable
{
    private static readonly string[] Tabs = ["TabOverview", "TabSpace", "TabCleanup", "TabStartup", "TabRunning", "TabWindows", "TabStatus", "TabReport", "TabAbout"];
    private Application? _app;
    private readonly UIA3Automation _automation = new();

    public void Dispose()
    {
        try { _app?.Close(); } catch (InvalidOperationException) { }
        _app?.Dispose();
        _automation.Dispose();
    }

    [ScreenTheory]
    [InlineData("light", false)]
    [InlineData("dark", false)]
    [InlineData("light", true)]
    [InlineData("dark", true)]
    [InlineData("contrast", false)] // review U-07: the high-contrast file, drawn with the runner's system colours
    public void Every_page_opens_and_has_no_accessibility_errors(string theme, bool solid)
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        var scanFolder = Environment.GetEnvironmentVariable("CETOX_SCAN_FOLDER");

        var start = new ProcessStartInfo(exe);
        start.ArgumentList.Add("--theme");
        start.ArgumentList.Add(theme);
        if (solid) start.ArgumentList.Add("--solid"); // 0.4: the solid look (Windows 10, transparency off) is photographed too
        if (!string.IsNullOrEmpty(scanFolder)) { start.ArgumentList.Add("--scan"); start.ArgumentList.Add(scanFolder); }
        start.Environment["CETOX_UI_TEST"] = "1";
        start.Environment["CETOX_TEST_FREE_PERCENT"] = "18"; // for the warning level below, whatever the machine
        _app = Application.Launch(start);
        // A freshly unpacked app is scanned by Windows Defender, so the first window can be slow (earlier project's lesson).
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        window.SetForeground();
        // "glass" when transparency effects are on in Windows, else "solid" (Glass.cs); --solid is always solid.
        var look = window.Properties.ItemStatus.ValueOrDefault ?? "";
        output.WriteLine($"{theme}{(solid ? " --solid" : "")}: look = {look}");
        if (solid || theme == "contrast") Assert.Equal("solid", look); // high contrast never uses glass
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
            problems.AddRange(Scan(_app.ProcessId, $"{name} {id}", refreshesItself: id == "TabRunning"));
            if (theme == "light" && !solid) // review F-09: every page has its help
            {
                Find(window, "HelpButton").AsButton().Invoke();
                var help = _app.GetAllTopLevelWindows(_automation).SelectMany(w => w.FindAllDescendants(cf => cf.ByAutomationId("HelpText")))
                    .Concat(_automation.GetDesktop().FindAllDescendants(cf => cf.ByAutomationId("HelpText"))).FirstOrDefault();
                Assert.True(help is not null && TextOf(help).Length > 40, $"no help text on {id}");
                if (id == "TabCleanup") Capture.Element(window).ToFile(Path.Join(shots, "light-17-Help.png"));
                FlaUI.Core.Input.Keyboard.Press(FlaUI.Core.WindowsAPI.VirtualKeyShort.ESCAPE);
                Thread.Sleep(300);
            }
        }

        foreach (var p in problems) output.WriteLine(p);
        Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));

        if (theme != "light" || solid) return; // the behaviour checks once is enough
        if (!string.IsNullOrEmpty(scanFolder)) A_second_scan_runs(window);
        Report_and_self_test_are_copied_separately(window);
        Network_check_runs_only_when_asked(window);
        Cleanup_look_finishes_and_changes_nothing(window);
        Overview_follows_a_new_warning_level_at_once(window);
        Diagnostic_log_is_copied_with_paths_and_names_hidden(window);
    }

    /// <summary>0.3.1 fix, now tested (review 0.4, finding 4): a new warning level on About shows on Overview at once,
    /// without "Look again". The free space is made up (18 %), so 25 % puts it below the level on every machine.</summary>
    private static void Overview_follows_a_new_warning_level_at_once(Window window)
    {
        // Find waits for each tab (up to 10 s): a bare FindFirstDescendant can miss it for a moment while the page
        // repaints, and the null it gave once hid the real result (0.5.1 CI run 48992740778).
        Find(window, "TabAbout").AsTabItem().Select();
        var level = Find(window, "WarnLevel").AsComboBox();
        level.Select(4); // 25 %
        try
        {
            Find(window, "TabOverview").AsTabItem().Select();
            WaitUntil(() => window.FindAllDescendants().Any(e =>
                (e.Properties.Name.ValueOrDefault ?? "").Contains("warning level of 25%", StringComparison.Ordinal)), 10);
        }
        finally
        {
            Find(window, "TabAbout").AsTabItem().Select();
            Find(window, "WarnLevel").AsComboBox().Select(1); // back to 10 %
        }
    }

    /// <summary>
    /// Owner, inbox 9 and 11: the System · Light · Dark switch repaints at once (mouse and arrow keys), is remembered,
    /// and the title-bar icon changes alone: the window's small icon is Cetox's own, the big one (taskbar, Alt+Tab)
    /// stays the exe's tile.
    /// </summary>
    // Requirement: WND-03
    [ScreenFact]
    public void Look_switch_repaints_at_once_and_is_remembered()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        using var personalize = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        var before = personalize.GetValue("AppsUseLightTheme");
        UseSystemTheme();
        try
        {
            SetAppsLight(personalize, true);
            _app = Application.Launch(new ProcessStartInfo(exe));
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            Thread.Sleep(1500);
            Assert.True(Find(window, "LookSystem").AsRadioButton().IsChecked, "System is pre-selected");
            Assert.True(SidebarBrightness(window) > 0.6, "light at start");

            var hwnd = window.Properties.NativeWindowHandle.Value;
            var small = SendMessage(hwnd, 0x007F, new IntPtr(0), IntPtr.Zero); // WM_GETICON, ICON_SMALL
            var big = SendMessage(hwnd, 0x007F, new IntPtr(1), IntPtr.Zero);   // ICON_BIG
            Assert.True(small != IntPtr.Zero && big != IntPtr.Zero && small != big, "title-bar icon is Cetox's own, taskbar icon unchanged");

            Find(window, "LookDark").AsRadioButton().Click();
            WaitUntil(() => SidebarBrightness(window) < 0.4, 10);
            Assert.Contains("\"dark\"", File.ReadAllText(SettingsFile()), StringComparison.Ordinal);
            Assert.NotEqual(small, SendMessage(hwnd, 0x007F, new IntPtr(0), IntPtr.Zero)); // the glowing coconut now
            Assert.Equal(big, SendMessage(hwnd, 0x007F, new IntPtr(1), IntPtr.Zero));

            // Arrow keys move and select: Dark → (Right, wraps) System, which follows Windows (light here).
            Find(window, "LookDark").Focus();
            FlaUI.Core.Input.Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.RIGHT);
            WaitUntil(() => Find(window, "LookSystem").AsRadioButton().IsChecked == true, 5);
            WaitUntil(() => SidebarBrightness(window) > 0.6, 10);
            var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(shots); // this test may run before the page test that makes the folder
            Capture.Element(window).ToFile(Path.Join(shots, "light-10-LookSwitch.png"));
        }
        finally
        {
            UseSystemTheme();
            if (before is int value) personalize.SetValue("AppsUseLightTheme", value, Microsoft.Win32.RegistryValueKind.DWord);
            else personalize.DeleteValue("AppsUseLightTheme", throwOnMissingValue: false);
            Broadcast();
        }
    }

    /// <summary>
    /// 0.5 end to end, in a generated sandbox profile (never the runner's own files): Look, tick two Safe places, Review
    /// (every file listed, holding area pre-selected), move to the holding area on another drive, check what happened on
    /// the disk, restore, then delete permanently and use the Recycle Bin, then read the log. A file held open by
    /// "another program" is left alone, a fresh temp file is not listed, and a link into a "Documents" folder is never
    /// followed. Axe.Windows scans the review and result screens.
    /// </summary>
    [ScreenFact]
    public void Cleaning_in_a_sandbox_holds_restores_deletes_and_recycles()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        var temp = Path.Join(sandbox, "AppData", "Local", "Temp");
        var cache = Path.Join(sandbox, "AppData", "Local", "Google", "Chrome", "User Data", "Default", "Cache");
        var documents = Path.Join(sandbox, "Documents");
        Directory.CreateDirectory(temp);
        Directory.CreateDirectory(cache);
        Directory.CreateDirectory(documents);
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        var old = DateTime.UtcNow.AddDays(-3);
        var tempFiles = Enumerable.Range(0, 120).Select(i => Path.Join(temp, $"t{i % 6}", $"old{i}.tmp")).ToList();
        void MakeTempFiles()
        {
            for (var i = 0; i < tempFiles.Count; i++)
            {
                var f = tempFiles[i];
                Directory.CreateDirectory(Path.GetDirectoryName(f)!);
                File.WriteAllBytes(f, new byte[2048 + i]);
                File.SetCreationTimeUtc(f, old);
                File.SetLastWriteTimeUtc(f, old);
            }
            // The sub-folders are old leftovers too: a sub-folder changed in the last 24 h belongs to a running tool and
            // is left alone as a whole (Q49 A), so they are dated back like the files.
            foreach (var folder in tempFiles.Select(Path.GetDirectoryName).Distinct())
            {
                Directory.SetCreationTimeUtc(folder!, old);
                Directory.SetLastWriteTimeUtc(folder!, old);
            }
        }
        MakeTempFiles();
        var fresh = Path.Join(temp, "fresh.tmp"); // younger than a day: never listed
        File.WriteAllText(fresh, "in use today");
        var precious = Path.Join(documents, "thesis.docx");
        File.WriteAllText(precious, "precious");
        try { Directory.CreateSymbolicLink(Path.Join(temp, "link-to-documents"), documents); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        var cacheFiles = Enumerable.Range(0, 80).Select(i => { var f = Path.Join(cache, $"f_{i:x6}"); File.WriteAllBytes(f, new byte[4096]); return f; }).ToList();
        var locked = cacheFiles[0];
        var holdingBatches = new List<string>();
        try
        {
            using var other = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None); // "another program"
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light", "--sandbox", sandbox }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1"; // the sandbox is refused without it (review 0.5, S2)
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();

            Look(window);
            Tick(window, "Tick-user-temp");
            Tick(window, "Tick-chrome-cache");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "ReviewSummary")).Contains("file", StringComparison.Ordinal) && Find(window, "CleanupAct").IsEnabled, 60);
            var summary = TextOf(Find(window, "ReviewSummary"));
            output.WriteLine("review: " + summary);
            Assert.StartsWith("200 files", summary, StringComparison.Ordinal); // 120 old temp files + 80 cache files; not the fresh one
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true, "holding area pre-selected (Q35 A)");
            Assert.False(Find(window, "WayPermanent").AsRadioButton().IsChecked == true, "permanent never pre-selected");
            Capture.Element(window).ToFile(Path.Join(shots, "light-11-Review.png"));
            var problems = Scan(_app.ProcessId, "review").ToList();

            Find(window, "CleanupAct").AsButton().Invoke();
            var result = Find(window, "ResultText");
            WaitUntil(() => TextOf(result).Length > 0, 300);
            output.WriteLine("result: " + TextOf(result));
            Assert.Contains("to the holding area on drive", TextOf(result), StringComparison.Ordinal);
            Assert.Contains("In use by another program, left alone: 1", TextOf(result), StringComparison.Ordinal);
            Assert.All(tempFiles, f => Assert.False(File.Exists(f), f));
            Assert.True(File.Exists(fresh) && File.Exists(locked) && File.ReadAllText(precious) == "precious");
            Capture.Element(window).ToFile(Path.Join(shots, "light-12-Result.png"));
            problems.AddRange(Scan(_app.ProcessId, "result"));

            Find(window, "RestoreBatch").AsButton().Invoke();
            WaitUntil(() => TextOf(result).Contains("Restored:", StringComparison.Ordinal), 120);
            Assert.All(tempFiles, f => Assert.True(File.Exists(f), f));

            // The holding area's own Restore and Remove buttons (owner's 0.5.0 test, step 9: Cetox closed by itself,
            // because their progress lines were updated from a worker thread). Cetox must still be running after each.
            void HoldTemp(bool fromResult)
            {
                // No dates are set back here any more (inbox 105, 115): this step hid that Cetox did not find restored files again.
                if (fromResult)
                {
                    Find(window, "CleanupBack").AsButton().Invoke(); // from a result screen: Back looks again by itself
                    Looked(window);
                }
                else Look(window); // already on the start view (after the holding area's own Restore)
                Tick(window, "Tick-user-temp");
                Find(window, "CleanupReview").AsButton().Invoke();
                WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
                Find(window, "CleanupAct").AsButton().Invoke();
                WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("to the holding area on drive", StringComparison.Ordinal), 300);
                Assert.All(tempFiles, f => Assert.False(File.Exists(f), f));
                Find(window, "CleanupBack").AsButton().Invoke();
                Looked(window);
                WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRestore")) is not null, 30);
            }
            // True when the text shows, or when the window is gone (then StillRunning says so in plain words).
            bool Shows(string id, string start)
            {
                try { return _app!.HasExited || TextOf(Find(window, id)).StartsWith(start, StringComparison.Ordinal); }
                catch (Exception) { return true; } // the window is gone (COM or FlaUI error): StillRunning says so
            }
            void StillRunning(string after)
            {
                Thread.Sleep(2000); // a crash on a worker thread ends the process a moment later
                Assert.False(_app!.HasExited, "Cetox closed by itself after " + after);
                Assert.NotNull(_app!.GetMainWindow(_automation, TimeSpan.FromSeconds(10)));
            }
            HoldTemp(fromResult: true);
            Find(window, "HeldRestore").AsButton().Invoke();
            WaitUntil(() => Shows("HoldingResult", "Restored:"), 120);
            StillRunning("Restore in the holding area");
            Assert.All(tempFiles, f => Assert.True(File.Exists(f), f));

            HoldTemp(fromResult: false);
            Find(window, "HeldFiles").AsButton().Invoke(); // "Remove for good" stands with the batch's files (HLD-11)
            Find(window, "HeldRemove").AsButton().Invoke();
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRemoveYes")) is { IsOffscreen: false }, 10);
            Find(window, "HeldRemoveYes").AsButton().Invoke();
            WaitUntil(() => Shows("HoldingResult", "Removed for good:"), 120);
            StillRunning("Remove for good in the holding area");
            Assert.All(tempFiles, f => Assert.False(File.Exists(f), f));
            MakeTempFiles(); // for the permanent delete below

            // Delete permanently: the temp files only (made again above), after a fresh look from the start view.
            Look(window);
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Find(window, "WayPermanent").AsRadioButton().IsChecked = true;
            Assert.StartsWith("Delete", TextOf(Find(window, "CleanupAct")), StringComparison.Ordinal);
            Find(window, "CleanupAct").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("Deleted:", StringComparison.Ordinal), 300);
            Assert.All(tempFiles, f => Assert.False(File.Exists(f), f));
            Assert.True(File.Exists(fresh) && File.ReadAllText(precious) == "precious");

            // Recycle Bin: the cache files (the locked one stays).
            Find(window, "CleanupBack").AsButton().Invoke();
            Looked(window);
            Tick(window, "Tick-chrome-cache");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Find(window, "WayRecycle").AsRadioButton().IsChecked = true;
            var contents = cacheFiles.Where(f => f != locked).ToDictionary(f => f, File.ReadAllBytes);
            Find(window, "CleanupAct").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("In the Recycle Bin", StringComparison.Ordinal), 300);
            Assert.All(contents, c => Cetox.Tests.Shared.RealBin.Holds(c.Key, c.Value)); // NEV-05
            Assert.True(File.Exists(locked));
            Assert.Equal(locked, Assert.Single(cacheFiles, File.Exists));

            // The log, shown inside Cetox.
            Find(window, "CleanupBack").AsButton().Invoke();
            Looked(window);
            Find(window, "ShowLog").AsButton().Invoke();
            LogShown(window);
            var log = TextOf(Find(window, "LogText"));
            output.WriteLine("log:\n" + log);
            Assert.Contains("Holding area", log, StringComparison.Ordinal);
            Assert.Contains("Deleted permanently", log, StringComparison.Ordinal);
            Assert.Contains("Recycle Bin", log, StringComparison.Ordinal);

            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>The sandbox, and held copies of its files only (and Cetox's own list of those batches).</summary>
    private static void RemoveSandbox(string sandbox)
    {
        // Held copies of this test's sandbox files only (and Cetox's own list of those batches).
        var sid = System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;
        var lists = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "holding");
        foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady))
        {
            var root = Path.Join(d.Name, "Cetox Holding", sid);
            if (!Directory.Exists(root)) continue;
            foreach (var batch in Directory.GetDirectories(root))
                if (Directory.Exists(Path.Join(batch, "files")) && Directory.EnumerateFiles(Path.Join(batch, "files"), "*", SearchOption.AllDirectories)
                    .Any(f => f.Contains(Path.GetFileName(sandbox), StringComparison.OrdinalIgnoreCase)))
                {
                    try { Directory.Delete(batch, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    try { File.Delete(Path.Join(lists, Path.GetFileName(batch) + ".json")); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
        }
        try { Directory.Delete(sandbox, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>Windows' own temporary folder (FR-16) through the window: the administrator helper lists it after Windows'
    /// prompt (none on the CI runner), the review offers only "delete for good", and the approved files are deleted.
    /// The runner's own old files in that folder may go too (it is a throw-away machine); the test's fresh file stays.</summary>
    [ScreenFact]
    public void Windows_temp_is_cleaned_through_the_administrator_helper()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        var winTemp = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        var folder = Path.Join(winTemp, "qzv-ui-admin-" + Guid.NewGuid().ToString("N")[..8]);
        var old = DateTime.UtcNow.AddDays(-3);
        var oldFile = Path.Join(folder, "old.tmp");
        var fresh = Path.Join(winTemp, "qzv-ui-fresh-" + Guid.NewGuid().ToString("N")[..8] + ".tmp");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(oldFile, new byte[4096]);
            File.SetCreationTimeUtc(oldFile, old);
            File.SetLastWriteTimeUtc(oldFile, old);
            Directory.SetCreationTimeUtc(folder, old);
            Directory.SetLastWriteTimeUtc(folder, old);
            File.WriteAllText(fresh, "today");
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light" }) start.ArgumentList.Add(a);
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
            Look(window);
            Tick(window, "Tick-windows-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Seen(window, "WayPermanent") is not null
                || TextOf(Find(window, "ReviewSummary")).StartsWith("The administrator", StringComparison.Ordinal), 120);
            output.WriteLine("review: " + TextOf(Find(window, "ReviewSummary")));
            var list = Find(window, "ReviewList");
            Assert.Contains(list.FindAllChildren(), i => (i.Name ?? "").EndsWith(oldFile, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(list.FindAllChildren(), i => (i.Name ?? "").EndsWith(fresh, StringComparison.OrdinalIgnoreCase));
            Capture.Element(window).ToFile(Path.Join(shots, "light-14-AdminReview.png")); // as the user sees it first (inbox 165)
            // Not selected by Cetox, although it is the only way (D-088, WAY-03): the user does.
            Find(window, "WayPermanent").AsRadioButton().IsChecked = true;
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 5);
            // Only the one way there is, with its reason; no choice without words (review F-03, U-01).
            Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("WayRecycle")));
            Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("WayHolding")));
            foreach (var radio in window.FindAllDescendants(cf => cf.ByControlType(ControlType.RadioButton)).Where(r => r.AutomationId.StartsWith("Way", StringComparison.Ordinal)))
                Assert.False(string.IsNullOrWhiteSpace(radio.Name), radio.AutomationId + " has no words");
            Assert.StartsWith("Windows' own files are only deleted permanently", TextOf(Find(window, "WayWhy")), StringComparison.Ordinal);
            var problems = Scan(_app.ProcessId, "admin review").ToList();

            Find(window, "CleanupAct").AsButton().Invoke();
            var result = Find(window, "ResultText");
            WaitUntil(() => TextOf(result).Length > 0, 300);
            output.WriteLine("result: " + TextOf(result));
            Assert.Contains("Deleted", TextOf(result), StringComparison.Ordinal);
            Assert.False(File.Exists(oldFile));
            Assert.True(File.Exists(fresh), "files changed in the last day stay");
            problems.AddRange(Scan(_app.ProcessId, "admin result"));

            Find(window, "CleanupBack").AsButton().Invoke();
            Looked(window);
            Find(window, "ShowLog").AsButton().Invoke();
            LogShown(window);
            Assert.Contains("Deleted permanently", TextOf(Find(window, "LogText")), StringComparison.Ordinal);
            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            try { File.Delete(fresh); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Windows settings (FR-17, Q48 A): the four cards show; "Tips and suggestions" is turned off with a click and
    /// put back with Undo (Windows' own value for this user is read back each time).</summary>
    // Requirement: WIN-01
    [ScreenFact]
    public void A_Windows_setting_is_changed_with_a_click_and_put_back_with_Undo()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        const string key = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", value = "SubscribedContent-338389Enabled";
        object? Value() { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key); return k?.GetValue(value); }
        var before = Value();
        try
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key)) k.SetValue(value, 1, Microsoft.Win32.RegistryValueKind.DWord);
            _app = Application.Launch(new ProcessStartInfo(exe) { ArgumentList = { "--theme", "light" } });
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabWindows")).AsTabItem().Select();
            var tips = Find(window, "Switch-Tips", 15).AsButton();
            Assert.NotNull(Find(window, "Switch-PowerMode"));
            Assert.NotNull(Find(window, "Switch-BackgroundApps"));
            tips.Invoke();
            WaitUntil(() => Equals(Value(), 0), 10);
            Find(window, "SwitchUndo-Tips").AsButton().Invoke();
            WaitUntil(() => Equals(Value(), 1), 10);
            var problems = Scan(_app.ProcessId, "windows settings").ToList();
            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key);
            if (before is null) k.DeleteValue(value, throwOnMissingValue: false);
            else k.SetValue(value, before);
        }
    }

    /// <summary>Inbox 37: a whole folder copied from Downloads into Documents (Explorer copy: new creation time), groups
    /// of 2 and 3 copies, and one copy in OneDrive. "Keep" is pressed on each copy in turn; every time exactly
    /// one copy stays, every other copy gets a tick box, the OneDrive copy says why it has none, nothing is ticked.</summary>
    [ScreenFact]
    public void Keep_this_one_works_on_every_copy_of_a_copied_folder()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Join(sandbox, "AppData", "Local", "Temp"));
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        var old = DateTime.UtcNow.AddDays(-200);
        string Put(string relative, int seed, bool copy)
        {
            var path = Path.Join(sandbox, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var bytes = new byte[11 << 20];
            bytes[0] = (byte)seed; bytes[^1] = (byte)(seed * 7); // each group its own content
            File.WriteAllBytes(path, bytes);
            File.SetLastWriteTimeUtc(path, old);
            File.SetCreationTimeUtc(path, copy ? DateTime.UtcNow : old);
            return path;
        }
        // "Project" was copied from Downloads into Documents (inbox 49): one copied folder of 3 files. "three.bin" also
        // has a third copy on the Desktop, so it is a group of its own as well.
        Put(@"Downloads\Project\a\one.bin", 1, false); Put(@"Documents\Project\a\one.bin", 1, true);
        Put(@"Downloads\Project\b\deep\two.bin", 2, false); Put(@"Documents\Project\b\deep\two.bin", 2, true);
        var groups = new List<string[]>
        {
            new[] { Path.Join(sandbox, @"Downloads\Project"), Path.Join(sandbox, @"Documents\Project") },
            new[] { Put(@"Downloads\Project\three.bin", 3, false), Put(@"Documents\Project\three.bin", 3, true), Put(@"Desktop\three.bin", 3, true) },
        };
        var inOneDrive = Put(@"OneDrive\Documents\four.bin", 4, false);
        var four = Put(@"Downloads\four.bin", 4, true);
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light", "--sandbox", sandbox }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
            Look(window);
            Tick(window, "Tick-duplicates");
            Find(window, "CleanupReview").AsButton().Invoke();
            var list = Find(window, "ReviewList");
            // A copied folder's row reads "…\Project\  (3 files)"; a file's row ends with its path.
            static bool Names(string? name, string path) => (name ?? "").EndsWith(path, StringComparison.OrdinalIgnoreCase)
                || (name ?? "").Contains(path + "\\  (", StringComparison.OrdinalIgnoreCase);
            CheckBox? Box(string path) => list.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox))
                .FirstOrDefault(c => Names(c.Name, path))?.AsCheckBox();
            AutomationElement? Item(string path) => list.FindAllChildren().FirstOrDefault(i => Names((i.Name ?? "").Split(" (never")[0], path));
            Button? Keep(string path) => list.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .FirstOrDefault(b => (b.Name ?? "").EndsWith(path, StringComparison.OrdinalIgnoreCase))?.AsButton();
            WaitUntil(() => Item(four) is not null, 120);
            Assert.False(Find(window, "CleanupAct").IsEnabled, "nothing is ticked by Cetox");
            Assert.Contains(list.FindAllChildren(), i => (i.Name ?? "").TrimStart().StartsWith("Copied folder: 2 identical copies, 3 files", StringComparison.Ordinal));
            // D-076: the copied folder is one row, closed at first; one click, or the Right key, shows every file of it.
            bool Listed() => list.FindAllChildren().Any(i => (i.Name ?? "").Contains(@"Downloads\Project\b\deep\two.bin   (in the copied folder above)", StringComparison.Ordinal));
            AutomationElement? FoldOf(string folder, string state) => list.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .FirstOrDefault(b => (b.Name ?? "").EndsWith(folder + ", now " + state, StringComparison.OrdinalIgnoreCase));
            Assert.False(Listed(), "closed at first");
            var pictures = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(pictures);
            Capture.Element(window).ToFile(Path.Join(pictures, "light-21-Folded.png"));
            FoldOf(groups[0][0], "closed")!.AsButton().Invoke();
            Thread.Sleep(500);
            Capture.Element(window).ToFile(Path.Join(pictures, "light-22-Unfolded.png"));
            output.WriteLine("open: " + string.Join(" | ", list.FindAllChildren().Select(i => i.Name)));
            WaitUntil(Listed, 10);
            WaitUntil(() => FoldOf(groups[0][0], "open") is not null, 10); // heard by a screen reader
            Assert.NotNull(FoldOf(groups[0][1], "closed")); // the other copy stays closed
            FoldOf(groups[0][0], "open")!.Focus();
            Keyboard.Type(VirtualKeyShort.LEFT);
            WaitUntil(() => !Listed(), 10);
            WaitUntil(() => (_automation.FocusedElement()?.Name ?? "").EndsWith("now closed", StringComparison.Ordinal), 10); // the keyboard stays on it
            Keyboard.Type(VirtualKeyShort.RIGHT);
            WaitUntil(Listed, 10);
            Keyboard.Type(VirtualKeyShort.LEFT);
            WaitUntil(() => !Listed(), 10);
            // Closed, the tick box and "Keep" work as before:
            foreach (var copies in groups)
                foreach (var pressed in copies.Reverse().Concat(copies))
                {
                    var keep = Keep(pressed);
                    if (keep is not null) keep.Invoke(); // none on the copy that already stays
                    WaitUntil(() => Box(pressed) is null, 10);
                    foreach (var other in copies.Where(c => c != pressed))
                    {
                        WaitUntil(() => Box(other) is not null, 10);
                        Assert.True(Box(other)!.IsChecked != true, "never ticked by Cetox");
                    }
                    Assert.Contains("stays", Item(pressed)!.Name, StringComparison.Ordinal);
                }
            // One tick on the copied folder (Documents' copy stays) puts all 3 of its files in the plan.
            Keep(groups[0][1])?.Invoke();
            WaitUntil(() => Box(groups[0][0]) is not null, 10);
            Box(groups[0][0])!.IsChecked = true;
            WaitUntil(() => Find(window, "ReviewSummary").Name.StartsWith("3 files", StringComparison.Ordinal), 10);
            Box(groups[0][0])!.IsChecked = false;
            WaitUntil(() => !Find(window, "ReviewSummary").Name.StartsWith("3 files", StringComparison.Ordinal), 10);
            // The copy in OneDrive stays at first; after "Keep" on the Downloads copy it says why it has no box.
            // (The list shows only the rows in view: scroll to its end, where this last group is.)
            if (list.Patterns.Scroll.IsSupported && list.Patterns.Scroll.Pattern.VerticallyScrollable.Value)
                list.Patterns.Scroll.Pattern.SetScrollPercent(-1, 100);
            WaitUntil(() => Keep(four) is not null, 10);
            Keep(four)!.Invoke();
            WaitUntil(() => Item(inOneDrive) is { } i && i.Name.Contains("never removed", StringComparison.Ordinal), 10);
            Assert.Null(Box(inOneDrive));
            Assert.Null(Box(four));
            Assert.False(Find(window, "CleanupAct").IsEnabled);
            var problems = Scan(_app.ProcessId, "duplicates keep").ToList();
            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>Review R-08: a second start of Cetox hands over to the window that is open and ends; one window.</summary>
    // Requirement: WND-02
    [ScreenFact]
    public void A_second_start_brings_the_open_window_forward_and_ends()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light" }) start.ArgumentList.Add(a);
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            using var second = Process.Start(new ProcessStartInfo(exe) { ArgumentList = { "--theme", "light" } })!;
            Assert.True(second.WaitForExit(30_000), "the second start ends by itself");
            Assert.Equal(0, second.ExitCode);
            Assert.Single(_app.GetAllTopLevelWindows(_automation));
            Assert.False(_app.HasExited);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
        }
    }

    /// <summary>Inbox 46: the update message is one line; its buttons keep their normal size (36 px, never the banner's
    /// height); "What's new" opens the notes in a small box (at most about 8 lines) with its own scroll bar. A made-up
    /// offer (screen tests only) with 12 lines of notes; Light and Dark are photographed.</summary>
    // Requirement: UPD-05
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void The_update_banner_is_one_line_with_normal_buttons_and_a_small_notes_box(string theme)
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var notes = Path.Join(Path.GetTempPath(), "cetox-notes-" + Guid.NewGuid().ToString("N")[..8] + ".md");
        File.WriteAllLines(notes, Enumerable.Range(1, 12).Select(i => $"- Line {i} of what is new in this version."));
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", theme, "--test-update", "9.9.9", notes }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            var text = Find(window, "BannerText");
            Assert.Equal("Cetox 9.9.9 is available", text.Name);
            var buttons = new[] { "BannerWhatsNew", "BannerYes", "BannerNo" }.Select(id => Find(window, id)).ToList();
            foreach (var b in buttons)
                Assert.InRange(b.BoundingRectangle.Height, 34, 40); // the normal button height, never stretched
            Assert.True(buttons.Select(b => b.BoundingRectangle.Top).Distinct().Count() == 1, "the buttons are on one line");
            Assert.InRange(text.BoundingRectangle.Height, 1, 40); // one line of text
            var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(shots);
            Capture.Element(window).ToFile(Path.Join(shots, $"banner-{theme}.png"));
            buttons[0].AsButton().Invoke();
            var box = Find(window, "BannerNotesBox");
            WaitUntil(() => box.BoundingRectangle.Height > 0, 10);
            Assert.InRange(box.BoundingRectangle.Height, 60, 172); // about 8 lines at most
            Assert.True(box.Patterns.Scroll.IsSupported && box.Patterns.Scroll.Pattern.VerticallyScrollable.Value, "12 lines scroll inside the box");
            Assert.Contains("Line 12", Find(window, "BannerNotes").Name, StringComparison.Ordinal);
            Assert.Equal("Hide what's new", buttons[0].Name);
            Capture.Element(window).ToFile(Path.Join(shots, $"banner-{theme}-notes.png"));
            // The window is shorter now: the menu scrolls; no menu item lies under the colour mode switch.
            var switchTop = Find(window, "LookGroup").BoundingRectangle.Top;
            foreach (var id in Tabs)
                if (window.FindFirstDescendant(cf => cf.ByAutomationId(id)) is { IsOffscreen: false } tab)
                    Assert.True(tab.BoundingRectangle.Bottom <= switchTop + 1, $"{id} ends at {tab.BoundingRectangle.Bottom}, the switch starts at {switchTop}");
            // Review D-01, R-03, F-11: while files are worked on (the lock a cleaning holds), the update is refused and
            // the offer stays; nothing is downloaded.
            var lockPath = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "actions.lock");
            Directory.CreateDirectory(Path.GetDirectoryName(lockPath)!);
            using (new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose))
            {
                Find(window, "BannerYes").AsButton().Invoke();
                WaitUntil(() => Find(window, "BannerText").Name.StartsWith("Cetox is removing, holding or restoring files", StringComparison.Ordinal), 10);
                Assert.Equal("Update and restart", Find(window, "BannerYes").Name);
            }
            var problems = Scan(_app.ProcessId, $"banner {theme}").ToList();
            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            File.Delete(notes);
        }
    }

    /// <summary>Inbox 41: the bar at the bottom of Clean up is always there with the selection and Review; Back from
    /// Review returns to the same place in the list with the same ticks; "Show selected" unticks without scrolling.
    /// Inbox 48: the bar floats over the list; at the end of the list the last card lies fully above it. Light and Dark
    /// are photographed.</summary>
    // Requirement: LOK-12
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void The_selection_bar_keeps_place_and_ticks_and_unticks_without_scrolling(string theme)
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        var temp = Path.Join(sandbox, "AppData", "Local", "Temp");
        Directory.CreateDirectory(temp);
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        var old = Path.Join(temp, "old.tmp");
        File.WriteAllBytes(old, new byte[200_000]);
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", theme, "--sandbox", sandbox }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
            Look(window);
            Assert.False(Find(window, "TickedText").IsOffscreen, "the side panel is visible");
            Assert.StartsWith("Nothing selected", TextOf(Find(window, "TickedText")), StringComparison.Ordinal);
            var main = Find(window, "CleanupMain");
            var scroll = main.Patterns.Scroll.Pattern;
            Tick(window, "Tick-user-temp");
            var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(shots);
            NothingCovered(window, "default width");
            var size = window.BoundingRectangle;
            window.Patterns.Transform.Pattern.Resize(840, size.Height);
            Thread.Sleep(500);
            NothingCovered(window, "narrow window");
            Capture.Element(window).ToFile(Path.Join(shots, $"{theme}-16-SidePanel-narrow.png"));
            var narrow = Scan(_app.ProcessId, "side panel, narrow").ToList();
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Maximized);
            Thread.Sleep(500);
            NothingCovered(window, "whole screen");
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
            window.Patterns.Transform.Pattern.Resize(size.Width, size.Height);
            Thread.Sleep(500);
            if (scroll.VerticallyScrollable.Value) scroll.SetScrollPercent(-1, 100); // to the end of the list
            WaitUntil(() => scroll.VerticalScrollPercent.Value > 90 || !scroll.VerticallyScrollable.Value, 5);
            var before = scroll.VerticalScrollPercent.Value;
            Assert.StartsWith("1 selected", TextOf(Find(window, "TickedText")), StringComparison.Ordinal);
            Find(window, "CleanupReview").AsButton().Invoke(); // beside the list: no scrolling up needed
            WaitUntil(() => Find(window, "CleanupBack") is { IsOffscreen: false }, 60);
            Find(window, "CleanupBack").AsButton().Invoke();
            WaitUntil(() => !main.IsOffscreen, 10);
            WaitUntil(() => Math.Abs(scroll.VerticalScrollPercent.Value - before) < 1, 5);
            Assert.True(Find(window, "Tick-user-temp").AsCheckBox().IsChecked == true, "the same ticks after Back");
            Capture.Element(window).ToFile(Path.Join(shots, $"{theme}-15-SidePanel.png"));
            var untick = Find(window, "Untick-user-temp", 5).AsButton();
            var problems = Scan(_app.ProcessId, "side panel").Concat(narrow).ToList();
            untick.Invoke();
            WaitUntil(() => Find(window, "Tick-user-temp").AsCheckBox().IsChecked != true, 5);
            Assert.StartsWith("Nothing selected", TextOf(Find(window, "TickedText")), StringComparison.Ordinal);
            Assert.False(Find(window, "CleanupReview").IsEnabled);
            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>LOK-12: the side panel is on the screen and lies over no part of the list, whatever the window's width.</summary>
    private static void NothingCovered(Window window, string when)
    {
        var main = Find(window, "CleanupMain").BoundingRectangle;
        var side = Find(window, "CleanupSide").BoundingRectangle;
        Assert.True(main.Width > 0 && side.Width > 0, $"{when}: {main}, {side}");
        Assert.True(main.Right <= side.Left + 1 || main.Bottom <= side.Top + 1, $"{when}: the panel {side} lies over the list {main}");
        var review = Find(window, "CleanupReview").BoundingRectangle;
        Assert.True(review.Bottom <= window.BoundingRectangle.Bottom && review.Right <= window.BoundingRectangle.Right, $"{when}: Review {review} is outside the window");
    }

    /// <summary>D-068 (Q63 A): temporary files from an encrypted drive bound for an unencrypted one: the warning stands in
    /// its own card, the holding area stays selected, and the card goes away with another way. The runner's drives have
    /// no BitLocker, so their state is pretended (test switch); nothing is removed.</summary>
    // Requirement: WAY-06, WND-06
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    [InlineData("contrast")]
    public void The_encryption_warning_has_its_own_card(string theme)
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        var temp = Path.Join(sandbox, "AppData", "Local", "Temp");
        Directory.CreateDirectory(temp);
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        var old = Path.Join(temp, "old.tmp");
        File.WriteAllBytes(old, new byte[200_000]);
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-30));
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", theme, "--sandbox", sandbox }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            var source = Path.GetPathRoot(sandbox)!.TrimEnd('\\');
            start.Environment["CETOX_TEST_ENCRYPTED"] = string.Join(';', DriveInfo.GetDrives().Select(d => d.Name.TrimEnd('\\'))
                .Select(d => d + "=" + (d.Equals(source, StringComparison.OrdinalIgnoreCase) ? "on" : "off")));
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
            Look(window);
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct") is { IsOffscreen: false }, 60);
            var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(shots);
            Capture.Element(window).ToFile(Path.Join(shots, $"{theme}-18-Warning.png"));
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked, "the holding area stays selected for temporary files");
            var warning = Find(window, "ReviewWarning");
            Assert.Contains("is not encrypted: these temporary files", TextOf(warning), StringComparison.Ordinal);
            Assert.True(warning.BoundingRectangle.Bottom < Find(window, "WayHolding").BoundingRectangle.Top, "the card stands above the ways");
            var problems = Scan(_app.ProcessId, $"warning card {theme}").ToList();
            window.Patterns.Transform.Pattern.Resize(820, 560); // the smallest window: the buttons stay in view
            Thread.Sleep(500);
            Capture.Element(window).ToFile(Path.Join(shots, $"{theme}-19-Warning-small.png"));
            var act = Find(window, "CleanupAct").BoundingRectangle;
            Assert.True(act.Height > 0 && act.Bottom <= window.BoundingRectangle.Bottom, $"the action button ends at {act.Bottom}, the window at {window.BoundingRectangle.Bottom}");
            Find(window, "WayPermanent").AsRadioButton().IsChecked = true;
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("ReviewWarning")) is null or { IsOffscreen: true }, 5);
            Assert.True(File.Exists(old), "only looked at");
            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>Q61 A (D-066): opened by the sign-in check, Cetox says why and offers "Remind me in 7 days".</summary>
    // Requirement: SPC-05
    [ScreenFact]
    public void The_sign_in_notice_says_why_and_can_wait_7_days()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var settings = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cetox", "settings.json");
        var was = File.Exists(settings) ? File.ReadAllBytes(settings) : null; // put back afterwards
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light", "--test-sign-in" }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            Assert.Equal("Cetox opened because C: has only 12.0 GB free of 237.0 GB.", TextOf(Find(window, "SignInText")));
            var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(shots);
            Capture.Element(window).ToFile(Path.Join(shots, "light-20-SignIn.png"));
            var problems = Scan(_app.ProcessId, "sign-in notice").ToList();
            Find(window, "SignInLater").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "SignInText")).StartsWith("Cetox will not open at sign-in before ", StringComparison.Ordinal), 5);
            Find(window, "SignInClose").AsButton().Invoke();
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("SignInText")) is null or { IsOffscreen: true }, 5);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            if (was is not null) File.WriteAllBytes(settings, was); else File.Delete(settings);
        }
    }

    /// <summary>Website pictures (D-055, inbox 35): the invented Example PC, made by the real app. Overview, Clean up,
    /// Review and About in Light and Dark, window only, about 1280 × 800, saved as website-&lt;page&gt;-&lt;mode&gt;.png and
    /// printed with the other screenshots. Nothing of this PC is shown and nothing is changed (no Act).</summary>
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void Website_pictures_of_the_Example_PC(string theme)
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", theme, "--example-pc" }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            var made = Path.Join(shots, "example-" + theme);
            start.Environment["CETOX_EXAMPLE_SHOTS"] = made; // the app draws itself at 1280 x 800 (the runner's screen is smaller)
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            Assert.Equal("Example PC", TextOf(Find(window, "ExampleLabel", 15)));
            void Shot(string page)
            {
                Thread.Sleep(1500); // let bars and cards settle
                var file = Path.Join(made, $"website-{page}.png");
                var bars = Path.Join(made, $"website-{page}.bars-wrong.txt");
                if (File.Exists(file)) File.Delete(file);
                if (File.Exists(bars)) File.Delete(bars);
                var error = Path.Join(made, $"website-{page}.error.txt");
                if (File.Exists(error)) File.Delete(error);
                var key = Path.Join(made, "website-key.txt");
                if (File.Exists(key)) File.Delete(key); // before the key press: the app writes it at once (a race seen on CI, 2026-12-27)
                window.Focus();
                FlaUI.Core.Input.Keyboard.Type(FlaUI.Core.WindowsAPI.VirtualKeyShort.F12);
                try
                {
                    WaitUntil(() => File.Exists(error) || (File.Exists(file) && new FileInfo(file).Length > 10_000), 15);
                }
                catch (Exception) // say what happened: the key never arrived, or the picture hung
                {
                    Capture.Screen().ToFile(Path.Join(shots, $"website-{page}-{theme}-FAILED-screen.png"));
                    throw new Xunit.Sdk.XunitException($"{page}: no picture; F12 " + (File.Exists(key) ? "arrived" : "never arrived"));
                }
                Assert.False(File.Exists(error), File.Exists(error) ? $"{page}: picture failed: {File.ReadAllText(error)}" : "");
                Thread.Sleep(300);
                // Inbox 68: every bar in the picture filled as far as its value (the app writes this file when one is not).
                Assert.False(File.Exists(bars), File.Exists(bars) ? $"{page}: bar drawn wrong: {File.ReadAllText(bars)}" : "");
                File.Copy(file, Path.Join(shots, $"website-{page}-{theme}.png"), overwrite: true);
            }
            Shot("overview");
            var text = string.Join(" ", window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Select(e => e.Name));
            Assert.Contains("Windows 11 Home", text, StringComparison.Ordinal);
            Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);

            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
            Look(window);
            // Brand's re-shoot list (closeout plan): three Safe places ticked, so the bar shows a total and Review is on.
            Tick(window, "Tick-user-temp");
            Tick(window, "Tick-chrome-cache");
            Tick(window, "Tick-edge-cache");
            Assert.True(Find(window, "CleanupReview").IsEnabled);
            Shot("cleanup");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct") is { IsOffscreen: false }, 30);
            var review = string.Join(" ", Find(window, "ReviewList").FindAllChildren().Select(i => i.Name));
            Assert.Contains(@"C:\Users\Alex", review, StringComparison.Ordinal);
            Assert.DoesNotContain(Environment.UserName, review, StringComparison.OrdinalIgnoreCase);
            Shot("review");
            Find(window, "CleanupBack").AsButton().Invoke();

            // Startup apps with Undo: one app turned off on the invented list (nothing of this PC changes).
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabStartup")).AsTabItem().Select();
            Find(window, "StartupTick-Spotify", 15).AsCheckBox().IsChecked = true;
            Find(window, "StartupTurnOff").AsButton().Invoke();
            WaitUntil(() => Find(window, "StartupUndo") is { IsOffscreen: false }, 15);
            Shot("startup");

            window.FindFirstDescendant(cf => cf.ByAutomationId("TabAbout")).AsTabItem().Select();
            Shot("about");
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
        }
    }

    /// <summary>The user's own files (FR-15) in a sandbox: nothing is ticked; for duplicates one copy always stays and
    /// "Keep" changes which; a leftover folder's tick box ticks its files, and leftovers never go straight to
    /// permanent deletion (Q45 A, Q46 A).</summary>
    // Requirement: REV-04
    [ScreenFact]
    public void Your_own_files_are_chosen_one_by_one_and_one_copy_always_stays()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Join(sandbox, "AppData", "Local", "Temp"));
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        string Make(string relative, long size, int daysOld)
        {
            var path = Path.Join(sandbox, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var f = File.Create(path)) f.SetLength(size);
            File.SetCreationTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
            return path;
        }
        var inDocuments = Make(@"Documents\holiday.mp4", 12L << 20, 2);
        var inDownloads = Make(@"Downloads\holiday.mp4", 12L << 20, 9);
        var leftover = Make(@"AppData\Roaming\Qzvx7Leftover\cache.bin", 101L << 20, 400);
        var leftoverSmall = Make(@"AppData\Roaming\Qzvx7Leftover\settings.ini", 100, 400);
        foreach (var d in new[] { Path.GetDirectoryName(leftover)! })
        {
            Directory.SetCreationTimeUtc(d, DateTime.UtcNow.AddDays(-400));
            Directory.SetLastWriteTimeUtc(d, DateTime.UtcNow.AddDays(-400));
        }
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light", "--sandbox", sandbox }) start.ArgumentList.Add(a);
            start.Environment["CETOX_UI_TEST"] = "1";
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            window.FindFirstDescendant(cf => cf.ByAutomationId("TabCleanup")).AsTabItem().Select();
            Look(window);
            Tick(window, "Tick-duplicates");
            Tick(window, "Tick-leftovers");
            Find(window, "CleanupReview").AsButton().Invoke();
            var list = Find(window, "ReviewList");
            CheckBox? Choice(string path) => list.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox))
                .FirstOrDefault(c => (c.Name ?? "").EndsWith(path, StringComparison.OrdinalIgnoreCase) || (c.Name ?? "").Contains(path + "\\", StringComparison.OrdinalIgnoreCase))?.AsCheckBox();
            WaitUntil(() => Choice(inDownloads) is not null, 120);
            output.WriteLine("review: " + TextOf(Find(window, "ReviewSummary")));
            Assert.False(Find(window, "CleanupAct").IsEnabled, "nothing of the user's own is ticked by Cetox");
            Assert.Null(Choice(inDocuments)); // the copy in Documents stays (Q45 A): no tick box
            var problems = Scan(_app.ProcessId, "your files review").ToList();

            // "Keep" on the copy in Downloads: now the copy in Documents can be ticked, and is.
            list.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .First(b => (b.Name ?? "").EndsWith(inDownloads, StringComparison.OrdinalIgnoreCase)).AsButton().Invoke();
            WaitUntil(() => Choice(inDocuments) is not null && Choice(inDownloads) is null, 10);
            Choice(inDocuments)!.Toggle();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 10);

            // The leftover folder's own tick box ticks both its files; permanent deletion is then not offered (Q46 A).
            Choice(Path.GetDirectoryName(leftover)!)!.Toggle();
            Assert.Null(Choice(leftoverSmall)); // closed at first (D-076); its tick counts for both files
            WaitUntil(() => Find(window, "ReviewSummary").Name.StartsWith("3 files", StringComparison.Ordinal), 10);
            list.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                .First(b => (b.Name ?? "").EndsWith("Qzvx7Leftover, now closed", StringComparison.OrdinalIgnoreCase)).AsButton().Invoke();
            WaitUntil(() => Choice(leftoverSmall)?.IsChecked == true && Choice(leftover)?.IsChecked == true, 10);
            // Only some of its files ticked: the folder's row says so.
            Choice(leftoverSmall)!.Toggle();
            WaitUntil(() => list.FindAllDescendants().Any(e => (e.Name ?? "").Contains("1 of 2 ticked", StringComparison.Ordinal)), 10);
            Choice(leftoverSmall)!.Toggle();
            // The folder's own box follows its files, so a closed row never looks unticked while its files would go (NEV-01).
            var folderPath = Path.GetDirectoryName(leftover)! + "\\";
            CheckBox FolderBox() => list.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox)).First(c => (c.Name ?? "").Contains(folderPath + "  (", StringComparison.OrdinalIgnoreCase)).AsCheckBox();
            WaitUntil(() => FolderBox().IsChecked == true, 10);
            Choice(leftoverSmall)!.Toggle();
            Choice(leftover)!.Toggle();
            WaitUntil(() => FolderBox().IsChecked == false, 10);
            Choice(leftoverSmall)!.Toggle();
            Choice(leftover)!.Toggle(); // ticked one by one, never the folder itself
            WaitUntil(() => FolderBox().IsChecked == true, 10);
            WaitUntil(() => Find(window, "ReviewSummary").Name.StartsWith("3 files", StringComparison.Ordinal), 10);
            Assert.False(Find(window, "WayPermanent").IsEnabled, "leftovers: holding area or Recycle Bin only");
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true || Find(window, "WayRecycle").AsRadioButton().IsChecked == true);
            Assert.False(Find(window, "LeftoversNote").IsOffscreen);
            Capture.Element(window).ToFile(Path.Join(shots, "light-13-YourFiles.png"));
            problems.AddRange(Scan(_app.ProcessId, "your files ticked"));

            Find(window, "CleanupAct").AsButton().Invoke();
            var result = Find(window, "ResultText");
            WaitUntil(() => TextOf(result).Length > 0, 300);
            output.WriteLine("result: " + TextOf(result));
            Assert.False(File.Exists(inDocuments));
            Assert.True(File.Exists(inDownloads), "one copy always stays");
            Assert.False(File.Exists(leftover) || File.Exists(leftoverSmall));

            Find(window, "RestoreBatch").AsButton().Invoke();
            WaitUntil(() => TextOf(result).Contains("Restored:", StringComparison.Ordinal), 120);
            Assert.True(File.Exists(inDocuments) && File.Exists(leftover) && File.Exists(leftoverSmall));

            foreach (var p in problems) output.WriteLine(p);
            Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    private static void Look(Window window)
    {
        Find(window, "CleanupLook").AsButton().Invoke();
        var status = Find(window, "CleanupStatus");
        var look = Find(window, "CleanupLook").AsButton();
        WaitUntil(() => look.IsEnabled && TextOf(status).StartsWith("Looked at", StringComparison.Ordinal), 300);
    }

    /// <summary>Startup apps (FR-14): a test entry of this user is ticked, turned off with Windows' own switch and turned
    /// back on with Undo; the entry itself stays.</summary>
    // Requirement: APP-01
    [ScreenFact]
    public void A_startup_app_is_turned_off_and_back_on_with_Undo()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        const string name = "CetoxUiTestApp";
        const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(run)) key.SetValue(name, @"C:\Windows\System32\notepad.exe /cetox-test");
        try
        {
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light" }) start.ArgumentList.Add(a);
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            Find(window, "TabStartup").AsTabItem().Select();
            var tick = Find(window, "StartupTick-" + name).AsCheckBox();
            Assert.False(Find(window, "StartupTurnOff").IsEnabled);
            tick.Toggle();
            WaitUntil(() => Find(window, "StartupTurnOff").IsEnabled, 10);
            Find(window, "StartupTurnOff").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "StartupResult")).StartsWith("Turned off at startup: 1", StringComparison.Ordinal), 20);
            byte[]? Value() => Microsoft.Win32.Registry.CurrentUser.OpenSubKey(approved)?.GetValue(name) as byte[];
            Assert.Equal(0x03, Value()![0]);
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(run)) Assert.NotNull(key!.GetValue(name)); // the entry stays
            var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
            Directory.CreateDirectory(shots);
            Capture.Element(window).ToFile(Path.Join(shots, "light-13-Startup-turned-off.png"));
            var problems = Scan(_app.ProcessId, "startup").ToList();
            Find(window, "StartupUndo").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "StartupResult")).StartsWith("Turned on at startup: 1", StringComparison.Ordinal), 20);
            Assert.Equal(0x02, Value()![0]);
            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }
        finally
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(run, writable: true)) key?.DeleteValue(name, throwOnMissingValue: false);
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(approved, writable: true)) key?.DeleteValue(name, throwOnMissingValue: false);
        }
    }

    /// <summary>Closing a heavy app (FR-14, Q44 A): a real Notepad is asked to close from Running apps, closes, and starts
    /// again with "Start again".</summary>
    // Requirement: APP-02
    [ScreenFact]
    public void An_app_is_closed_the_normal_way_and_started_again()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        var notepadExe = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        Assert.True(File.Exists(notepadExe) && Process.GetProcessesByName("notepad").Length == 0, "this test needs Notepad, and no Notepad open already");
        using var notepad = Process.Start(notepadExe);
        try
        {
            for (var i = 0; i < 40 && notepad.MainWindowHandle == IntPtr.Zero; i++) { Thread.Sleep(250); notepad.Refresh(); }
            var start = new ProcessStartInfo(exe);
            foreach (var a in new[] { "--theme", "light" }) start.ArgumentList.Add(a);
            _app = Application.Launch(start);
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            Find(window, "TabRunning").AsTabItem().Select();
            // The list builds only the rows on screen: find Notepad's row the way a screen reader does and scroll to it.
            var list = Find(window, "RunningList");
            WaitUntil(() => list.FindAllChildren().Length > 3, 30);
            AutomationElement? row = null;
            var container = list.Patterns.ItemContainer.Pattern;
            for (var item = container.FindItemByProperty(null, null, null); item is not null; item = container.FindItemByProperty(item, null, null))
            {
                item.Patterns.VirtualizedItem.PatternOrDefault?.Realize();
                var rowName = item.Properties.Name.ValueOrDefault ?? "";
                if (rowName.StartsWith("notepad,", StringComparison.OrdinalIgnoreCase) || rowName.Contains("(notepad)", StringComparison.OrdinalIgnoreCase)) { row = item; break; }
            }
            Assert.NotNull(row);
            row!.Patterns.ScrollItem.PatternOrDefault?.ScrollIntoView();
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("Close-notepad")) is not null, 10);
            Find(window, "Close-notepad").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "CloseResult")).Length > 0, 20);
            var said = TextOf(Find(window, "CloseResult"));
            Assert.EndsWith(" closed.", said, StringComparison.Ordinal);
            Assert.DoesNotContain("still open", said, StringComparison.Ordinal);
            Assert.True(notepad.WaitForExit(5000));
            Assert.Contains("without the document", TextOf(Find(window, "StartAgainNote")), StringComparison.Ordinal); // it starts the bare program (APP-02, inbox 178)
            Find(window, "StartAgain").AsButton().Invoke();
            WaitUntil(() => Process.GetProcessesByName("notepad").Length > 0, 15);
            var problems = Scan(_app.ProcessId, "running", refreshesItself: true).ToList();
            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }
        finally
        {
            foreach (var p in Process.GetProcessesByName("notepad")) using (p) try { p.Kill(); } catch (InvalidOperationException) { } // test cleanup only
        }
    }

    /// <summary>
    /// The pointer (Q43 A, D-051): the hand over every clickable control itself (buttons, tick boxes, choices, tabs,
    /// lists to pick from), never over empty space or the rows around them. Checked inside Cetox ("--pointer-check",
    /// test-only): on every page and on Clean up after a look, WPF's own hit test says which element is under each point
    /// and the pointer is found the way WPF finds it. The runner has no visible pointer, so Windows cannot be asked from
    /// outside (the 0.5.1 black-box test could not tell; 0.9 CI showed it).
    /// </summary>
    // Requirement: WND-04
    [ScreenFact]
    public void The_hand_shows_over_clickable_controls_and_nowhere_else()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        var file = Path.Join(Path.GetTempPath(), "cetox-pointer-" + Guid.NewGuid().ToString("N")[..8] + ".txt");
        var start = new ProcessStartInfo(exe);
        foreach (var a in new[] { "--theme", "light", "--pointer-check", file }) start.ArgumentList.Add(a);
        start.Environment["CETOX_UI_TEST"] = "1";
        _app = Application.Launch(start);
        Assert.True(_app.WaitWhileMainHandleIsMissing(TimeSpan.FromSeconds(120)));
        var deadline = DateTime.UtcNow.AddMinutes(6);
        while (!_app.HasExited && DateTime.UtcNow < deadline) Thread.Sleep(500);
        Assert.True(_app.HasExited, "the pointer check did not finish in 6 minutes");
        var lines = File.Exists(file) ? File.ReadAllLines(file) : [];
        foreach (var l in lines.Take(41)) output.WriteLine("pointer: " + l);
        Assert.NotEmpty(lines);
        var summary = System.Text.RegularExpressions.Regex.Match(lines[0], @"^measured (\d+), wrong (\d+)$");
        Assert.True(summary.Success, lines[0]);
        Assert.True(int.Parse(summary.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) > 1000, "too few points measured: " + lines[0]);
        Assert.Equal("0", summary.Groups[2].Value);
        try { File.Delete(file); } catch (IOException) { }
    }

    /// <summary>The log is read in the background since 0.16.0 (review S-04); until then the page says that it is being read.</summary>
    private static void LogShown(Window window) =>
        WaitUntil(() => TextOf(Find(window, "LogText")) is { Length: > 0 } said && said != Cetox.Core.Texts.English.LogReading, 30);

    /// <summary>Waits for a look that started by itself (after "Back" from a result).</summary>
    private static void Looked(Window window)
    {
        Thread.Sleep(1000);
        var status = Find(window, "CleanupStatus");
        var look = Find(window, "CleanupLook").AsButton();
        WaitUntil(() => look.IsEnabled && TextOf(status).StartsWith("Looked at", StringComparison.Ordinal), 300);
    }

    /// <summary>The tab of a place on Clean up (LOK-13): only the open category's places are on the page.</summary>
    private static void OpenCategoryOf(Window window, string id)
    {
        var place = Cetox.Core.Cleanup.CleanupCatalog.All.First(l => "Tick-" + l.Id == id);
        var tab = Find(window, place.Risk switch
        {
            Cetox.Core.Cleanup.CleanupRisk.Safe => "CategorySafe",
            Cetox.Core.Cleanup.CleanupRisk.CheckFirst => "CategoryCheck",
            Cetox.Core.Cleanup.CleanupRisk.YourFiles => "CategoryYours",
            _ => "CategoryAdmin",
        }).AsTabItem();
        if (!tab.IsSelected) tab.Select();
    }

    private static void Tick(Window window, string id)
    {
        OpenCategoryOf(window, id);
        var box = Find(window, id).AsCheckBox();
        if (box.IsChecked != true) box.Toggle();
        WaitUntil(() => box.IsChecked == true, 5);
    }

    private static string SettingsFile() =>
        Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cetox", "settings.json");

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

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
    /// <summary>Inbox 50: About → Copy diagnostic log copies what Cetox did (the look above is in it) with the user
    /// folder, the user name and the PC name hidden.</summary>
    private static void Diagnostic_log_is_copied_with_paths_and_names_hidden(Window window)
    {
        Find(window, "TabAbout").AsTabItem().Select();
        Find(window, "CopyDiagnostics").AsButton().Invoke();
        WaitUntil(() => Find(window, "DiagnosticsResult").Name.StartsWith("Copied", StringComparison.Ordinal), 10);
        var text = ClipboardText();
        Assert.Contains(" start: Cetox ", text, StringComparison.Ordinal);
        Assert.Contains(" look: ", text, StringComparison.Ordinal);
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.DoesNotContain(profile, text, StringComparison.OrdinalIgnoreCase);
        if (Environment.UserName.Length >= 3) Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
        if (Environment.MachineName.Length >= 3) Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The clipboard's text, read the documented way (OpenClipboard, CF_UNICODETEXT); retried while another
    /// program holds it.</summary>
    private static string ClipboardText()
    {
        for (var i = 0; i < 20; i++)
        {
            if (!NativeClipboard.OpenClipboard(IntPtr.Zero)) { Thread.Sleep(100); continue; }
            try
            {
                var handle = NativeClipboard.GetClipboardData(13);
                if (handle == IntPtr.Zero) return "";
                var p = NativeClipboard.GlobalLock(handle);
                try { return System.Runtime.InteropServices.Marshal.PtrToStringUni(p) ?? ""; }
                finally { NativeClipboard.GlobalUnlock(handle); }
            }
            finally { NativeClipboard.CloseClipboard(); }
        }
        throw new InvalidOperationException("the clipboard stayed busy");
    }

    private static class NativeClipboard
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool OpenClipboard(IntPtr owner);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool CloseClipboard();

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr GetClipboardData(uint format);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr GlobalLock(IntPtr memory);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool GlobalUnlock(IntPtr memory);
    }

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
        // Inbox 67: a result in a live region is announced (LiveRegionChanged), not only shown.
        var heard = 0;
        var listener = window.RegisterAutomationEvent(window.Automation.EventLibrary.Element.LiveRegionChangedEvent, TreeScope.Subtree,
            (_, _) => Interlocked.Increment(ref heard));
        try
        {
            copySelfTest.Invoke();
            WaitUntil(() => Volatile.Read(ref heard) > 0, 10);
        }
        finally
        {
            listener.Dispose();
        }
    }

    /// <summary>Finds an element by its id, waiting up to 10 s: a page's controls appear only after its tab is shown.</summary>
    /// <summary>
    /// Owner's 0.4.0 test, step 2: with "System" chosen, Cetox must repaint at once when Windows switches between light
    /// and dark; in 0.4.0 he had to restart it. Black-box: Windows' app mode is switched the way Settings does it (the
    /// registry value, then the settings-change broadcast) and the window's own pixels are read. The runner's setting is
    /// put back afterwards. Lives in this class so it never runs beside the page test.
    /// </summary>
    // Requirement: WND-03
    [ScreenFact]
    public void Follows_Windows_light_and_dark_while_open()
    {
        var exe = Environment.GetEnvironmentVariable("CETOX_EXE");
        Assert.False(string.IsNullOrEmpty(exe), "CETOX_EXE is not set");
        using var personalize = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        var before = personalize.GetValue("AppsUseLightTheme");
        UseSystemTheme(); // an earlier run may have saved "Light" or "Dark" as the user's choice
        try
        {
            SetAppsLight(personalize, true);
            _app = Application.Launch(new ProcessStartInfo(exe));
            var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
            Assert.NotNull(window);
            window.SetForeground();
            Thread.Sleep(1500);
            Assert.True(SidebarBrightness(window) > 0.6, $"light at start: brightness {SidebarBrightness(window):0.00}");

            SetAppsLight(personalize, false);
            WaitUntil(() => SidebarBrightness(window) < 0.4, 10); // dark without a restart
            SetAppsLight(personalize, true);
            WaitUntil(() => SidebarBrightness(window) > 0.6, 10); // and back
        }
        finally
        {
            if (before is int value) personalize.SetValue("AppsUseLightTheme", value, Microsoft.Win32.RegistryValueKind.DWord);
            else personalize.DeleteValue("AppsUseLightTheme", throwOnMissingValue: false);
            Broadcast();
        }
    }

    private static void UseSystemTheme()
    {
        var file = SettingsFile();
        if (!File.Exists(file)) return;
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))?.AsObject();
        if (json is null || !json.ContainsKey("Theme")) return;
        json.Remove("Theme");
        File.WriteAllText(file, json.ToJsonString());
    }

    private static void SetAppsLight(Microsoft.Win32.RegistryKey personalize, bool light)
    {
        personalize.SetValue("AppsUseLightTheme", light ? 1 : 0, Microsoft.Win32.RegistryValueKind.DWord);
        Broadcast();
    }

    /// <summary>What Windows' Settings app sends after changing the mode.</summary>
    private static void Broadcast() =>
        _ = SendMessageTimeout(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "ImmersiveColorSet", 0x0002, 5000, out _);

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

    /// <summary>Mean brightness (0..1) of the menu column, below the update bar: light look about 0.9, dark about 0.2.</summary>
    private static double SidebarBrightness(Window window)
    {
        using var shot = Capture.Element(window);
        var bitmap = shot.Bitmap;
        double sum = 0;
        var n = 0;
        for (var x = 20; x < Math.Min(190, bitmap.Width); x += 10)
            for (var y = bitmap.Height / 2; y < bitmap.Height - 20; y += 10)
            {
                var p = bitmap.GetPixel(x, y);
                sum += (0.2126 * p.R + 0.7152 * p.G + 0.0722 * p.B) / 255;
                n++;
            }
        return n == 0 ? 0 : sum / n;
    }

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
        var wait = id switch { "TabRunning" => 3000, "TabSpace" => 2000, "TabOverview" => 2500, "TabStatus" => 8000, "TabWindows" => 2500, _ => 700 };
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

    /// <summary>Axe errors on the window: an error counts the first time (inbox 122). Only the list on Running apps, which
    /// rebuilds itself while it is read, can be caught half finished; there (<paramref name="refreshesItself"/>) the scan
    /// runs again after a moment and only errors found both times count.</summary>
    private IEnumerable<string> Scan(int processId, string page, bool refreshesItself = false)
    {
        var first = ScanOnce(processId, page);
        if (first.Count == 0 || !refreshesItself) return first;
        Thread.Sleep(1500);
        var second = ScanOnce(processId, page).ToHashSet(StringComparer.Ordinal);
        foreach (var once in first.Where(e => !second.Contains(e))) output.WriteLine("Axe, seen once only: " + once);
        return first.Where(second.Contains).ToList();
    }

    private static List<string> ScanOnce(int processId, string page)
    {
        var config = Config.Builder.ForProcessId(processId).Build();
        var scanner = ScannerFactory.CreateScanner(config);
        var result = scanner.Scan(null);
        return result.WindowScanOutputs.SelectMany(w => w.Errors)
            .Select(e => $"{page}: {e.Rule?.Description} — {e.Element?.Properties?.GetValueOrDefault("ControlType")} \"{e.Element?.Properties?.GetValueOrDefault("Name")}\"")
            .ToList();
    }
}

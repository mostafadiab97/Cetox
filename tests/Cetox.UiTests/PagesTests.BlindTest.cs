using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Microsoft.Win32;
using Xunit;

namespace Cetox.UiTests;

/// <summary>The faults the blind test of 0.16.0 found on the screen (D-087, inbox 152-162): each test was written from its
/// requirement and seen failing before the fix.</summary>
public sealed partial class PagesTests
{
    private string FocusedId() => _automation.FocusedElement() is { } f ? f.Properties.AutomationId.ValueOrDefault ?? "" : "";

    /// <summary>From the tick to the review with its ways.</summary>
    private static void ReviewTemp(Window window)
    {
        Look(window);
        Tick(window, "Tick-user-temp");
        Find(window, "CleanupReview").AsButton().Invoke();
        WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
    }

    private void Closed()
    {
        try { _app?.Close(); } catch (InvalidOperationException) { }
        _app?.Dispose();
        _app = null;
    }

    private void EndHard()
    {
        _app!.Kill();
        _app.Dispose();
        _app = null;
        Thread.Sleep(1000);
    }

    /// <summary>156: the first "Show log" after a start, with a batch held, by a click and by keyboard.</summary>
    // Requirement: ACT-09, HLD-11
    [ScreenFact]
    public void ACT_09_the_first_Show_log_after_a_start_opens_the_log()
    {
        var (sandbox, files) = OldTempFiles(12, 2000);
        try
        {
            var window = OpenCleanup(sandbox);
            ReviewTemp(window);
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true);
            Find(window, "CleanupAct").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("holding area", StringComparison.Ordinal), 120);
            Assert.DoesNotContain(files, File.Exists);

            // 160, NEV-06: files were moved a moment ago, so no line says that nothing was changed.
            Find(window, "CleanupBack").AsButton().Invoke();
            Looked(window);
            Assert.DoesNotContain("Nothing was changed", TextOf(Find(window, "CleanupStatus")), StringComparison.OrdinalIgnoreCase);

            foreach (var byKeyboard in new[] { false, true })
            {
                Closed();
                window = OpenCleanup(sandbox);
                WaitUntil(() => Seen(window, "HeldRestore") is not null, 30);
                var button = Find(window, "ShowLog").AsButton();
                if (byKeyboard)
                {
                    button.Focus();
                    Keyboard.Type(VirtualKeyShort.SPACE);
                }
                else button.Click();
                WaitUntil(() => Seen(window, "LogText") is not null, 10);
                Assert.NotEqual(button.Name, Find(window, "LogText").Name); // 160, NFR-06: a text is not called like a button
                Assert.DoesNotContain("Show", Find(window, "LogText").Name, StringComparison.Ordinal);
            }
        }
        finally
        {
            Closed();
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>157: Review pressed with the mouse, then Esc once.</summary>
    // Requirement: REV-06
    [ScreenFact]
    public void REV_06_the_first_Esc_goes_back_when_Review_was_pressed_with_the_mouse()
    {
        var (sandbox, _) = OldTempFiles(12, 2000);
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Click();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Thread.Sleep(500);
            output.WriteLine("focus: " + FocusedId());
            Keyboard.Type(VirtualKeyShort.ESCAPE);
            WaitUntil(() => Seen(window, "CleanupReview") is not null, 5);
            Assert.True(Find(window, "Tick-user-temp").AsCheckBox().IsChecked == true);

            // 160, WND-07: from the list the Tab key reaches "Save list as text" before the ways, not as the very last.
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Find(window, "ReviewList").Focus();
            var way = new List<string>();
            for (var i = 0; i < 12 && !way.Contains("CleanupAct"); i++)
            {
                Keyboard.Type(VirtualKeyShort.TAB);
                Thread.Sleep(150);
                way.Add(FocusedId());
            }
            output.WriteLine("tab order: " + string.Join(", ", way));
            Assert.Contains("SaveList", way);
            Assert.Contains("CleanupAct", way);
            Assert.True(way.IndexOf("SaveList") < way.FindIndex(w => w.StartsWith("Way", StringComparison.Ordinal)), "Save comes after the ways");
        }
        finally
        {
            Closed();
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>152: ended hard in the middle of holding, then in the middle of the restore. Each time the first window after the
    /// start, whatever page it shows, says which of the two it was and how many files are still held.</summary>
    // Requirement: ACT-06, NEV-06, LOK-08
    [ScreenFact]
    public void ACT_06_the_first_window_says_what_was_broken_off_and_what_is_still_held()
    {
        var (sandbox, files) = OldTempFiles(4000, 3000);
        try
        {
            var window = OpenCleanup(sandbox);
            ReviewTemp(window);
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true);
            Find(window, "CleanupAct").AsButton().Invoke();
            var until = DateTime.UtcNow.AddSeconds(60);
            while (files.Count(File.Exists) > files.Count - 400 && DateTime.UtcNow < until) { }
            EndHard();
            var held = files.Count - files.Count(File.Exists);
            Assert.InRange(held, 1, files.Count - 1);

            window = StartIn("light", true, "--sandbox", sandbox);
            WaitUntil(() => Seen(window, "StartNotice") is not null, 60);
            var said = TextOf(Find(window, "StartNotice"));
            output.WriteLine($"{held} held: {said}");
            Assert.Contains("during a cleaning", said, StringComparison.Ordinal);
            Assert.Contains($"{held.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} files are still held", said, StringComparison.Ordinal);

            Find(window, "TabCleanup").AsTabItem().Select();
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRestore")) is { IsEnabled: true }, 60);
            Find(window, "HeldRestore").AsButton().Invoke();
            until = DateTime.UtcNow.AddSeconds(60);
            while (files.Count(File.Exists) < files.Count - held + Math.Min(200, held / 2) && DateTime.UtcNow < until) { }
            EndHard();
            held = files.Count - files.Count(File.Exists);
            Assert.InRange(held, 1, files.Count - 1);

            window = StartIn("light", true, "--sandbox", sandbox);
            WaitUntil(() => Seen(window, "StartNotice") is not null, 60);
            said = TextOf(Find(window, "StartNotice"));
            output.WriteLine($"{held} held: {said}");
            Assert.Contains("during a restore", said, StringComparison.Ordinal);
            Assert.DoesNotContain("cleaning", said, StringComparison.Ordinal);
            Assert.DoesNotContain("removed", said, StringComparison.Ordinal);
            Assert.Contains($"{held.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} files are still held", said, StringComparison.Ordinal);
            NoProblems(Scan(_app!.ProcessId, "start notice").ToList());
            Shoot(window, "light-start-notice");

            // 154, seen whole: restore the rest, look again, and every file is offered again.
            Find(window, "TabCleanup").AsTabItem().Select();
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRestore")) is { IsEnabled: true }, 60);
            Find(window, "HeldRestore").AsButton().Invoke();
            WaitUntil(() => files.All(File.Exists), 300);
            WaitUntil(() => TextOf(Find(window, "HoldingResult")).Contains("Restored:", StringComparison.Ordinal), 300);
            ReviewTemp(window);
            output.WriteLine("again: " + TextOf(Find(window, "ReviewSummary")));
            Assert.Contains(files.Count.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), TextOf(Find(window, "ReviewSummary")), StringComparison.Ordinal);
        }
        finally
        {
            Closed();
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>153: a closed folder deep in a temporary folder is named on the page and in the result.</summary>
    // Requirement: LOK-05, ACT-03
    [ScreenFact]
    public void LOK_05_a_folder_that_could_not_be_read_is_said_on_the_page_and_in_the_result()
    {
        var (sandbox, files) = OldTempFiles(12, 2000);
        var closed = Path.Join(sandbox, "AppData", "Local", "Temp", "t0", "closed");
        var outer = new DirectoryInfo(Path.GetDirectoryName(closed)!);
        var old = outer.LastWriteTimeUtc;
        var info = Directory.CreateDirectory(closed);
        foreach (var d in new[] { info, outer }) { d.CreationTimeUtc = old; d.LastWriteTimeUtc = old; }
        var locked = new Cetox.Tests.LockedFolder(closed);
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            Assert.Contains(Find(window, "CleanupGroups").FindAllDescendants(cf => cf.ByControlType(ControlType.Text)), e => (e.Name ?? "").Contains("1 folder could not be read", StringComparison.Ordinal));
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Find(window, "CleanupAct").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "ResultText")).Length > 0 && Seen(window, "ShowWhich") is not null, 120);
            output.WriteLine(TextOf(Find(window, "ResultText")));
            Assert.Contains("1 folder could not be read", TextOf(Find(window, "ResultText")), StringComparison.Ordinal);
            Assert.Contains(files, f => !File.Exists(f));
        }
        finally
        {
            Closed();
            locked.Dispose();
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>159: a company switched the Recycle Bin off. The way is off, and its words name the rule, not "no room".</summary>
    // Requirement: WAY-07
    [ScreenFact]
    public void WAY_07_the_rule_of_a_company_is_named()
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", value = "NoRecycleFiles";
        object? before;
        using (var k = Registry.CurrentUser.CreateSubKey(key))
        {
            before = k.GetValue(value);
            k.SetValue(value, 1, RegistryValueKind.DWord);
        }
        var (sandbox, _) = OldTempFiles(12, 2000);
        try
        {
            var window = OpenCleanup(sandbox);
            ReviewTemp(window);
            var bin = Find(window, "WayRecycle");
            output.WriteLine(bin.Name);
            Assert.False(bin.IsEnabled);
            Assert.Contains("organization", bin.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("room", bin.Name, StringComparison.Ordinal);
        }
        finally
        {
            Closed();
            using (var k = Registry.CurrentUser.CreateSubKey(key))
                if (before is null) k.DeleteValue(value, throwOnMissingValue: false);
                else k.SetValue(value, before);
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>160: no part of any page is read out under a name of the program's code.</summary>
    // Requirement: NFR-06
    [ScreenFact]
    public void NFR_06_nothing_is_read_out_by_a_name_from_the_code()
    {
        var (sandbox, _) = OldTempFiles(6, 2000);
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            var found = new List<string>();
            foreach (var tab in new[] { "TabOverview", "TabSpace", "TabCleanup", "TabStartup", "TabRunning", "TabWindows", "TabStatus", "TabReport", "TabAbout" })
            {
                Find(window, tab).AsTabItem().Select();
                if (tab == "TabWindows") Find(window, "Switch-Tips", 20);
                Thread.Sleep(1500);
                found.AddRange(window.FindAllDescendants().Select(e => e.Properties.Name.ValueOrDefault ?? "")
                    .Where(n => n.Contains("Cetox.App.", StringComparison.Ordinal) || n.Contains("Cetox.Core.", StringComparison.Ordinal)).Distinct().Select(n => $"{tab}: {n}"));
            }
            Assert.True(found.Count == 0, string.Join("\n", found));
        }
        finally
        {
            Closed();
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>160: a damaged settings file is put aside, and the first window says so in one line.</summary>
    // Requirement: NEV-06
    [ScreenFact]
    public void NEV_06_a_damaged_settings_file_is_said()
    {
        var file = SettingsFile();
        var before = File.Exists(file) ? File.ReadAllBytes(file) : null;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var broken = Directory.GetFiles(Path.GetDirectoryName(file)!, "settings.json.broken-*");
        var (sandbox, _) = OldTempFiles(1, 100);
        File.WriteAllText(file, "{ \"CheckForUpdatesAtStart\": fal");
        try
        {
            var window = StartIn("light", true, "--sandbox", sandbox);
            WaitUntil(() => Seen(window, "StartNotice") is not null, 30);
            output.WriteLine(TextOf(Find(window, "StartNotice")));
            Assert.Contains("settings file was damaged", TextOf(Find(window, "StartNotice")), StringComparison.Ordinal);
            Find(window, "StartNoticeClose").AsButton().Invoke();
            WaitUntil(() => Seen(window, "StartNotice") is null, 5);
        }
        finally
        {
            Closed();
            foreach (var f in Directory.GetFiles(Path.GetDirectoryName(file)!, "settings.json.broken-*").Except(broken)) File.Delete(f);
            if (before is null) File.Delete(file);
            else File.WriteAllBytes(file, before);
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>160: Windows had no value for tips; Undo leaves none behind.</summary>
    // Requirement: WIN-01
    [ScreenFact]
    public void WIN_01_Undo_leaves_no_value_where_none_was()
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", value = "SubscribedContent-338389Enabled";
        object? Value() { using var k = Registry.CurrentUser.OpenSubKey(key); return k?.GetValue(value); }
        var before = Value();
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(key)) k.DeleteValue(value, throwOnMissingValue: false);
            var window = StartIn("light", true);
            Find(window, "TabWindows").AsTabItem().Select();
            Find(window, "Switch-Tips", 15).AsButton().Invoke();
            WaitUntil(() => Equals(Value(), 0), 10);
            Find(window, "SwitchUndo-Tips").AsButton().Invoke();
            WaitUntil(() => !Equals(Value(), 0), 10);
            Assert.Null(Value());
        }
        finally
        {
            Closed();
            using var k = Registry.CurrentUser.CreateSubKey(key);
            if (before is null) k.DeleteValue(value, throwOnMissingValue: false);
            else k.SetValue(value, before);
        }
    }

    /// <summary>163: a tip setting the organization set (the rule of this test's own account): said, and no button.</summary>
    // Requirement: WIN-03
    [ScreenFact]
    public void WIN_03_a_setting_of_the_organization_has_no_button()
    {
        const string key = @"Software\Policies\Microsoft\Windows\CloudContent", value = "DisableSoftLanding";
        object? before;
        using (var k = Registry.CurrentUser.CreateSubKey(key)) { before = k.GetValue(value); k.SetValue(value, 1, RegistryValueKind.DWord); }
        try
        {
            var window = StartIn("light", true);
            Find(window, "TabWindows").AsTabItem().Select();
            Find(window, "Switch-PowerMode", 20);
            Assert.Null(Seen(window, "Switch-Tips"));
            Assert.Contains(Find(window, "WindowsCards").FindAllDescendants(cf => cf.ByControlType(ControlType.Text)), e => e.Name == Cetox.Core.Texts.English.SwitchLocked);
        }
        finally
        {
            Closed();
            using var k = Registry.CurrentUser.CreateSubKey(key);
            if (before is null) k.DeleteValue(value, throwOnMissingValue: false);
            else k.SetValue(value, before);
        }
    }

    /// <summary>163: a folder a removed program left behind is offered, and nothing of it is ticked by Cetox.</summary>
    // Requirement: DUP-08, NEV-02
    [ScreenFact]
    public void DUP_08_a_leftover_is_offered_and_not_ticked()
    {
        var (sandbox, _) = OldTempFiles(1, 100);
        var folder = Path.Join(sandbox, "AppData", "Roaming", "Qzvgonetool");
        var file = Path.Join(folder, "data.bin");
        Directory.CreateDirectory(folder);
        using (var f = File.Create(file)) f.SetLength(101L << 20);
        var old = DateTime.UtcNow.AddDays(-400);
        File.SetCreationTimeUtc(file, old);
        File.SetLastWriteTimeUtc(file, old);
        Directory.SetCreationTimeUtc(folder, old);
        Directory.SetLastWriteTimeUtc(folder, old);
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Tick(window, "Tick-leftovers");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "ReviewList").FindAllChildren().Any(i => (i.Name ?? "").Contains("Qzvgonetool", StringComparison.Ordinal)), 120);
            Assert.False(Find(window, "CleanupAct").IsEnabled, "nothing is ticked by Cetox");
        }
        finally
        {
            Closed();
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>162 (D-088): Windows' own files can only be deleted permanently; even then the user selects it. Until then the
    /// button is off and a line says what to do; also after Back and a new review.</summary>
    // Requirement: WAY-03
    [ScreenFact]
    public void WAY_03_the_only_way_for_administrator_places_is_not_selected()
    {
        var folder = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp", "qzv-ui-way-" + Guid.NewGuid().ToString("N")[..8]);
        var file = Path.Join(folder, "old.tmp");
        var old = DateTime.UtcNow.AddDays(-3);
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(file, new byte[4096]);
            File.SetCreationTimeUtc(file, old);
            File.SetLastWriteTimeUtc(file, old);
            Directory.SetCreationTimeUtc(folder, old);
            Directory.SetLastWriteTimeUtc(folder, old);
            var window = StartIn("light", true);
            Find(window, "TabCleanup").AsTabItem().Select();
            Look(window);
            Tick(window, "Tick-windows-temp");
            for (var round = 0; round < 2; round++)
            {
                Find(window, "CleanupReview").AsButton().Invoke();
                WaitUntil(() => Seen(window, "WayPermanent") is not null, 120);
                Thread.Sleep(500);
                var way = Find(window, "WayPermanent").AsRadioButton();
                Assert.False(way.IsChecked, "round " + round);
                var act = Find(window, "CleanupAct");
                Assert.False(act.IsEnabled);
                output.WriteLine($"{act.Name} | {TextOf(Find(window, "WayWhy"))}");
                Assert.Contains("Select", TextOf(Find(window, "WayWhy")), StringComparison.Ordinal);
                way.Click();
                WaitUntil(() => act.IsEnabled, 5);
                Assert.Contains("Delete", act.Name, StringComparison.OrdinalIgnoreCase);
                Find(window, "CleanupBack").AsButton().Invoke();
                WaitUntil(() => Seen(window, "CleanupReview") is not null, 10);
            }
            Assert.True(File.Exists(file));
        }
        finally
        {
            Closed();
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}

using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Microsoft.Win32;
using Xunit;

namespace Cetox.UiTests;

/// <summary>Screen tests of the keyboard entries WND-11 and WND-12.</summary>
public sealed partial class PagesTests
{
    // Requirement: WND-11
    [ScreenFact]
    public void WND_11_F5_does_what_the_pages_button_does()
    {
        var (sandbox, _) = OldTempFiles(3, 100);
        try
        {
            var window = CleanupIn("light", sandbox);
            string Status() => Seen(window, "CleanupStatus") is { } line ? TextOf(line) : ""; // not on screen before the first look
            var look = Find(window, "CleanupLook").AsButton();
            Assert.False(Status().StartsWith("Looked at", StringComparison.Ordinal), "not looked yet");
            Find(window, "TabCleanup").Focus();
            Keyboard.Type(VirtualKeyShort.F5);
            WaitUntil(() => look.IsEnabled && Status().StartsWith("Looked at", StringComparison.Ordinal), 300);

            // On the review the button is not there: F5 leaves the review as it is.
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Keyboard.Type(VirtualKeyShort.F5);
            Thread.Sleep(1000); // a look would show within this time
            Assert.True(Find(window, "CleanupAct") is { IsEnabled: true, IsOffscreen: false }, "F5 changed the review");
            Keyboard.Type(VirtualKeyShort.ESCAPE);
            WaitUntil(() => Seen(window, "CleanupLook") is not null, 10);

            // The help of a page with such a button names the key; a page without one does not.
            string Help(string tab)
            {
                Find(window, tab).AsTabItem().Select();
                Find(window, "HelpButton").AsButton().Invoke();
                // The help is a small window of its own.
                AutomationElement? Shown() => _app!.GetAllTopLevelWindows(_automation).SelectMany(w => w.FindAllDescendants(cf => cf.ByAutomationId("HelpText")))
                    .Concat(_automation.GetDesktop().FindAllDescendants(cf => cf.ByAutomationId("HelpText"))).FirstOrDefault();
                WaitUntil(() => Shown() is { } h && TextOf(h).Length > 0, 10);
                var text = TextOf(Shown()!);
                Keyboard.Type(VirtualKeyShort.ESCAPE);
                WaitUntil(() => Shown() is null, 10);
                return text;
            }
            Assert.Contains("F5", Help("TabCleanup"), StringComparison.Ordinal);
            Assert.Contains("F5", Help("TabSpace"), StringComparison.Ordinal);
            Assert.DoesNotContain("F5", Help("TabAbout"), StringComparison.Ordinal);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    // Requirement: WND-12
    [ScreenFact]
    public void WND_12_the_space_bar_ticks_a_startup_row()
    {
        const string name = "CetoxUiTestSpace";
        const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        using (var key = Registry.CurrentUser.CreateSubKey(run)) key.SetValue(name, @"C:\Windows\System32\notepad.exe /cetox-test");
        try
        {
            var window = StartIn("light", true);
            Find(window, "TabStartup").AsTabItem().Select();
            var tick = Find(window, "StartupTick-" + name).AsCheckBox();
            var row = Find(window, "StartupList").FindAllChildren(cf => cf.ByControlType(ControlType.DataItem))
                .First(r => r.FindFirstDescendant(cf => cf.ByAutomationId("StartupTick-" + name)) is not null);
            row.Focus();
            Assert.False(Find(window, "StartupTurnOff").IsEnabled);
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitUntil(() => tick.IsChecked == true, 5);
            Assert.True(Find(window, "StartupTurnOff").IsEnabled, "the page knows of the tick");
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitUntil(() => tick.IsChecked == false, 5);
            Assert.False(Find(window, "StartupTurnOff").IsEnabled);

            // On the box itself the space bar still ticks once, not twice.
            tick.Focus();
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitUntil(() => tick.IsChecked == true, 5);
        }
        finally
        {
            using var key = Registry.CurrentUser.OpenSubKey(run, writable: true);
            key?.DeleteValue(name, throwOnMissingValue: false);
        }
    }

    // Requirement: WND-12
    [ScreenFact]
    public void WND_12_the_space_bar_ticks_a_file_in_the_review()
    {
        var (sandbox, _) = OldTempFiles(1, 100);
        foreach (var place in new[] { "Downloads", "Documents" }) OldFile(sandbox, place + @"\single.bin", 11 << 20, 4);
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Choose(window, "CategoryYours");
            Tick(window, "Tick-duplicates");
            Find(window, "CleanupReview").AsButton().Invoke();
            AutomationElement? Row(string place) => Find(window, "ReviewList").FindAllChildren()
                .FirstOrDefault(i => (i.Name ?? "").EndsWith(place + @"\single.bin", StringComparison.OrdinalIgnoreCase));
            WaitUntil(() => Row("Downloads") is not null, 120);
            var act = Find(window, "CleanupAct");
            Assert.False(act.IsEnabled, "nothing is ticked by Cetox");

            Row("Downloads")!.Focus();
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitUntil(() => act.IsEnabled, 5);
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitUntil(() => !act.IsEnabled, 5);

            // The copy that stays has no tick box: the space bar ticks nothing (NEV-02).
            Row("Documents")!.Focus();
            Keyboard.Type(VirtualKeyShort.SPACE);
            Thread.Sleep(500);
            Assert.False(act.IsEnabled, "the copy that stays was ticked");
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }
}

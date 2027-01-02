using System.Text.RegularExpressions;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace Cetox.UiTests;

/// <summary>Free space that goes or comes back while the review stands open (inbox 176).</summary>
public sealed partial class PagesTests
{
    // Requirement: WAY-05, WAY-01
    [ScreenFact]
    public void WAY_05_room_that_goes_or_comes_back_while_the_review_is_open_is_noticed()
    {
        var hold = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady && !Path.GetTempPath().StartsWith(d.Name, StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.NotEmpty(hold);
        var (sandbox, files) = OldTempFiles(6, 2000);
        var download = Aged(Path.Join(sandbox, @"Downloads\qzv-old.bin"), 1 << 20, 200);
        var fill = hold.Select(d => Path.Join(d.Name, "cetox-test-room-" + Guid.NewGuid().ToString("N")[..8])).ToList();
        void Fill() // less stays free than Cetox keeps free there; the room is taken without writing anything
        {
            foreach (var (drive, path) in hold.Zip(fill))
            {
                using var f = new FileStream(path, FileMode.CreateNew);
                f.SetLength(Math.Max(0, drive.AvailableFreeSpace - WayChooser.Margin / 2));
            }
        }
        void Empty() => fill.ForEach(File.Delete);
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Tick(window, "Tick-user-temp");
            Tick(window, "Tick-" + CleanupCatalog.OldDownloads);
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            bool Holding() => Find(window, "WayHolding").IsEnabled;
            var box = Find(window, "ReviewList").FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox))
                .Single(c => (c.Name ?? "").Contains(download, StringComparison.OrdinalIgnoreCase)).AsCheckBox();
            Assert.True(Holding());

            Fill();
            box.Toggle();
            WaitUntil(() => !Holding(), 15);
            Empty();
            box.Toggle();
            WaitUntil(Holding, 15);

            // At the button: it goes nowhere where there is no room any more, and says so.
            Find(window, "WayHolding").AsRadioButton().IsChecked = true;
            Fill();
            Find(window, "CleanupAct").AsButton().Invoke();
            WaitUntil(() => Seen(window, "WayHolding") is { IsEnabled: false }, 30);
            output.WriteLine(TextOf(Find(window, "ReviewSummary")));
            Assert.Matches(new Regex("free space", RegexOptions.IgnoreCase), TextOf(Find(window, "ReviewSummary")));
            Assert.All(files, f => Assert.True(File.Exists(f), f));
            Assert.Null(Seen(window, "ResultText"));

            // When the window comes to the front again.
            Empty();
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Minimized);
            Thread.Sleep(500);
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
            window.SetForeground();
            WaitUntil(() => Seen(window, "WayHolding") is { IsEnabled: true }, 15);
        }
        finally
        {
            Empty();
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }
}

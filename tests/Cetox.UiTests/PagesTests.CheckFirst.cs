using System.Text.RegularExpressions;
using Cetox.Core;
using Cetox.Core.Cleanup;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace Cetox.UiTests;

/// <summary>CHK-01 to CHK-04 on screen: "Check first" places and old downloads. Written before the code (D-079).</summary>
public sealed partial class PagesTests
{
    private static readonly string[] CheckFirstPlaces = ["teams-cache", "spotify-cache", "package-caches", "embedded-tool-caches"];

    private static string Aged(string path, int bytes, int daysOld)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = new byte[bytes];
        new Random(bytes).NextBytes(data);
        File.WriteAllBytes(path, data);
        var old = DateTime.UtcNow.AddDays(-daysOld);
        File.SetCreationTimeUtc(path, old);
        File.SetLastWriteTimeUtc(path, old);
        Directory.SetCreationTimeUtc(Path.GetDirectoryName(path)!, old);
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(path)!, old);
        return path;
    }

    /// <summary>An old file in the first folder the place names, inside the sandbox.</summary>
    private static string InPlace(string sandbox, string id)
    {
        var place = CleanupCatalog.All.Single(l => l.Id == id);
        var folder = place.Paths[0].Replace("{LocalAppData}", Path.Join(sandbox, "AppData", "Local"), StringComparison.OrdinalIgnoreCase)
            .Replace("{AppData}", Path.Join(sandbox, "AppData", "Roaming"), StringComparison.OrdinalIgnoreCase)
            .Replace("{UserProfile}", sandbox, StringComparison.OrdinalIgnoreCase).Replace("*", "Qz", StringComparison.Ordinal);
        Assert.StartsWith(sandbox, folder, StringComparison.OrdinalIgnoreCase);
        return Aged(Path.Join(folder, place.FilePattern?.Replace("*", "qz", StringComparison.Ordinal) ?? "qzv-cache.bin"), 300_000, 200);
    }

    /// <summary>All three ways can be chosen, and "delete permanently" is not chosen by Cetox.</summary>
    private static void ThreeWays(Window window)
    {
        foreach (var way in new[] { "WayHolding", "WayRecycle", "WayPermanent" }) Assert.True(Find(window, way).IsEnabled, way);
        Assert.False(Find(window, "WayPermanent").AsRadioButton().IsChecked == true, "permanent never pre-selected");
    }

    private static void HoldThem(Window window)
    {
        Find(window, "WayHolding").AsRadioButton().IsChecked = true;
        WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 10);
        Find(window, "CleanupAct").AsButton().Invoke();
        WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("to the holding area on drive", StringComparison.Ordinal), 300);
    }

    private static void RestoreThem(Window window)
    {
        Find(window, "RestoreBatch").AsButton().Invoke();
        WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("Restored:", StringComparison.Ordinal), 120);
    }

    // Requirement: CHK-01, CHK-02, CHK-03, LOK-11
    [ScreenFact]
    public void CHK_01_each_place_has_an_empty_tick_box_and_its_cost_also_after_Tick_all_Safe()
    {
        var (sandbox, _) = OldTempFiles(30, 2000);
        foreach (var id in CheckFirstPlaces) InPlace(sandbox, id);
        Aged(Path.Join(sandbox, "Downloads", "qzv-old.bin"), 300_000, 200);
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            string[] all = [.. CheckFirstPlaces, CleanupCatalog.OldDownloads];
            void NoneTicked(string when)
            {
                foreach (var id in all)
                {
                    OpenCategoryOf(window, "Tick-" + id);
                    Assert.True(Find(window, "Tick-" + id).AsCheckBox().IsChecked == false, $"{id} is ticked {when}");
                }
            }
            NoneTicked("after the look");
            foreach (var id in all) // CHK-02: readable before any tick
            {
                OpenCategoryOf(window, "Tick-" + id);
                Find(window, "Tick-" + id);
                var loss = Texts.English.CleanupPlaces[id].Loss;
                WaitUntil(() => Find(window, "CleanupGroups").FindAllDescendants(cf => cf.ByControlType(ControlType.Text))
                    .Any(t => (t.Name ?? "").Contains(loss, StringComparison.Ordinal)), 10);
            }
            Choose(window, "CategoryCheck");
            var problems = Scan(_app!.ProcessId, "check first").ToList();

            Find(window, "TickAllSafe").AsButton().Invoke(); // pressed while "Check first" is open
            AutomationElement? Selected(string id) => window.FindFirstDescendant(cf => cf.ByAutomationId("Untick-" + id)); // also when scrolled away
            WaitUntil(() => Selected("user-temp") is not null, 10);
            NoneTicked("after Tick all Safe places");
            foreach (var id in all) Assert.Null(Selected(id)); // nor in the list of what is selected
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    // Requirement: CHK-01, CHK-04, NEV-01
    [ScreenFact]
    public void CHK_04_a_ticked_Teams_cache_goes_through_the_review_and_comes_back()
    {
        var (sandbox, _) = OldTempFiles(1, 100);
        var cache = InPlace(sandbox, "teams-cache");
        var spotify = InPlace(sandbox, "spotify-cache"); // offered, but not ticked
        var signIn = Aged(Path.Join(sandbox, @"AppData\Roaming\Microsoft\Teams\Local Storage\leveldb\000003.log"), 500, 200);
        var (bytes, kept) = (File.ReadAllBytes(cache), File.ReadAllBytes(signIn));
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Tick(window, "Tick-teams-cache");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Assert.Matches(@"^1 file\b", TextOf(Find(window, "ReviewSummary")));
            ThreeWays(window);
            HoldThem(window);
            Assert.False(File.Exists(cache));
            Assert.True(File.Exists(spotify));
            RestoreThem(window);
            Assert.Equal(bytes, File.ReadAllBytes(cache));
            Assert.Equal(kept, File.ReadAllBytes(signIn));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>A tick on the place only leads to the review; there each old file has its own empty tick box.</summary>
    // Requirement: CHK-03, CHK-04, REV-04
    [ScreenFact]
    public void CHK_03_old_downloads_are_ticked_one_by_one_and_come_back()
    {
        var (sandbox, _) = OldTempFiles(1, 100);
        var one = Aged(Path.Join(sandbox, @"Downloads\qzv-one.bin"), 3 << 20, 200);
        var two = Aged(Path.Join(sandbox, @"Downloads\Trip\qzv-two.bin"), 5 << 20, 400);
        var young = Aged(Path.Join(sandbox, @"Downloads\qzv-young.bin"), 4 << 20, 20);
        var (bytes, written) = (File.ReadAllBytes(one), File.GetLastWriteTimeUtc(one));
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Tick(window, "Tick-" + CleanupCatalog.OldDownloads);
            Find(window, "CleanupReview").AsButton().Invoke();
            var list = Find(window, "ReviewList");
            AutomationElement[] Rows(string path) => list.FindAllChildren().Where(i => (i.Name ?? "").Contains(path, StringComparison.OrdinalIgnoreCase)).ToArray();
            CheckBox Box(string path) => Assert.Single(list.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox)),
                c => (c.Name ?? "").Contains(path, StringComparison.OrdinalIgnoreCase)).AsCheckBox();
            WaitUntil(() => Rows(one).Length > 0 && Rows(two).Length > 0, 120);

            foreach (var (path, mb) in new[] { (one, 3), (two, 5) })
            {
                var row = Assert.Single(Rows(path));
                Assert.True(Box(path).IsChecked == false, "ticked by Cetox: " + path);
                // What the row says beside its path: the size, and the age or the date.
                var said = string.Join(" | ", row.FindAllDescendants().Select(e => e.Properties.Name.ValueOrDefault ?? "").Prepend(row.Name))
                    .Replace(path, "", StringComparison.OrdinalIgnoreCase);
                output.WriteLine("row: " + said);
                Assert.Matches($@"(?<![\d.,]){mb}([.,]0+)? MB\b", said);
                Assert.Matches(@"\b20\d\d\b|\b\d+ (day|week|month|year)s?\b", said);
            }
            Assert.Empty(Rows(young));
            Assert.False(Find(window, "CleanupAct").IsEnabled, "nothing is ticked, so nothing can go");
            var problems = Scan(_app!.ProcessId, "old downloads").ToList();

            Box(one).Toggle();
            WaitUntil(() => Regex.IsMatch(TextOf(Find(window, "ReviewSummary")), @"^1 file\b") && Find(window, "CleanupAct").IsEnabled, 10);
            Assert.True(Box(two).IsChecked == false);
            ThreeWays(window);
            HoldThem(window);
            Assert.False(File.Exists(one));
            Assert.True(File.Exists(two) && File.Exists(young));
            RestoreThem(window);
            Assert.Equal(bytes, File.ReadAllBytes(one));
            Assert.Equal(written, File.GetLastWriteTimeUtc(one));
            Assert.True(File.Exists(two) && File.Exists(young));
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }
}

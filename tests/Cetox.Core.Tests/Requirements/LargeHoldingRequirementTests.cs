using System.Text.RegularExpressions;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>HLD-12, WAY-09 and CHK-02 as far as they can be checked without Windows: the lists of a very large cleaning, the
/// way offered for it, and the words about own work. Written from the requirements, before the code (D-079).</summary>
public sealed class LargeHoldingRequirementTests
{
    private const string Plan = "20270102-101500-0a1b", Part = "20270102-101500-0a1c";
    private static readonly string Fingerprint = string.Concat(Enumerable.Repeat("0123456789ABCDEF", 4));

    private static HeldEntry Entry(string inPlace) => new(@"C:\Users\Example\AppData\Local\" + inPlace,
        $@"D:\Cetox Holding\S-1-5-21-1\{Part}\files\C\Users\Example\AppData\Local\" + inPlace, 200, Fingerprint);

    /// <summary>The id that holds the parts of one cleaning together comes back from the stored list, beside everything else.</summary>
    // Requirement: HLD-12
    [Fact]
    public void HLD_12_a_list_with_a_group_comes_back_as_it_was_stored()
    {
        var day = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var list = new HoldingManifest(HoldingManifest.CurrentVersion, Part, "D:", new DateTimeOffset(2027, 1, 2, 10, 15, 0, TimeSpan.Zero), HoldingManifest.Held,
            [Entry(@"tool\a.bin"), Entry(@"tool\ملف & + 📁.bin")], KeepDays: 30, Dates: [new FolderDate(@"C:\Users\Example\AppData\Local\tool", day, day)], Group: Plan);
        var back = HoldingManifest.FromJson(list.ToJson());
        Assert.NotNull(back);
        Assert.Equal(Plan, back.Group);
        Assert.Equal(Part, back.BatchId);
        Assert.Equal(list.Files, back.Files);
        Assert.Equal(list.Dates, back.Dates);
        Assert.Equal((list.Made, list.State, list.KeepDays), (back.Made, back.State, back.KeepDays));
    }

    /// <summary>Cetox 0.17.0 reads version 1 only: a part of a large cleaning must not call itself anything newer.</summary>
    // Requirement: HLD-12
    [Fact]
    public void HLD_12_the_stored_lists_keep_the_version_that_0_17_0_reads()
    {
        Assert.Equal(1, HoldingManifest.CurrentVersion);
        Assert.Equal(64 << 20, HoldingManifest.MaxBytes);
    }

    /// <summary>A list as an older Cetox wrote it: it knows nothing of groups.</summary>
    // Requirement: HLD-12
    [Fact]
    public void HLD_12_a_list_of_an_older_version_without_a_group_is_read()
    {
        var json = $$"""
            {
              "Version": 1,
              "BatchId": "{{Part}}",
              "Drive": "D:",
              "Made": "2026-12-20T09:00:00+00:00",
              "State": "held",
              "Files": [
                {
                  "Original": "C:\\Users\\Example\\AppData\\Local\\tool\\a.bin",
                  "Held": "D:\\Cetox Holding\\S-1-5-21-1\\{{Part}}\\files\\C\\Users\\Example\\AppData\\Local\\tool\\a.bin",
                  "Size": 200,
                  "Sha256": "{{Fingerprint}}"
                }
              ]
            }
            """;
        var back = HoldingManifest.FromJson(json);
        Assert.NotNull(back);
        Assert.Null(back.Group);
        Assert.Equal(Entry(@"tool\a.bin"), Assert.Single(back.Files));
    }

    private const long Gb = 1L << 30;

    /// <summary>300,000 files of 200 bytes with paths of about 200 characters, as in a package cache.</summary>
    private static readonly Lazy<IReadOnlyList<PlannedFile>> Many = new(() =>
    {
        const string root = @"C:\Users\Example\AppData\Local\packages";
        return [.. Enumerable.Range(0, 300_000).Select(i => new PlannedFile(
            $@"{root}\{i / 3000:000}-{new string('p', 70)}\{i / 10:00000}-{new string('v', 50)}\f_{i:000000}.bin", 200, DateTime.UnixEpoch, "package-caches", root))];
    });

    private static WayJudgement Judge(long freeOnD) => WayChooser.Judge(
        [new DriveSpace("C:", true, true, 100 * Gb, false), new DriveSpace("D:", true, true, freeOnD, true)], "C:", Many.Value,
        new Dictionary<string, BinRoom?> { ["C:"] = new(25 * Gb, 0) });

    // Requirement: WAY-09, HLD-12
    [Fact]
    public void WAY_09_the_holding_area_is_offered_and_pre_selected_for_300_000_files()
    {
        Assert.InRange(Many.Value[^1].Path.Length, 180, 220);
        var judged = Judge(200 * Gb);
        Assert.Equal(["D:"], judged.HoldDrives);
        Assert.Equal((RemoveWay.HoldingArea, "D:", PreselectWhy.HoldingArea), (judged.Preselect.Way, judged.Preselect.HoldingDrive, judged.Preselect.Why));
        Assert.Equal(RemoveWay.HoldingArea, judged.Way(null));
    }

    /// <summary>The number of files opens no way that the room closes.</summary>
    // Requirement: WAY-09
    [Fact]
    public void WAY_09_without_room_the_holding_area_is_neither_offered_nor_pre_selected()
    {
        var judged = Judge(10L << 20); // the files alone are about 57 MB
        Assert.Empty(judged.HoldDrives);
        Assert.NotEqual(RemoveWay.HoldingArea, judged.Preselect.Way);
        Assert.Null(judged.Preselect.HoldingDrive);
    }

    /// <summary>A person's own work can lie in these places: changes made inside a downloaded package. No new download brings
    /// them back, so the line before the tick says it.</summary>
    // Requirement: CHK-02
    [Theory]
    [InlineData("embedded-tool-caches")]
    [InlineData("package-caches")]
    public void CHK_02_the_words_say_that_own_changes_inside_go_too(string id) =>
        Assert.Matches(new Regex(@"\b(your|own|you)\b[^.;]*\b(chang|edit)|\b(chang|edit)\w*[^.;]*\b(your|own|you)\b", RegexOptions.IgnoreCase), Texts.English.CleanupPlaces[id].Loss);

    /// <summary>Board packages bring example projects, which people open and work on where they lie.</summary>
    // Requirement: CHK-02
    [Fact]
    public void CHK_02_the_words_say_that_example_projects_go_too() =>
        Assert.Matches(new Regex(@"\bexample\b[^.;]*\bprojects?\b", RegexOptions.IgnoreCase), Texts.English.CleanupPlaces["embedded-tool-caches"].Loss);
}

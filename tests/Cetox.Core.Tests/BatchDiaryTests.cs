using Cetox.Core.Actions;
using Cetox.Core.Diagnostics;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>What a batch leaves behind besides files: the time of its parts, and the dates of the folders it touched (inbox 105, 106).</summary>
public sealed class BatchDiaryTests
{
    [Fact]
    public void The_time_of_each_part_is_added_up_the_longest_first()
    {
        var times = PartTimes.Start();
        for (var i = 0; i < 3; i++) using (PartTimes.Time("quick")) { }
        using (PartTimes.Time("slow")) Thread.Sleep(30);
        var line = times.Finish();
        Assert.StartsWith("total ", line, StringComparison.Ordinal);
        Assert.Contains("quick 0 ms (3x)", line, StringComparison.Ordinal);
        Assert.True(line.IndexOf("slow", StringComparison.Ordinal) < line.IndexOf("quick", StringComparison.Ordinal), line);
        using (PartTimes.Time("after")) { } // nobody measures any more: no error
        Assert.DoesNotContain("after", times.Finish(), StringComparison.Ordinal);
    }

    private static readonly DateTime Old = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc), Batch = new(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc),
        Later = new(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_folder_gets_its_old_date_back_only_when_nobody_else_changed_it()
    {
        var folder = new FolderDate(@"C:\T\a", Old, Old, AfterUtc: Batch);
        Assert.Equal(Old, folder.Back(null));    // made again by the restore
        Assert.Equal(Old, folder.Back(Batch));   // as the batch left it
        Assert.Equal(Old, folder.Back(Old));     // an earlier, stopped restore put it back already
        Assert.Equal(Later, folder.Back(Later)); // a program has used it since: it stays "used today"
        Assert.Equal(Later, (folder with { AfterUtc = null }).Back(Later));
    }

    [Fact]
    public void The_folders_of_a_batch_are_those_below_its_place()
    {
        PlannedFile F(string path) => new(path, 1, Old, "t", @"C:\T");
        Assert.Equal([@"C:\T\a", @"C:\T\a\b"], HoldingManifest.FoldersOf([F(@"C:\T\a\b\1.tmp"), F(@"C:\T\a\2.tmp"), F(@"C:\T\3.tmp")]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Folder_dates_are_kept_in_the_list_and_checked_when_it_is_read()
    {
        var list = new HoldingManifest(1, "20261231-080000-abcd", "D:", DateTimeOffset.UnixEpoch, HoldingManifest.Held, [new(@"C:\T\a\1.tmp", @"D:\x", 1)],
            Dates: [new(@"C:\T\a", Old, Old, Batch)]);
        Assert.Equal(list.Dates, HoldingManifest.FromJson(list.ToJson())!.Dates);
        Assert.Null(HoldingManifest.FromJson((list with { Dates = [new(@"C:\T\..\Windows", Old, Old)] }).ToJson()));
        Assert.Null(HoldingManifest.FromJson((list with { Dates = [new(@"C:\T\a", default, Old)] }).ToJson()));
        Assert.Null((list with { Dates = null }).Problem()); // a list of an older Cetox
    }
}

using System.Text;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>A very large cleaning is kept as several ordinary batches (HLD-12).</summary>
public class HoldingPartsTests
{
    private const string Held = @"D:\Cetox Holding\S-1-5-21-1111111111-2222222222-3333333333-1001\20270102-101112-ffff\files";

    private static CleanupPlan Plan(IEnumerable<PlannedFile> files) =>
        new("20270102-101112-ffff", RemoveWay.HoldingArea, "D:", files.ToList(), DateTimeOffset.UnixEpoch, Confirmed: true);

    private static PlannedFile File(string path, string root, string? copy = null) => new(path, 10, DateTime.UnixEpoch, "test", root) { CopyFolder = copy };

    /// <summary>The largest list a part can have: every folder's dates and every fingerprint in it.</summary>
    private static long ListSize(CleanupPlan part) => Encoding.UTF8.GetByteCount(new HoldingManifest(1, part.Id, "D:", part.Made, HoldingManifest.Held,
        part.Files.Select(f => new HeldEntry(f.Path, Held + @"\C" + f.Path[2..], f.Size, new string('A', 64))).ToList(), 30, HoldingManifest.CopiedFolders(part.Files).ToList(),
        HoldingManifest.FoldersOf(part.Files).Select(d => new FolderDate(d, DateTime.MaxValue, DateTime.MaxValue, DateTime.MaxValue)).ToList(), part.Group).ToJson());

    // Requirement: HLD-12
    [Theory]
    [InlineData("plain")]
    [InlineData("مشروع 😀 &+'")] // every letter takes six bytes in a list
    public void Every_part_has_a_list_that_can_be_read_back_and_together_they_are_the_plan(string name)
    {
        const int limit = 200_000;
        var root = @"C:\Users\someone\" + name;
        var plan = Plan(Enumerable.Range(0, 3_000).Select(i => File($@"{root}\{name} {i % 300}\src\{name}{i}.c", root)));
        var parts = HoldingParts.Split(plan, Held, partBytes: limit);
        Assert.True(parts.Count > 3);
        Assert.All(parts, p => Assert.InRange(ListSize(p), 1, limit + 2_000));
        Assert.Equal(plan.Files.Select(f => f.Path).Order(StringComparer.Ordinal), parts.SelectMany(p => p.Files).Select(f => f.Path).Order(StringComparer.Ordinal));
        Assert.Equal(parts.Count, parts.Select(p => p.Id).Distinct().Count());
        Assert.Equal(plan.Id, parts[0].Id);
        Assert.All(parts, p => Assert.Equal(plan.Id, p.Group));
        Assert.All(parts, p => Assert.Matches("^[0-9]{8}-[0-9]{6}-[0-9a-f]{4}$", p.Id));
        // The files of one folder stay in one part.
        Assert.All(parts.SelectMany((p, i) => p.Files.Select(f => (Folder: f.Path[..f.Path.LastIndexOf('\\')], i))).GroupBy(x => x.Folder), g => Assert.Single(g.Select(x => x.i).Distinct()));
    }

    // Requirement: HLD-12
    [Fact]
    public void A_copied_folder_is_divided_only_when_it_alone_is_too_large()
    {
        const string root = @"C:\Users\someone\Documents";
        PlannedFile[] Copy(string name, int n) => Enumerable.Range(0, n).Select(i => File($@"{root}\{name}\{i % 20}\f{i}.txt", root, $@"{root}\{name}")).ToArray();
        var parts = HoldingParts.Split(Plan([.. Copy("one", 100), .. Copy("two", 100), .. Copy("three", 1_000)]), Held, partBytes: 120_000);
        Assert.All(new[] { "one", "two" }, n => Assert.Single(parts, p => p.Files.Any(f => f.CopyFolder!.EndsWith(n, StringComparison.Ordinal))));
        Assert.All(parts, p => Assert.InRange(ListSize(p), 1, 122_000));
    }

    // Requirement: HLD-12
    [Fact]
    public void An_ordinary_cleaning_stays_one_batch_and_taken_ids_are_passed_over()
    {
        const string root = @"C:\Cache";
        var plan = Plan(Enumerable.Range(0, 400).Select(i => File($@"{root}\{i}", root)));
        Assert.Same(plan, Assert.Single(HoldingParts.Split(plan, Held)));
        var parts = HoldingParts.Split(plan, Held, id => id.EndsWith("0000", StringComparison.Ordinal), partBytes: 100_000);
        Assert.Equal("20270102-101112-0001", parts[1].Id); // after ffff comes 0000, which is taken
    }

    // Requirement: WAY-09
    [Fact]
    public void Without_room_for_the_list_on_the_Windows_drive_the_holding_area_is_off_and_says_why()
    {
        var many = Enumerable.Range(0, 300_000).Select(i => File($@"C:\Cache\{i:x8}", @"C:\Cache")).ToList();
        var bins = new Dictionary<string, BinRoom?> { ["C:"] = new(1L << 40, 0) };
        WayJudgement Judge(long free, List<PlannedFile> files) =>
            WayChooser.Judge([new("C:", true, true, free, true), new("D:", true, true, 1L << 40, true)], "C:", files, bins);
        var full = Judge(1 << 20, many);
        Assert.Empty(full.HoldDrives);
        Assert.Equal(new Preselection(RemoveWay.RecycleBin, null, PreselectWhy.ListNoRoom), full.Preselect);
        Assert.Equal(new Preselection(null, null, PreselectWhy.ListNoRoom), WayChooser.Judge([new("C:", true, true, 1 << 20, true), new("D:", true, true, 1L << 40, true)], "C:", many,
            new Dictionary<string, BinRoom?>()).Preselect); // the reason is said also when the bin does not fit
        // Letters beyond plain English take six bytes each in Cetox's lists and log.
        var cyrillic = Enumerable.Range(0, 100_000).Select(i => File($@"C:\Cache\{new string('ж', 100)}{i:x8}", @"C:\Cache")).ToList();
        Assert.Empty(Judge(200L << 20, cyrillic).HoldDrives);
        Assert.Equal(RemoveWay.HoldingArea, Judge(1L << 40, many).Preselect.Way);
        Assert.Equal(RemoveWay.HoldingArea, Judge(0, many.Take(1_000).ToList()).Preselect.Way); // Cetox's own reserve is enough
    }

    // Requirement: HLD-12
    [Fact]
    public void The_log_shows_the_parts_of_one_restore_as_one_line()
    {
        var now = DateTimeOffset.Now;
        string Line(string id, int n, DateTimeOffset begun) => ActionLogFormat.Reconciled(id, Enumerable.Range(0, n).Select(i => new FileResult(@"C:\" + i, 1, Outcome.Done)).ToList(), now,
            Reasons.NoteRestored, "20270102-101112-ffff", begun);
        var text = ActionLogFormat.Summary(Texts.English, [Line("20270102-101112-ffff", 3, now), Line("20270102-101112-0001", 4, now), Line("20270102-101112-0001", 2, now.AddHours(1))], _ => false);
        var lines = text.Split(Environment.NewLine);
        Assert.Equal(2, lines.Length);
        Assert.Contains("7", lines[1], StringComparison.Ordinal);
        Assert.Contains("2 ✓", lines[0], StringComparison.Ordinal);
    }
}

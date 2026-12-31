using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>
/// Copied folders (owner's 0.10.0 test, step 4, inbox 49): a folder copied from Downloads into Videos, with many small
/// files and sub-folders. Before 0.11 only files of 10 MB and more were compared, so only 3 of its files were found.
/// Over every pair of the user's folders, both directions: the whole copy is found as one folder (not its sub-folders,
/// not its big files one by one); a copy that differs in one file is not a copy (its identical sub-folders are); three
/// copies are one set; the folders themselves are never offered.
/// </summary>
public sealed class CopiedFolderTests : IDisposable
{
    private const long MinFile = 200_000, MinFolder = 100_000;
    private static readonly string[] Places = ["Downloads", "Desktop", "Documents", "Pictures", "Music", "Videos"];
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-copies-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Root(string place) => Path.Join(_root, place);

    private IEnumerable<string> Roots() => Places.Select(Root).Select(r => { Directory.CreateDirectory(r); return r; });

    /// <summary>"Trip": 20 photos in "Day 1", 3 big clips in "Day 2\Clips", a note at the top: 24 files.</summary>
    private static readonly (string Rel, int Size, byte Fill)[] Trip =
        Enumerable.Range(1, 20).Select(i => (Path.Join("Day 1", $"IMG_{i:0000}.jpg"), 30_000 + i, (byte)i))
            .Concat(Enumerable.Range(1, 3).Select(i => (Path.Join("Day 2", "Clips", $"clip{i}.mp4"), 300_000 + i, (byte)(100 + i))))
            .Append(("notes.txt", 500, (byte)200)).ToArray();

    private string MakeTrip(string place, string name = "Trip")
    {
        var folder = Path.Join(_root, place, name);
        foreach (var (rel, size, fill) in Trip) Write(Path.Join(folder, rel), size, fill);
        return folder;
    }

    private static void Write(string path, int size, byte fill)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var bytes = new byte[size];
        Array.Fill(bytes, fill);
        File.WriteAllBytes(path, bytes);
    }

    public static IEnumerable<object[]> Pairs() =>
        from a in Places from b in Places where a != b select new object[] { a, b };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void A_copied_folder_is_found_whole_with_all_its_files(string from, string to)
    {
        var original = MakeTrip(from);
        var copy = MakeTrip(to);
        var found = CleanupMeasurer.FindDuplicates(Roots(), MinFile, MinFolder);
        var set = Assert.Single(found.Folders);
        Assert.Equal(new[] { original, copy }.Order(StringComparer.OrdinalIgnoreCase), set.Folders);
        Assert.Equal(Trip.Length, set.Files.Count);
        Assert.Equal(Trip.Sum(f => (long)f.Size), set.Size);
        Assert.Empty(found.Files); // the 3 big clips are part of the folder, not offered again one by one
        Assert.Equal(set.Size, found.Extra);
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void A_copy_that_differs_in_one_file_is_not_a_copy_but_its_identical_sub_folder_is(string from, string to)
    {
        MakeTrip(from);
        var copy = MakeTrip(to);
        Write(Path.Join(copy, "Day 1", "IMG_0007.jpg"), 30_007, 99); // same size, other content
        var found = CleanupMeasurer.FindDuplicates(Roots(), MinFile, MinFolder);
        var set = Assert.Single(found.Folders);
        Assert.All(set.Folders, f => Assert.Equal("Day 2", Path.GetFileName(f)));
        Assert.Equal(3, set.Files.Count);
        Assert.Empty(found.Files);
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void A_copy_with_one_extra_file_offers_its_identical_sub_folders(string from, string to)
    {
        MakeTrip(from);
        var copy = MakeTrip(to);
        Write(Path.Join(copy, "added later.txt"), 10, 1);
        var found = CleanupMeasurer.FindDuplicates(Roots(), MinFile, MinFolder);
        Assert.Equal(new[] { "Day 1", "Day 2" }, found.Folders.Select(f => Path.GetFileName(f.Folders[0])).Order());
        Assert.Empty(found.Files);
    }

    [Fact]
    public void Three_copies_are_one_set_and_a_renamed_copy_counts_too()
    {
        MakeTrip("Downloads");
        MakeTrip("Videos");
        MakeTrip("Pictures", "Trip (2)");
        var set = Assert.Single(CleanupMeasurer.FindDuplicates(Roots(), MinFile, MinFolder).Folders);
        Assert.Equal(3, set.Folders.Count);
        Assert.Equal(2 * set.Size, set.Extra);
    }

    /// <summary>Review 0.11, 1: "Trip" in Pictures and twice inside archive folders that hold only it. Whichever level
    /// is found, no file may be in two sets (the space would be counted twice, the ticks would clash).</summary>
    [Fact]
    public void A_copy_inside_folders_that_hold_only_it_is_counted_once()
    {
        MakeTrip("Pictures");
        MakeTrip(Path.Join("Documents", "Old", "Archive"));
        MakeTrip(Path.Join("Documents", "Old", "Archive2"));
        var found = CleanupMeasurer.FindDuplicates(Roots(), MinFile, MinFolder);
        var all = found.Folders.SelectMany(s => s.Folders).ToList();
        foreach (var a in all)
            Assert.DoesNotContain(all, b => b != a && b.StartsWith(a + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(Trip.Sum(f => (long)f.Size) * 2, found.Extra);
    }

    [Fact]
    public void The_user_folders_themselves_are_never_offered()
    {
        // Downloads and Videos hold exactly the same files at their top: the folders inside are offered, never the
        // user folders themselves (Cetox would otherwise offer to empty Videos).
        foreach (var place in new[] { "Downloads", "Videos" })
        {
            Write(Path.Join(Root(place), "a.bin"), 60_000, 1);
            Write(Path.Join(Root(place), "b.bin"), 60_000, 2);
            MakeTrip(place);
        }
        var found = CleanupMeasurer.FindDuplicates(Roots(), MinFile, MinFolder);
        var set = Assert.Single(found.Folders);
        Assert.All(set.Folders, f => Assert.Equal("Trip", Path.GetFileName(f)));
    }

    [Fact]
    public void Without_the_folder_limit_only_big_files_are_compared_as_before()
    {
        MakeTrip("Downloads");
        MakeTrip("Videos");
        var found = CleanupMeasurer.FindDuplicates(Roots(), MinFile, long.MaxValue);
        Assert.Empty(found.Folders);
        Assert.Equal(3, found.Files.Count); // what 0.10.0 found on the owner's PC: 3 files
    }
}

/// <summary>The choice for a copied folder and the batch that removes it (inbox 49), as text paths with a fake disk.</summary>
public sealed class FolderChoiceTests
{
    private const string User = @"C:\Users\Alex";
    private static readonly string Downloads = User + @"\Downloads", Videos = User + @"\Videos", OneDrive = User + @"\OneDrive";
    private static readonly string[] Rel = [@"Day 1\IMG_0001.jpg", @"Day 1\IMG_0002.jpg", @"Day 2\Clips\clip1.mp4", "notes.txt"];
    private static readonly SafetyGuard Guard = new([OneDrive], [User, @"C:\Users"], personal: [Downloads, Videos, User + @"\Documents"]);

    private static CopiedFolderGroup Group(params string[] folders)
    {
        var filesOf = folders.ToDictionary(f => f, f => (IReadOnlyList<PlannedFile>)Rel.Select((r, i) =>
            new PlannedFile(f + @"\" + r, 1000 + i, DateTime.UtcNow, "duplicates", Root(f), UserChose: true)).ToList(), StringComparer.OrdinalIgnoreCase);
        return new CopiedFolderGroup(1001, Rel.Length * 1000 + 6, folders, Rel, filesOf, folders[0]);
    }

    private static string Root(string folder) => folder[..folder.LastIndexOf('\\')];

    [Fact]
    public void One_tick_offers_every_file_of_the_copy_each_naming_its_twin()
    {
        var choice = new FolderChoice(Group(Videos + @"\Trip", Downloads + @"\Trip"), Guard.Refuse, Guard.RefuseFolder);
        Assert.False(choice.CanTick(Videos + @"\Trip"));
        var offer = choice.Offer(Downloads + @"\Trip");
        Assert.Equal(Rel.Length, offer.Count);
        Assert.All(offer, f =>
        {
            Assert.Equal(Downloads + @"\Trip", f.CopyFolder);
            Assert.Equal(Videos + @"\Trip" + f.Path[(Downloads + @"\Trip").Length..], f.KeepCopy);
            Assert.Null(Guard.Refuse(f));
        });
        Assert.False(DuplicateRules.RemovesAKeptCopy(offer));
    }

    // Requirement: DUP-04
    [Fact]
    public void Keep_this_one_works_on_every_copy_and_one_copy_always_stays()
    {
        string[] folders = [Videos + @"\Trip", Downloads + @"\Trip", Downloads + @"\Trip (2)"];
        var choice = new FolderChoice(Group(folders), Guard.Refuse, Guard.RefuseFolder);
        foreach (var keep in folders)
        {
            Assert.True(choice.Keep(keep));
            Assert.Empty(choice.Offer(keep));
            var all = folders.Where(f => f != keep).SelectMany(choice.Offer).ToList();
            Assert.Equal(Rel.Length * 2, all.Count);
            Assert.False(DuplicateRules.RemovesAKeptCopy(all));
            Assert.All(all, f => Assert.StartsWith(keep + @"\", f.KeepCopy));
        }
    }

    /// <summary>DUP-06, NEV-01 (inbox 111): one file the guard refuses, wherever it lies in the copy, keeps the whole copy.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Every_file_of_a_copy_is_asked_about_not_only_the_first(int refused)
    {
        var copy = Downloads + @"\Trip";
        var choice = new FolderChoice(Group(Videos + @"\Trip", copy), f => f.Path == copy + @"\" + Rel[refused] ? "refused here" : null, _ => null);
        Assert.Equal("refused here", choice.WhyNot(copy));
        Assert.Empty(choice.Offer(copy));
    }

    [Fact]
    public void A_copy_in_OneDrive_says_why_and_can_only_stay()
    {
        var choice = new FolderChoice(Group(Downloads + @"\Trip", OneDrive + @"\Documents\Trip"), Guard.Refuse, Guard.RefuseFolder);
        Assert.Equal("file is in a protected folder", Texts.English.ReasonWords(choice.WhyNot(OneDrive + @"\Documents\Trip")!));
        Assert.Empty(choice.Offer(OneDrive + @"\Documents\Trip"));
        Assert.True(choice.Keep(OneDrive + @"\Documents\Trip"));
        Assert.Equal(Rel.Length, choice.Offer(Downloads + @"\Trip").Count);
    }

    [Fact]
    public void A_main_folder_itself_is_never_removed_even_when_it_looks_like_a_copy()
    {
        // Documents moved into a data folder that is itself under Downloads: removing "Documents" would remove a main folder.
        var docs = Downloads + @"\Data\Documents";
        var guard = new SafetyGuard([OneDrive], [User], personal: [Downloads, docs]);
        Assert.Equal("folder is or holds one of your main folders", Texts.English.ReasonWords(guard.RefuseFolder(new PlannedFile(docs, 0, DateTime.UtcNow, "duplicates", Downloads, UserChose: true))!));
        Assert.Equal("folder is or holds one of your main folders", Texts.English.ReasonWords(guard.RefuseFolder(new PlannedFile(Downloads + @"\Data", 0, DateTime.UtcNow, "duplicates", Downloads, UserChose: true))!));
        Assert.Null(guard.RefuseFolder(new PlannedFile(Downloads + @"\Trip", 0, DateTime.UtcNow, "duplicates", Downloads, UserChose: true)));
    }

    [Fact]
    public void After_the_files_the_empty_folders_go_and_are_logged_and_a_folder_with_a_file_left_stays()
    {
        var choice = new FolderChoice(Group(Videos + @"\Trip", Downloads + @"\Trip"), Guard.Refuse, Guard.RefuseFolder);
        var files = new Disk();
        files.InUse.Add(Downloads + @"\Trip\notes.txt");
        var log = new Lines();
        var plan = new CleanupPlan("20261221-090000-abcd", RemoveWay.RecycleBin, null, choice.Offer(Downloads + @"\Trip"), DateTimeOffset.Now, Confirmed: true);
        var result = new ActionRunner(files, log, Guard, sleep: _ => { }).Run(plan);
        Assert.Equal(3, result.Count(Outcome.Done));
        Assert.Equal(1, result.Count(Outcome.SkippedInUse));
        Assert.Equal([Downloads + @"\Trip"], files.FolderCalls); // once per copied folder, after the files
        var folder = Assert.Single(result.Folders!);
        Assert.Equal(Outcome.Done, folder.Outcome);
        Assert.Contains("CopiedFolders", log.All[0]);
        Assert.Contains(@"Day 2\\Clips", log.All[1]); // the removed folder is in the closing log line
    }

    [Fact]
    public void Nothing_removed_means_no_folder_is_touched_and_a_refused_folder_is_reported()
    {
        var choice = new FolderChoice(Group(Videos + @"\Trip", Downloads + @"\Trip"), Guard.Refuse, Guard.RefuseFolder);
        var files = new Disk();
        files.InUse.UnionWith(Rel.Select(r => Downloads + @"\Trip\" + r));
        var plan = new CleanupPlan("20261221-090000-abcd", RemoveWay.Permanent, null, choice.Offer(Downloads + @"\Trip"), DateTimeOffset.Now, Confirmed: true);
        var result = new ActionRunner(files, new Lines(), Guard, sleep: _ => { }).Run(plan);
        Assert.Empty(files.FolderCalls);
        Assert.Empty(result.Folders!);

        // A plan whose copied folder is a main folder (built by hand: the review never offers it) is refused there.
        var bad = plan.Files.Select(f => f with { CopyFolder = Downloads }).ToList();
        var r2 = new ActionRunner(new Disk(), new Lines(), Guard, sleep: _ => { }).Run(plan with { Files = bad });
        Assert.Equal(Outcome.SkippedGuard, Assert.Single(r2.Folders!).Outcome);
    }

    private sealed class Lines : IActionLog
    {
        public readonly List<string> All = [];
        public bool Append(string line) { All.Add(line); return true; }
        public IReadOnlyList<string> ReadAll() => All;
    }

    /// <summary>Every file is there; files in <see cref="InUse"/> stay open in another program.</summary>
    private sealed class Disk : IFileActions
    {
        public readonly HashSet<string> InUse = new(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> FolderCalls = [];
        public bool Unchanged(PlannedFile file) => true;
        public bool? SameContent(string kept, string other, CancellationToken stop) => true; // the copies are identical here
        public ActResult Delete(PlannedFile file) => Act(file);
        public ActResult Recycle(PlannedFile file) => Act(file);
        public ActResult Hold(PlannedFile file, string batchId, string drive) => Act(file);
        private ActResult Act(PlannedFile f) => InUse.Contains(f.Path) ? new ActResult(ActKind.InUse) : new ActResult(ActKind.Done);

        public IReadOnlyList<FileResult> RemoveEmptyFolders(string folder, string keptFolder, IReadOnlySet<string> planned)
        {
            FolderCalls.Add(folder);
            Assert.Equal(Videos + @"\Trip", keptFolder);
            Assert.Equal(Rel.Length, planned.Count);
            // notes.txt (at the top) stayed: the top folder is not empty; "Day 1", "Day 2\Clips" and "Day 2" are.
            FileResult[] all = [new(folder + @"\Day 2\Clips", 0, Outcome.Done), new(folder + @"\Day 2", 0, Outcome.Done)];
            return all[..(InUse.Count == 0 ? 2 : 1)];
        }
    }
}

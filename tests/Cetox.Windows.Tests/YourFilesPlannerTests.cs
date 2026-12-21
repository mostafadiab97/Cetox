using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>The user's own files (FR-15) offered for review: every file chosen one by one, the copy of a duplicate in a
/// main folder stays (Q45 A), protected places never offered. Only folders this test makes are read.</summary>
public sealed class YourFilesPlannerTests : IDisposable
{
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-yours-" + Guid.NewGuid().ToString("N")[..8]);
    private static readonly DateTimeOffset Now = DateTimeOffset.Now;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Make(string relative, long size, int daysOld = 0)
    {
        var path = Path.Join(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var f = File.Create(path)) f.SetLength(size);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
        File.SetCreationTimeUtc(path, DateTime.UtcNow.AddDays(-daysOld));
        return path;
    }

    private static CleanupLocation Place(string id) => CleanupCatalog.All.Single(l => l.Id == id);

    private Dictionary<string, string> Tokens => new()
    {
        ["AppData"] = Path.Join(_root, "Roaming"), ["LocalAppData"] = Path.Join(_root, "Local"),
    };

    [Fact]
    public void A_duplicate_keeps_the_copy_in_Documents_and_offers_the_other_unticked()
    {
        var docs = Path.Join(_root, "Documents");
        var kept = Make(@"Documents\film.mp4", CleanupProbe.DuplicateMin + 1, daysOld: 1);
        var other = Make(@"Downloads\film.mp4", CleanupProbe.DuplicateMin + 1, daysOld: 9); // older, but not in a main folder
        File.SetCreationTimeUtc(other, DateTime.UtcNow.AddDays(-2)); // a copy: created after it was last written (review 0.9, 1)
        Directory.CreateDirectory(Tokens["AppData"]);
        Directory.CreateDirectory(Tokens["LocalAppData"]);
        var guard = new SafetyGuard([], [], personal: [docs]);
        var r = YourFilesPlanner.Plan([Place("duplicates")], Tokens, Now, guard, userFolders: [_root], installed: [], mainFolders: [docs]);
        var f = Assert.Single(r.Files);
        Assert.Equal(other, f.Path);
        Assert.Equal(kept, f.KeepCopy);
        Assert.True(f.UserChose);
        Assert.True(new FileActions(new ShellRecycleBin()).Unchanged(f), "the planned time matches what the removal checks");
        var group = Assert.Single(r.Groups);
        Assert.Equal(kept, group.Keeper);
        Assert.Equal(FileActions.Changed(File.GetLastWriteTimeUtc(kept), File.GetCreationTimeUtc(kept)), group.KeeperFile.ChangedUtc); // its own time, not the other copy's
    }

    [Fact]
    public void Files_in_a_protected_place_are_never_offered()
    {
        Make(@"OneDrive\a.bin", CleanupProbe.DuplicateMin + 1);
        Make(@"OneDrive\copy\a.bin", CleanupProbe.DuplicateMin + 1);
        var guard = new SafetyGuard([Path.Join(_root, "OneDrive")], []);
        var r = YourFilesPlanner.Plan([Place("duplicates")], Tokens, Now, guard, userFolders: [_root], installed: [], mainFolders: []);
        Assert.Empty(r.Files);
        Assert.Empty(r.Groups);
    }

    [Fact]
    public void A_leftover_folder_offers_each_of_its_files_with_the_folder_as_root()
    {
        var a = Make(@"Roaming\GoneTool\data.bin", CleanupProbe.LeftoverMin + 1, daysOld: 400);
        var b = Make(@"Roaming\GoneTool\sub\more.bin", 10, daysOld: 400);
        Make(@"Roaming\KeptTool\data.bin", CleanupProbe.LeftoverMin + 1, daysOld: 400);
        Directory.CreateDirectory(Tokens["LocalAppData"]);
        foreach (var d in Directory.GetDirectories(Tokens["AppData"], "*", SearchOption.AllDirectories))
            Directory.SetCreationTimeUtc(d, DateTime.UtcNow.AddDays(-400));
        var r = YourFilesPlanner.Plan([Place("leftovers")], Tokens, Now, new SafetyGuard([], []), userFolders: [], installed: ["KeptTool"], mainFolders: []);
        Assert.Equal(new[] { a, b }.Order(), r.Files.Select(f => f.Path).Order());
        Assert.All(r.Files, f => Assert.Equal(Path.Join(Tokens["AppData"], "GoneTool"), f.Root));
        Assert.All(r.Files, f => Assert.True(f.UserChose));
    }

    /// <summary>The owner's 0.10.0 step 4 (inbox 49): a folder of many small files and sub-folders copied from Downloads
    /// into Videos. 0.10.0 found and removed only its 3 big files. Now the copy is one group, one tick takes all its files,
    /// its empty folders go after them, and the kept copy is untouched.</summary>
    [Theory]
    [InlineData(RemoveWay.Permanent)]
    [InlineData(RemoveWay.HoldingArea)]
    public void A_folder_copied_into_Videos_is_removed_whole_and_the_kept_copy_stays(RemoveWay way)
    {
        string downloads = Path.Join(_root, "Downloads"), videos = Path.Join(_root, "Videos");
        var rel = Enumerable.Range(1, 40).Select(i => Path.Join(i % 2 == 0 ? "Day 1" : Path.Join("Day 2", "Clips"), $"IMG_{i:0000}.jpg"))
            .Concat([Path.Join("Big", "a.mp4"), Path.Join("Big", "b.mp4"), Path.Join("Big", "c.mp4"), "notes.txt"]).ToList();
        foreach (var r in rel)
            foreach (var place in new[] { downloads, videos })
            {
                var path = Path.Join(place, "Trip", r);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var bytes = new byte[r.EndsWith(".mp4", StringComparison.Ordinal) ? CleanupProbe.DuplicateMin + 1 : 40_000 + r.Length];
                Array.Fill(bytes, (byte)(rel.IndexOf(r) + 1)); // each file its own content, the same in both copies
                File.WriteAllBytes(path, bytes);
            }
        Directory.CreateDirectory(Tokens["AppData"]);
        Directory.CreateDirectory(Tokens["LocalAppData"]);
        var guard = new SafetyGuard([], [], personal: [downloads, videos]);
        var found = YourFilesPlanner.Plan([Place("duplicates")], Tokens, Now, guard, userFolders: [downloads, videos], installed: [], mainFolders: [videos]);
        Assert.Empty(found.Groups); // the 3 big files are part of the folder
        var group = Assert.Single(found.CopiedFolders);
        Assert.Equal(Path.Join(videos, "Trip"), group.Keeper); // the copy in a main folder stays by default (Q45 A)
        var choice = new FolderChoice(group, guard.Refuse, guard.RefuseFolder);
        Assert.True(choice.Keep(Path.Join(downloads, "Trip"))); // the owner keeps the one in Downloads
        var plan = choice.Offer(Path.Join(videos, "Trip"));
        Assert.Equal(rel.Count, plan.Count);

        // The holding area lies on another fixed drive (the runner has D:); without one only the permanent way runs.
        var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.DriveType == DriveType.Fixed && d.IsReady
            && !Path.GetTempPath().StartsWith(d.Name, StringComparison.OrdinalIgnoreCase))?.Name.TrimEnd('\\');
        if (way == RemoveWay.HoldingArea && drive is null) return;
        var log = new ActionLogFile(Path.Join(_root, "log", "actions.jsonl"));
        var batch = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, way == RemoveWay.HoldingArea ? drive : null, plan, DateTimeOffset.Now, Confirmed: true);
        var store = new HoldingStore(log, Path.Join(_root, "index"));
        try
        {
            if (way == RemoveWay.HoldingArea) Assert.True(store.Begin(batch));
            var result = new ActionRunner(new FileActions(new ShellRecycleBin()), log, guard).Run(batch);
            Assert.Equal(rel.Count, result.Count(Outcome.Done));
            Assert.False(Directory.Exists(Path.Join(videos, "Trip")), "the copied folder is gone, sub-folders too");
            Assert.True(Directory.Exists(videos));
            Assert.Equal(rel.Count, Directory.GetFiles(Path.Join(downloads, "Trip"), "*", SearchOption.AllDirectories).Length);
            Assert.Equal(5, result.Folders!.Count(f => f.Outcome == Outcome.Done)); // Trip, Day 1, Day 2, Day 2\Clips, Big
            Assert.Contains("CopiedFolders", log.ReadAll()[0]);
            if (way != RemoveWay.HoldingArea) return;
            Assert.True(store.Finish(result, drive!, batch.Made));
            var held = Assert.Single(store.Batches(), b => b.BatchId == batch.Id);
            Assert.Equal(5, held.Folders!.Count);
            var back = store.Restore(held, RestoreConflict.Skip);
            Assert.Equal(rel.Count, back.Count(r => r.Outcome == Outcome.Done));
            Assert.Equal(rel.Count, Directory.GetFiles(Path.Join(videos, "Trip"), "*", SearchOption.AllDirectories).Length);
        }
        finally
        {
            if (drive is not null)
                try { Directory.Delete(HoldingStore.BatchFolder(drive, HoldingStore.CurrentSid(), batch.Id), true); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Fact]
    public void A_folder_that_normal_programs_can_change_is_never_a_program_leftover()
    {
        Directory.CreateDirectory(_root); // in the user's temporary folder: the user can change it
        Assert.False(ProgramLeftovers.AdminOnly(_root));
    }
}

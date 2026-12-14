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

    [Fact]
    public void A_folder_that_normal_programs_can_change_is_never_a_program_leftover()
    {
        Directory.CreateDirectory(_root); // in the user's temporary folder: the user can change it
        Assert.False(ProgramLeftovers.AdminOnly(_root));
    }
}

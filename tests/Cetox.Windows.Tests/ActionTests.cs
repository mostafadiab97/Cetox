using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>
/// The 0.5 file operations on the runner's real disks (C: and D:), in folders the tests make and remove. Each test
/// checks one safety rule of the 0.5 plan's table; nothing outside the test folders is touched.
/// </summary>
public sealed class ActionTests : IDisposable
{
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-test-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly string _place;
    private readonly ActionLogFile _log;
    private readonly List<string> _batches = [];
    private static readonly SafetyGuard OpenGuard = new([], []);
    private static readonly string Sid = HoldingStore.CurrentSid();

    /// <summary>A holding store with its own list folder inside this test's folder.</summary>
    private HoldingStore Store(IActionLog? log = null) => new(log ?? _log, Path.Join(_root, "holding"), holdDrives: () => HoldDrive is { } d ? [d] : []);

    public ActionTests()
    {
        _place = Path.Join(_root, "cache");
        Directory.CreateDirectory(_place);
        _log = new ActionLogFile(Path.Join(_root, "actions.log"));
    }

    public void Dispose()
    {
        if (HoldDrive is { } drive)
            foreach (var b in _batches)
                try { if (Directory.Exists(HoldingStore.BatchFolder(drive, Sid, b))) Directory.Delete(HoldingStore.BatchFolder(drive, Sid, b), true); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
        foreach (var f in Directory.Exists(_root) ? Directory.GetFiles(_root, "*", SearchOption.AllDirectories) : [])
            try { File.SetAttributes(f, FileAttributes.Normal); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        try { Directory.Delete(_root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>The runner has a second fixed drive (D:); a PC without one skips the cross-drive tests.</summary>
    private static string? HoldDrive => DriveInfo.GetDrives().FirstOrDefault(d => d.DriveType == DriveType.Fixed && d.IsReady
        && !Path.GetTempPath().StartsWith(d.Name, StringComparison.OrdinalIgnoreCase))?.Name.TrimEnd('\\');

    private string Make(string name, int bytes, int seed = 1)
    {
        var path = Path.Join(_place, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = new byte[bytes];
        new Random(seed).NextBytes(data);
        File.WriteAllBytes(path, data);
        return path;
    }

    private PlannedFile Planned(string path)
    {
        var f = new FileInfo(path);
        return new PlannedFile(f.FullName, f.Length, FileActions.Changed(f.LastWriteTimeUtc, f.CreationTimeUtc), "test", _place);
    }

    private CleanupPlan Plan(RemoveWay way, params string[] paths)
    {
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), way, way == RemoveWay.HoldingArea ? HoldDrive : null,
            paths.Select(Planned).ToList(), DateTimeOffset.Now, Confirmed: true);
        if (way == RemoveWay.HoldingArea) _batches.Add(plan.Id);
        return plan;
    }

    private BatchResult Run(CleanupPlan plan) => new ActionRunner(new FileActions(new ShellRecycleBin()), _log, OpenGuard).Run(plan);

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    [Fact]
    public void Holding_moves_to_another_drive_byte_for_byte_and_restore_brings_it_back()
    {
        if (HoldDrive is null) return;
        var a = Make(@"sub\a.bin", 3 << 20, 1);
        var b = Make("b.bin", 1000, 2);
        var (hashA, hashB) = (Hash(a), Hash(b));
        var written = File.GetLastWriteTimeUtc(a);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a, b);
        Assert.True(store.Begin(plan));
        var result = Run(plan);
        Assert.True(store.Finish(result, HoldDrive, plan.Made));

        Assert.Equal(2, result.Count(Outcome.Done));
        Assert.False(File.Exists(a));
        var heldA = result.Files[0].HeldAt!;
        Assert.StartsWith(HoldingStore.UserRoot(HoldDrive, Sid), heldA, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(hashA, Hash(heldA));
        Assert.Equal(written, File.GetLastWriteTimeUtc(heldA));
        Assert.Empty(Directory.GetFiles(HoldingStore.BatchFolder(HoldDrive, Sid, plan.Id), "*.cetox-partial", SearchOption.AllDirectories));

        var batch = Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
        Assert.Equal(2, batch.Files.Count);
        var back = store.Restore(batch, RestoreConflict.KeepBoth);
        Assert.All(back, r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.Equal(hashA, Hash(a));
        Assert.Equal(hashB, Hash(b));
        Assert.False(Directory.Exists(HoldingStore.BatchFolder(HoldDrive, Sid, plan.Id)));
    }

    /// <summary>Inbox 105: after a restore the next look finds the files again. Taking files out of a sub-folder, or making it
    /// again, gave it today's date, so Cetox took it for a folder in use. A folder a program used meanwhile stays "in use".</summary>
    // Requirement: LOK-08
    [Fact]
    public void After_a_restore_the_next_look_finds_the_files_in_sub_folders_again()
    {
        if (HoldDrive is null) return;
        var old = DateTime.UtcNow.AddDays(-5);
        var files = new[] { @"kept\deep\a.bin", @"gone\b.bin", @"used\c.bin" }.Select((n, i) => Make(n, 500 + i, i)).ToList();
        foreach (var f in files) { File.SetCreationTimeUtc(f, old); File.SetLastWriteTimeUtc(f, old); }
        string In(string name) => Path.Join(_place, name);
        foreach (var d in new[] { In(@"kept\deep"), In("kept"), In("gone"), In("used") }) { Directory.SetCreationTimeUtc(d, old); Directory.SetLastWriteTimeUtc(d, old); }
        bool InUse(string name) => Cetox.Core.Cleanup.TempRules.InUse(In(name), DateTimeOffset.Now, []);
        Assert.False(InUse("kept") || InUse("gone") || InUse("used"));

        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, [.. files]);
        Assert.True(store.Begin(plan));
        Assert.True(store.Finish(Run(plan), HoldDrive, plan.Made));
        Directory.Delete(In("gone"));
        // Windows' file clock ticks up to every 16 ms; the program must come in a later tick than the end of the batch to be
        // told apart. No user is that quick; it showed only once the log no longer took longer than a tick (ACT-10).
        Thread.Sleep(50);
        File.WriteAllText(In(@"used\new.txt"), "a program is here");
        File.Delete(In(@"used\new.txt"));

        Assert.All(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.All(files, f => Assert.True(File.Exists(f)));
        Assert.False(InUse("kept"), "touched by Cetox only");
        Assert.False(InUse("gone"), "made again by the restore");
        Assert.True(InUse("used"), "a program used it after the batch");
        Assert.Equal(old, Directory.GetLastWriteTimeUtc(In(@"kept\deep")), TimeSpan.FromSeconds(2));
    }

    /// <summary>Inbox 154: the same after a hard end in the middle of holding. The folder's date was the moment Cetox took the
    /// last file out, yet it was kept as if a program had changed it.</summary>
    // Requirement: LOK-08
    [Fact]
    public void After_a_hard_end_and_a_restore_the_next_look_finds_the_files_again_too()
    {
        if (HoldDrive is null) return;
        var (files, old) = OldFolders(@"kept\deep\a.bin", @"used\c.bin", @"kept\late.bin");
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, [.. files]);
        Assert.True(store.Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        foreach (var f in plan.Files.Take(2)) Assert.Equal(ActKind.Done, new FileActions(new ShellRecycleBin()).Hold(f, plan.Id, HoldDrive).Kind); // then "power cut"
        Thread.Sleep(4000); // a program comes later than Cetox's last file
        File.WriteAllText(Path.Join(_place, @"used\new.txt"), "a program is here");
        File.Delete(Path.Join(_place, @"used\new.txt"));

        store = Store(); // the next start
        Assert.Contains(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.All(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.All(files, f => Assert.True(File.Exists(f)));
        Assert.False(FolderInUse("kept"), "touched by Cetox only");
        Assert.True(FolderInUse("used"), "a program used it after the hard end");
        Assert.Equal(old, Directory.GetLastWriteTimeUtc(Path.Join(_place, @"kept\deep")), TimeSpan.FromSeconds(2));
    }

    /// <summary>Inbox 154: a hard end in the middle of a restore. The next start puts the dates back of the folders that have
    /// their files again, and the restore of the rest does too.</summary>
    // Requirement: LOK-08
    [Fact]
    public void After_a_hard_end_in_a_restore_the_next_look_finds_the_files_again_too()
    {
        if (HoldDrive is null) return;
        var (files, old) = OldFolders(@"first\a.bin", @"both\b.bin", @"both\c.bin");
        var (plan, result, store) = HoldNow([.. files]);
        _log.Append(ActionLogFormat.Note("restore-started", plan.Id, DateTimeOffset.Now, files));
        foreach (var held in result.Files.Take(2)) // as the restore does it, then "power cut"
        {
            using var source = FileActions.Open(held.HeldAt!, held.Size, null, read: true, out _, out var facts);
            Assert.Equal(ActKind.Done, FileActions.MoveChecked(source!, facts, held.Path, "C:", held.Sha256).Kind);
        }
        Assert.True(FolderInUse("first")); // the moment of the power cut

        store = Store(); // the next start
        store.Reconcile();
        Assert.False(FolderInUse("first"), "its file is back: touched by Cetox only");
        Assert.All(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.All(files, f => Assert.True(File.Exists(f)));
        Assert.False(FolderInUse("both"), "touched by Cetox only");
        Assert.Equal(old, Directory.GetLastWriteTimeUtc(Path.Join(_place, "both")), TimeSpan.FromSeconds(2));
    }

    /// <summary>Review part 2, 5: the power cut comes while the first file of a folder is being copied back: only a partial copy is
    /// there. It goes, and the folder keeps the date that says "touched by Cetox only".</summary>
    // Requirement: LOK-08
    [Fact]
    public void After_a_hard_end_inside_one_file_of_a_restore_the_folder_is_not_taken_for_used()
    {
        if (HoldDrive is null) return;
        var (files, _) = OldFolders(@"cut\a.bin", @"cut\b.bin");
        var (plan, _, store) = HoldNow([.. files]);
        _log.Append(ActionLogFormat.Note("restore-started", plan.Id, DateTimeOffset.Now, files));
        Thread.Sleep(4000); // the restore begins later than the cleaning ended
        File.WriteAllBytes(files[0] + ".cetox-partial", [1, 2, 3]); // then "power cut"

        store = Store(); // the next start
        store.Reconcile();
        Assert.False(File.Exists(files[0] + ".cetox-partial"));
        Assert.All(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.False(FolderInUse("cut"), "touched by Cetox only");
    }

    /// <summary>Review part 2, 8: during a cut-off restore a held file vanished for another reason (an antivirus): it is not back in
    /// its place, so Cetox does not say so.</summary>
    // Requirement: NEV-06, HLD-02
    [Fact]
    public void A_held_file_that_vanished_is_not_called_restored()
    {
        if (HoldDrive is null) return;
        var (files, _) = OldFolders(@"gone\a.bin", @"gone\b.bin");
        var (plan, result, store) = HoldNow([.. files]);
        _log.Append(ActionLogFormat.Note("restore-started", plan.Id, DateTimeOffset.Now, files));
        var held = result.Files.Single(f => f.Path == files[0]).HeldAt!;
        File.SetAttributes(held, FileAttributes.Normal);
        File.Delete(held);

        store = Store();
        var found = Assert.Single(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.Equal((Outcome.Failed, Reasons.HeldMissing), found.Results.Where(r => r.Path == files[0]).Select(r => (r.Outcome, r.Reason!)).Single());
        Assert.Equal(1, found.Held);
    }

    private bool FolderInUse(string name) => Cetox.Core.Cleanup.TempRules.InUse(Path.Join(_place, name), DateTimeOffset.Now, []);

    /// <summary>Files five days old, in folders five days old.</summary>
    private (List<string> Files, DateTime Old) OldFolders(params string[] names)
    {
        var old = DateTime.UtcNow.AddDays(-5);
        var files = names.Select((n, i) => Make(n, 500 + i, i)).ToList();
        foreach (var f in files) { File.SetCreationTimeUtc(f, old); File.SetLastWriteTimeUtc(f, old); }
        foreach (var d in Directory.GetDirectories(_place, "*", SearchOption.AllDirectories)) { Directory.SetCreationTimeUtc(d, old); Directory.SetLastWriteTimeUtc(d, old); }
        return (files, old);
    }

    /// <summary>D-061 (review R-01): uninstalling removes Cetox's own lists; a new installation finds the batch again
    /// from the copy beside the held files, restores it with each file checked, and a copy that was changed is refused.</summary>
    [Fact]
    public void A_reinstalled_Cetox_finds_held_files_again_and_refuses_a_changed_copy()
    {
        if (HoldDrive is null) return;
        var a = Make("a.bin", 700, 11);
        var b = Make(Path.Join("sub", "b.bin"), 900, 12);
        var (hashA, hashB) = (Hash(a), Hash(b));
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a, b);
        Assert.True(store.Begin(plan));
        Assert.True(store.Finish(Run(plan), HoldDrive, plan.Made));
        Directory.Delete(Path.Join(_root, "holding"), recursive: true); // what uninstalling does to Cetox's own lists

        var fresh = Store();
        Assert.DoesNotContain(fresh.Batches(), m => m.BatchId == plan.Id);
        var found = Assert.Single(fresh.FindAgain(), m => m.BatchId == plan.Id);
        Assert.Equal(2, found.Files.Count);
        Assert.Contains(_log.ReadAll(), l => l.Contains("found-again", StringComparison.Ordinal) && l.Contains(plan.Id, StringComparison.Ordinal));
        Assert.DoesNotContain(fresh.FindAgain(), m => m.BatchId == plan.Id); // found once (other tests may hold batches too)
        var back = fresh.Restore(Assert.Single(fresh.Batches(), m => m.BatchId == plan.Id), RestoreConflict.KeepBoth);
        Assert.All(back, r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.Equal(hashA, Hash(a));
        Assert.Equal(hashB, Hash(b));
        Assert.True(fresh.ListSaved);

        // A copy whose held places point elsewhere, or without fingerprints, is never trusted.
        var c = Make("c.bin", 300, 13);
        var plan2 = Plan(RemoveWay.HoldingArea, c);
        var second = Store();
        Assert.True(second.Begin(plan2));
        Assert.True(second.Finish(Run(plan2), HoldDrive, plan2.Made));
        Directory.Delete(Path.Join(_root, "holding"), recursive: true);
        var beside = Path.Join(HoldingStore.BatchFolder(HoldDrive, Sid, plan2.Id), "manifest.json");
        var m2 = HoldingManifest.FromJson(File.ReadAllText(beside))!;
        File.WriteAllText(beside, (m2 with { Files = m2.Files.Select(f => f with { Sha256 = null }).ToList() }).ToJson());
        Assert.DoesNotContain(Store().FindAgain(), m => m.BatchId == plan2.Id);
    }

    /// <summary>Review 0.12, 6: what the found-again checks really do with a copy beside the files. Held places in the
    /// copy are ignored; a copy naming another batch or a batch still being held is refused; a stale copy brings back
    /// only files that are really there; a held file whose content no longer matches its fingerprint is not restored.</summary>
    [Fact]
    public void A_damaged_or_stale_copy_never_brings_back_what_is_not_there()
    {
        if (HoldDrive is null) return;
        var a = Make("a.bin", 800, 31);
        var b = Make("b.bin", 800, 32);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a, b);
        Assert.True(store.Begin(plan));
        Assert.True(store.Finish(Run(plan), HoldDrive, plan.Made));
        var folder = HoldingStore.BatchFolder(HoldDrive, Sid, plan.Id);
        var beside = Path.Join(folder, "manifest.json");
        var good = HoldingManifest.FromJson(File.ReadAllText(beside))!;
        void Copy(HoldingManifest m) => File.WriteAllText(beside, m.ToJson());
        void Forget() => Directory.Delete(Path.Join(_root, "holding"), recursive: true);
        Forget();

        Copy(good with { BatchId = "20201231-235959-abcd" });
        Assert.DoesNotContain(Store().FindAgain(), m => m.BatchId == plan.Id || m.BatchId == "20201231-235959-abcd");
        Copy(good with { State = HoldingManifest.Holding });
        Assert.DoesNotContain(Store().FindAgain(), m => m.BatchId == plan.Id);

        // Held places pointing elsewhere are ignored: worked out again from the folder.
        Copy(good with { Files = good.Files.Select(f => f with { Held = @"C:\Windows\System32\x.dll" }).ToList() });
        var found = Assert.Single(Store().FindAgain(), m => m.BatchId == plan.Id);
        Assert.All(found.Files, f => Assert.StartsWith(folder, f.Held, StringComparison.OrdinalIgnoreCase));
        Forget();

        // Stale: one held file is gone; only the other comes back into the list.
        var heldA = good.Files.Single(f => f.Original == a).Held;
        var heldB = good.Files.Single(f => f.Original == b).Held;
        File.Delete(heldA);
        Copy(good);
        var stale = Assert.Single(Store().FindAgain(), m => m.BatchId == plan.Id);
        Assert.Equal([b], stale.Files.Select(f => f.Original));
        Forget();

        // A held file changed in place (same size): its fingerprint no longer matches, so it is not restored.
        var bytes = File.ReadAllBytes(heldB);
        bytes[0] ^= 0xFF;
        File.WriteAllBytes(heldB, bytes);
        Copy(good);
        var fresh = Store();
        var batch = Assert.Single(fresh.FindAgain(), m => m.BatchId == plan.Id);
        var back = Assert.Single(fresh.Restore(batch, RestoreConflict.KeepBoth));
        Assert.NotEqual(Outcome.Done, back.Outcome);
        Assert.False(File.Exists(b));
    }

    /// <summary>Review D-02: a batch whose drive cannot be reached is reported, not hidden.</summary>
    // Requirement: HLD-08
    [Fact]
    public void A_batch_on_a_drive_that_cannot_be_reached_is_reported()
    {
        if (HoldDrive is null) return;
        var a = Make("a.bin", 400, 21);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a);
        Assert.True(store.Begin(plan));
        Assert.True(store.Finish(Run(plan), HoldDrive, plan.Made));
        // The list now names a drive that does not exist (unplugged, or a letter that went).
        var index = Path.Join(_root, "holding", plan.Id + ".json");
        var m = HoldingManifest.FromJson(File.ReadAllText(index))!;
        File.WriteAllText(index, (m with { Drive = "Q:", Files = m.Files.Select(f => f with { Held = "Q" + f.Held[1..] }).ToList() }).ToJson());
        var cut = new HoldingStore(_log, Path.Join(_root, "holding"), holdDrives: () => []);
        Assert.DoesNotContain(cut.Batches(), b => b.BatchId == plan.Id);
        var away = Assert.Single(cut.Unreachable(), b => b.Batch.BatchId == plan.Id);
        Assert.Equal("Q:", away.Batch.Drive);
        Assert.False(away.DriveThere);
        Assert.False(cut.Forget(away.Batch)); // a missing drive may come back: never forgotten

        // Review 0.12, 3: the drive is there but the batch folder was removed by hand: said so, and it can be forgotten.
        var b2 = Make("b2.bin", 400, 22);
        var plan2 = Plan(RemoveWay.HoldingArea, b2);
        Assert.True(store.Begin(plan2));
        Assert.True(store.Finish(Run(plan2), HoldDrive, plan2.Made));
        Directory.Delete(HoldingStore.BatchFolder(HoldDrive, Sid, plan2.Id), recursive: true);
        var gone = Assert.Single(store.Unreachable(), x => x.Batch.BatchId == plan2.Id);
        Assert.True(gone.DriveThere);
        Assert.True(store.Forget(gone.Batch));
        Assert.DoesNotContain(store.Unreachable(), x => x.Batch.BatchId == plan2.Id);
        Assert.Contains(_log.ReadAll(), l => l.Contains("\"forgotten\"", StringComparison.Ordinal) && l.Contains(plan2.Id, StringComparison.Ordinal));
    }

    // Requirement: HLD-03
    [Fact]
    public void Restoring_over_a_new_file_keeps_both_or_skips()
    {
        if (HoldDrive is null) return;
        var a = Make("a.bin", 500, 3);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a);
        store.Begin(plan);
        store.Finish(Run(plan), HoldDrive, plan.Made);
        File.WriteAllText(a, "a new file with the old name");
        var batch = store.Batches().Single(m => m.BatchId == plan.Id);

        var skipped = Assert.Single(store.Restore(batch, RestoreConflict.Skip));
        Assert.Equal(Outcome.SkippedChanged, skipped.Outcome);
        Assert.Equal("a new file with the old name", File.ReadAllText(a));

        var kept = Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth));
        Assert.Equal(Outcome.Done, kept.Outcome);
        Assert.True(File.Exists(Path.Join(_place, "a (restored).bin")));
        Assert.Equal("a new file with the old name", File.ReadAllText(a));
    }

    [Fact]
    public void Removing_a_held_batch_deletes_only_its_copies()
    {
        if (HoldDrive is null) return;
        var a = Make("a.bin", 500, 4);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a);
        store.Begin(plan);
        store.Finish(Run(plan), HoldDrive, plan.Made);
        var batch = store.Batches().Single(m => m.BatchId == plan.Id);
        Assert.All(store.Remove([batch]), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.False(Directory.Exists(HoldingStore.BatchFolder(HoldDrive, Sid, plan.Id)));
        Assert.DoesNotContain(store.Batches(), m => m.BatchId == plan.Id);
    }

    // Requirement: ACT-02
    [Theory]
    [InlineData(FileShare.None)]                          // locked
    [InlineData(FileShare.ReadWrite | FileShare.Delete)] // open the way browsers keep their cache files open
    public void A_file_open_in_another_program_is_left_alone(FileShare share)
    {
        var a = Make("open.bin", 100);
        var plan = Plan(RemoveWay.Permanent, a);
        using (new FileStream(a, FileMode.Open, FileAccess.ReadWrite, share))
        {
            var r = Assert.Single(Run(plan).Files);
            Assert.Equal(Outcome.SkippedInUse, r.Outcome);
        }
        Assert.True(File.Exists(a));
    }

    [Fact]
    public void A_file_changed_after_the_review_is_left_alone()
    {
        var a = Make("changed.bin", 100);
        var plan = Plan(RemoveWay.Permanent, a);
        File.AppendAllText(a, "more");
        Assert.Equal(Outcome.SkippedChanged, Assert.Single(Run(plan).Files).Outcome);
        Assert.True(File.Exists(a));
    }

    // Requirement: ACT-07
    [Fact]
    public void Links_are_never_followed()
    {
        var documents = Path.Join(_root, "Documents");
        Directory.CreateDirectory(documents);
        var precious = Path.Join(documents, "thesis.docx");
        File.WriteAllText(precious, "precious");
        var link = Path.Join(_place, "link");
        try { Directory.CreateSymbolicLink(link, documents); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; } // no right to make links here

        // The plan never lists files behind a link...
        var listed = new List<string>();
        CleanupMeasurer.Walk(_place, null, null, CancellationToken.None, (p, _, _) => listed.Add(p));
        Assert.DoesNotContain(listed, p => p.Contains("thesis", StringComparison.OrdinalIgnoreCase));
        // ...and a forged entry through the link is refused as "not the same file".
        var forged = new FileInfo(precious);
        var through = new PlannedFile(Path.Join(link, "thesis.docx"), forged.Length, FileActions.Changed(forged.LastWriteTimeUtc, forged.CreationTimeUtc), "test", _place);
        var plan = new CleanupPlan("forged", RemoveWay.Permanent, null, [through], DateTimeOffset.Now, Confirmed: true);
        Assert.Equal(Outcome.SkippedChanged, Assert.Single(Run(plan).Files).Outcome);
        Assert.Equal("precious", File.ReadAllText(precious));
    }

    [Fact]
    public void A_file_with_hard_links_is_left_alone_because_removing_it_frees_nothing()
    {
        var a = Make("linked.bin", 100);
        var other = Path.Join(_root, "other-name.bin");
        Assert.True(CreateHardLinkW(other, a, IntPtr.Zero));
        var r = Assert.Single(Run(Plan(RemoveWay.Permanent, a)).Files);
        Assert.Equal(Outcome.Failed, r.Outcome);
        Assert.Contains("hard link", Cetox.Core.Texts.English.ReasonWords(r.Reason!), StringComparison.Ordinal);
        Assert.True(File.Exists(a) && File.Exists(other));
    }

    // Requirement: REV-02
    [Fact]
    public void Delete_permanently_removes_exactly_the_listed_file()
    {
        var a = Make("gone.bin", 100);
        var neighbour = Make("stays.bin", 100);
        Assert.Equal(Outcome.Done, Assert.Single(Run(Plan(RemoveWay.Permanent, a)).Files).Outcome);
        Assert.False(File.Exists(a));
        Assert.True(File.Exists(neighbour));
    }

    [Fact]
    public void Recycle_Bin_takes_the_file()
    {
        var a = Make("recycled.bin", 100);
        var content = File.ReadAllBytes(a);
        Assert.False(ShellRecycleBin.InBin(a));
        Assert.Equal(Outcome.Done, Assert.Single(Run(Plan(RemoveWay.RecycleBin, a)).Files).Outcome);
        Cetox.Tests.Shared.RealBin.Holds(a, content); // NEV-05: not only gone from its folder
        Assert.True(ShellRecycleBin.InBin(a));
        var b = Make("deleted.bin", 100);
        Assert.Equal(Outcome.Done, Assert.Single(Run(Plan(RemoveWay.Permanent, b)).Files).Outcome);
        Assert.Empty(Cetox.Tests.Shared.RealBin.From(b)); // the proof can tell the two apart
        Assert.False(ShellRecycleBin.InBin(b));
    }

    /// <summary>NEV-05, NEV-06 (inbox 110): a file that is gone although Windows reported an error counts as moved only when it
    /// is found in the bin.</summary>
    [Theory]
    [InlineData(0, false, false, false, ActKind.Done)]
    [InlineData(0x7C, false, false, true, ActKind.Done)]    // an odd answer, but the file is in the bin
    [InlineData(0x7C, false, false, false, ActKind.Failed)] // an odd answer and the file is nowhere
    [InlineData(0, true, false, false, ActKind.Failed)]
    [InlineData(0, true, true, false, ActKind.Failed)]
    [InlineData(0x20, false, true, false, ActKind.InUse)]
    [InlineData(0, false, true, false, ActKind.Failed)]     // "all well", but the file is still there
    public void Windows_answer_is_never_taken_for_more_than_it_says(int code, bool aborted, bool stillThere, bool inBin, ActKind expected)
    {
        var r = ShellRecycleBin.Judge(code, aborted, stillThere, () => inBin);
        Assert.Equal(expected, r.Kind);
        Assert.Equal(!stillThere && expected == ActKind.Failed, r.Reason == ShellRecycleBin.Lost);
    }

    /// <summary>A bin that loses the file: the result says so, not "was already gone".</summary>
    private sealed class LosingBin : IRecycleBin
    {
        public ActResult Recycle(string path)
        {
            File.Delete(path);
            return ShellRecycleBin.Judge(0x7C, aborted: false, stillThere: false, () => false);
        }
    }

    [Fact]
    public void A_file_the_bin_lost_is_said()
    {
        var a = Make("lost.bin", 100);
        var r = Assert.Single(new ActionRunner(new FileActions(new LosingBin()), _log, OpenGuard).Run(Plan(RemoveWay.RecycleBin, a)).Files);
        Assert.Equal((Outcome.Failed, ShellRecycleBin.Lost), (r.Outcome, r.Reason));
    }

    /// <summary>HLD-01, NEV-04 (inbox 112): the copy is damaged after it was written; the original stays, the bad copy goes.</summary>
    [Fact]
    public void A_copy_that_was_damaged_on_the_way_never_replaces_the_original()
    {
        if (HoldDrive is null) return;
        var a = Make("precious.bin", 200_000, 5);
        var hash = Hash(a);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a);
        Assert.True(store.Begin(plan));
        string? copy = null;
        FileActions.CopyWritten = path =>
        {
            copy = path;
            using var f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
            f.Position = 100_000;
            var b = f.ReadByte();
            f.Position = 100_000;
            f.WriteByte((byte)(b ^ 1)); // one bit, the size stays the same
        };
        BatchResult result;
        try { result = Run(plan); }
        finally { FileActions.CopyWritten = null; }
        Assert.NotNull(copy);
        Assert.Equal(Outcome.Failed, Assert.Single(result.Files).Outcome);
        Assert.Equal(hash, Hash(a));
        Assert.False(File.Exists(copy) || File.Exists(FileActions.HeldPath(HoldDrive, Sid, plan.Id, a)));
        Assert.True(store.Finish(result, HoldDrive, plan.Made));
        Assert.DoesNotContain(store.Batches(), m => m.BatchId == plan.Id);
    }

    [Fact]
    public void Recycle_Bin_room_is_checked_cautiously()
    {
        var drive = Path.GetPathRoot(Path.GetTempPath())!.TrimEnd('\\');
        Assert.True(ShellRecycleBin.Fits(drive, 1000, 1000));
        Assert.False(ShellRecycleBin.Fits(drive, 1L << 50, 1000)); // a petabyte never fits
        Assert.False(ShellRecycleBin.Fits("Q:", 1000, 1000));     // a drive that is not there
    }

    [Fact]
    public void The_log_is_written_line_by_line_and_says_when_it_cannot()
    {
        Assert.True(_log.Append("{\"v\":1}"));
        Assert.True(_log.Append("{\"v\":2}"));
        Assert.Equal(2, _log.ReadAll().Count);
        var blocker = Path.Join(_root, "not-a-folder");
        File.WriteAllText(blocker, "");
        Assert.False(new ActionLogFile(Path.Join(blocker, "actions.log")).Append("x")); // its folder cannot exist
    }

    // Requirement: NEV-09
    [Fact]
    public void After_a_stop_in_the_middle_the_batch_is_worked_out_from_the_disk()
    {
        if (HoldDrive is null) return;
        var a = Make("first.bin", 100, 5);
        var b = Make("second.bin", 100, 6);
        var plan = Plan(RemoveWay.HoldingArea, a, b);
        var store = Store();
        store.Begin(plan);
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        Assert.Equal(ActKind.Done, new FileActions(new ShellRecycleBin()).Hold(plan.Files[0], plan.Id, HoldDrive).Kind); // then "power cut"

        var found = Assert.Single(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.Equal([Outcome.Done, Outcome.Stopped], found.Results.Select(r => r.Outcome).ToArray());
        Assert.Single(store.Batches().Single(m => m.BatchId == plan.Id).Files);
        Assert.True(File.Exists(b));
        Assert.Empty(ActionLogFormat.Unfinished(_log.ReadAll()));
    }

    [Fact]
    public void The_guard_of_this_PC_protects_the_users_folders_and_passes_every_safe_place()
    {
        var guard = Protection.Guard();
        Assert.True(guard.ProtectedCount >= 8);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Assert.NotNull(guard.Refuse(new PlannedFile(Path.Join(documents, "x.docx"), 1, DateTime.UnixEpoch, "t", documents)));
        var downloads = Protection.KnownFolder(new Guid("374DE290-123F-4565-9164-39C4925E467B"));
        Assert.NotNull(downloads);
        Assert.NotNull(guard.Refuse(new PlannedFile(Path.Join(downloads!, "setup.exe"), 1, DateTime.UnixEpoch, "t", downloads!)));
        var tokens = CleanupProbe.Tokens();
        foreach (var place in CleanupCatalog.All.Where(PlanBuilder.CanPlan))
            foreach (var pattern in place.Paths)
                foreach (var folder in CleanupCatalog.Expand(pattern, tokens))
                    Assert.Null(guard.Refuse(new PlannedFile(Path.Join(folder, "f_000001"), 1, DateTime.UnixEpoch, place.Id, folder)));
    }

    [Fact]
    public void Drives_are_read_and_the_system_disk_is_not_USB()
    {
        var windows = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))!.TrimEnd('\\');
        var drives = Protection.Drives(windows);
        var system = Assert.Single(drives, d => d.Name.Equals(windows, StringComparison.OrdinalIgnoreCase));
        Assert.True(system.Fixed);
        Assert.False(system.CanHold); // never the Windows drive
        if (HoldDrive is { } d) Assert.True(HoldingStore.CanHold(d));
    }

    // ----- Review 0.5: the holding area is private and only Cetox's own list is trusted (B1, B2) -----

    private (CleanupPlan Plan, BatchResult Result, HoldingStore Store) HoldNow(params string[] paths)
    {
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, paths);
        Assert.True(store.Begin(plan));
        var result = Run(plan);
        Assert.True(store.Finish(result, HoldDrive!, plan.Made));
        return (plan, result, store);
    }

    private string IndexFile(string batchId) => Path.Join(_root, "holding", batchId + ".json");

    [Fact]
    public void Held_files_lie_in_a_folder_only_this_account_the_system_and_administrators_can_open()
    {
        if (HoldDrive is null) return;
        var (plan, _, _) = HoldNow(Make("private.bin", 100));
        var security = new DirectoryInfo(HoldingStore.UserRoot(HoldDrive, Sid)).GetAccessControl();
        Assert.True(security.AreAccessRulesProtected); // nothing inherited from the drive (Authenticated Users, Users)
        var allowed = new[] { Sid, "S-1-5-18", "S-1-5-32-544" };
        foreach (System.Security.AccessControl.FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(System.Security.Principal.SecurityIdentifier)))
            Assert.Contains(rule.IdentityReference.Value, allowed);
        var owner = security.GetOwner(typeof(System.Security.Principal.SecurityIdentifier))!.Value;
        Assert.Contains(owner, allowed);
        Assert.Null(HoldingStore.Check(HoldDrive, Sid, create: false));
        Assert.Single(Store().Batches(), m => m.BatchId == plan.Id);
    }

    [Fact]
    public void A_list_lying_on_the_drive_is_never_read()
    {
        if (HoldDrive is null) return;
        var (plan, _, store) = HoldNow(Make("real.bin", 100));
        var planted = HoldingStore.BatchFolder(HoldDrive, Sid, "20200101-000000-dead");
        Directory.CreateDirectory(planted);
        _batches.Add("20200101-000000-dead");
        var crafted = new HoldingManifest(1, "20200101-000000-dead", HoldDrive, DateTimeOffset.Now.AddYears(-5), HoldingManifest.Held,
            [new(Path.Join(_place, "planted.exe"), Path.Join(_root, "victim.txt"), 6, new string('A', 64))]);
        File.WriteAllText(Path.Join(planted, "manifest.json"), crafted.ToJson());
        var batches = store.Batches();
        Assert.Contains(batches, m => m.BatchId == plan.Id);
        Assert.DoesNotContain(batches, m => m.BatchId == "20200101-000000-dead");
    }

    [Fact]
    public void Restore_works_out_the_held_place_itself_and_ignores_the_one_written_in_the_list()
    {
        if (HoldDrive is null) return;
        var a = Make("a.bin", 64, 21);
        var hash = Hash(a);
        var (plan, result, store) = HoldNow(a);
        var victim = Path.Join(_root, "victim.bin");
        File.WriteAllBytes(victim, new byte[64]); // same size as a
        var json = File.ReadAllText(IndexFile(plan.Id)).Replace(System.Text.Json.JsonEncodedText.Encode(result.Files[0].HeldAt!).ToString(),
            System.Text.Json.JsonEncodedText.Encode(victim).ToString(), StringComparison.Ordinal);
        Assert.Contains(System.Text.Json.JsonEncodedText.Encode(victim).ToString(), json, StringComparison.Ordinal);
        File.WriteAllText(IndexFile(plan.Id), json);
        Assert.All(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.Equal(hash, Hash(a));          // the real held copy came back
        Assert.True(File.Exists(victim));      // the file named in the edited list was not touched
    }

    [Fact]
    public void A_held_copy_with_other_content_is_not_put_back()
    {
        if (HoldDrive is null) return;
        var a = Make("swap.bin", 64, 22);
        var (plan, result, store) = HoldNow(a);
        var held = result.Files[0].HeldAt!;
        File.WriteAllBytes(held, new byte[64]); // same size, other bytes
        var r = Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth));
        Assert.Equal(Outcome.Failed, r.Outcome);
        Assert.Contains("not the file Cetox put there", Cetox.Core.Texts.English.ReasonWords(r.Reason!), StringComparison.Ordinal);
        Assert.False(File.Exists(a));
        Assert.True(File.Exists(held));
        Assert.Empty(Directory.GetFiles(_place, "*.cetox-partial"));
        Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
    }

    [Fact]
    public void A_batch_whose_drive_letter_changed_is_found_on_its_new_drive()
    {
        if (HoldDrive is null) return;
        var a = Make("moved.bin", 100, 23);
        var (plan, _, store) = HoldNow(a);
        var edited = File.ReadAllText(IndexFile(plan.Id)).Replace($"\"Drive\": \"{HoldDrive.ToUpperInvariant()}\"", "\"Drive\": \"Q:\"", StringComparison.Ordinal);
        Assert.Contains("\"Q:\"", edited, StringComparison.Ordinal);
        File.WriteAllText(IndexFile(plan.Id), edited);
        var found = Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
        Assert.Equal(HoldDrive.ToUpperInvariant(), found.Drive);
        Assert.Contains("\"Q:\"", File.ReadAllText(IndexFile(plan.Id)), StringComparison.Ordinal); // listing only reads
        Assert.Equal(Outcome.Done, Assert.Single(store.Restore(found, RestoreConflict.KeepBoth)).Outcome);
        Assert.True(File.Exists(a));
    }

    // ----- Rules no test noticed when they were broken on purpose (inbox 112, tools/break-rules.mjs) -----

    /// <summary>NEV-03: a file that appears under the target's name while the copy is being made is never overwritten.</summary>
    [Fact]
    public void A_move_never_overwrites_a_file_that_appeared_meanwhile()
    {
        var a = Make("mine.bin", 5000, 7);
        var hash = Hash(a);
        var target = Path.Join(_root, "elsewhere", "mine.bin");
        FileActions.CopyWritten = _ => File.WriteAllText(target, "someone else's");
        try
        {
            using var source = FileActions.Open(a, 5000, null, read: true, out _, out var facts);
            Assert.Equal(ActKind.Failed, FileActions.MoveChecked(source!, facts, target, "C:").Kind);
        }
        finally { FileActions.CopyWritten = null; }
        Assert.Equal("someone else's", File.ReadAllText(target));
        Assert.Equal(hash, Hash(a));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(target)!)); // and no half copy is left beside it
    }

    /// <summary>REV-03: the same size but another time is another file, also at the last look through the open handle.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_file_written_again_with_the_same_size_is_left_alone(int hours)
    {
        var a = Make("again.bin", 300, 8);
        var planned = Planned(a);
        File.SetCreationTimeUtc(a, planned.ChangedUtc.AddHours(hours));
        File.SetLastWriteTimeUtc(a, planned.ChangedUtc.AddHours(hours));
        var actions = new FileActions(new ShellRecycleBin());
        foreach (var act in new Func<PlannedFile, ActResult>[] { actions.Delete, actions.Recycle })
            Assert.Equal((ActKind.Gone, "changed since the review"), (act(planned).Kind, Cetox.Core.Texts.English.ReasonWords(act(planned).Reason!)));
        Assert.True(File.Exists(a));
    }

    /// <summary>WAY-04: "Don't move files to the Recycle Bin" in the bin's own settings. The setting of the second drive is used
    /// and put back, so no other test's bin is touched.</summary>
    [Fact]
    public void A_bin_the_user_switched_off_is_never_offered()
    {
        if (HoldDrive is null) return;
        var name = new char[64];
        Assert.True(GetVolumeNameForVolumeMountPointW(HoldDrive + "\\", name, name.Length));
        var volume = new string(name).TrimEnd('\0');
        var path = @"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\" + volume[volume.IndexOf('{')..(volume.IndexOf('}') + 1)];
        using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(path);
        var before = key.GetValue("NukeOnDelete");
        try
        {
            key.SetValue("NukeOnDelete", 0, Microsoft.Win32.RegistryValueKind.DWord);
            Assert.True(ShellRecycleBin.Fits(HoldDrive, 1000, 1000));
            key.SetValue("NukeOnDelete", 1, Microsoft.Win32.RegistryValueKind.DWord);
            Assert.False(ShellRecycleBin.Fits(HoldDrive, 1000, 1000));
        }
        finally
        {
            if (before is null) key.DeleteValue("NukeOnDelete", throwOnMissingValue: false);
            else key.SetValue("NukeOnDelete", before);
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetVolumeNameForVolumeMountPointW(string mountPoint, [System.Runtime.InteropServices.Out] char[] volumeName, int length);

    /// <summary>HLD-02: without a fingerprint Cetox cannot know that it is the file it held, so it says so and leaves it held.</summary>
    [Fact]
    public void A_held_file_without_a_fingerprint_is_not_put_back()
    {
        if (HoldDrive is null) return;
        var a = Make("nameless.bin", 400, 9);
        var (plan, result, _) = HoldNow(a);
        var list = Path.Join(_root, "holding", plan.Id + ".json");
        var m = HoldingManifest.FromJson(File.ReadAllText(list))!;
        File.WriteAllText(list, (m with { Files = m.Files.Select(f => f with { Sha256 = null }).ToList() }).ToJson());
        var store = Store();
        var r = Assert.Single(store.Restore(store.Batches().Single(b => b.BatchId == plan.Id), RestoreConflict.KeepBoth));
        Assert.Equal(Outcome.Failed, r.Outcome);
        Assert.Contains("no fingerprint", Cetox.Core.Texts.English.ReasonWords(r.Reason!), StringComparison.Ordinal);
        Assert.False(File.Exists(a));
        Assert.True(File.Exists(result.Files[0].HeldAt));
    }

    /// <summary>HLD-09: no list, no batch: files Cetox could not find again are never moved.</summary>
    [Fact]
    public void A_holding_batch_does_not_start_when_its_list_cannot_be_written()
    {
        if (HoldDrive is null) return;
        var plan = Plan(RemoveWay.HoldingArea, Make("listless.bin", 100));
        var blocker = Path.Join(_root, "a-file");
        File.WriteAllText(blocker, "");
        var store = new HoldingStore(_log, Path.Join(blocker, "holding"), holdDrives: () => [HoldDrive]);
        Assert.False(store.Begin(plan));
        Assert.True(store.ListNotWritten);
        Assert.Null(store.Start(plan));
    }

    /// <summary>HLD-07: a list too large to be read back is refused before anything moves.</summary>
    [Fact]
    public void A_batch_whose_list_could_not_be_read_back_does_not_start()
    {
        if (HoldDrive is null) return;
        var folder = Path.Join(_place, new string('x', 120));
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.HoldingArea, HoldDrive,
            Enumerable.Range(0, 120_000).Select(i => new PlannedFile(Path.Join(folder, $"{i}.tmp"), 1, DateTime.UnixEpoch, "test", _place)).ToList(), DateTimeOffset.Now, Confirmed: true);
        _batches.Add(plan.Id);
        var store = Store();
        Assert.False(store.Begin(plan));
        Assert.True(store.ListNotWritten); // a cleaning of this size is split into parts by Run (HLD-12); one list never grows so large
        Assert.False(File.Exists(Path.Join(_root, "holding", plan.Id + ".json")));
    }

    /// <summary>One folder with too many files for one list lies in two parts; its date comes back all the same, also when a
    /// part is restored alone first (HLD-12).</summary>
    // Requirement: LOK-08
    [Fact]
    public void A_folder_shared_by_two_parts_of_a_large_cleaning_gets_its_date_back()
    {
        if (HoldDrive is null) return;
        var files = Enumerable.Range(0, 60).Select(i => Make($@"one\f{i:00}.bin", 20, i)).ToArray();
        var folder = Path.GetDirectoryName(files[0])!;
        var old = DateTime.UtcNow.AddDays(-9);
        Directory.SetLastWriteTimeUtc(folder, old);
        var plan = Plan(RemoveWay.HoldingArea, files);
        var store = new HoldingStore(_log, Path.Join(_root, "holding"), holdDrives: () => [HoldDrive]) { PartBytes = 7_000 };
        var result = store.Run(plan, new ActionRunner(new FileActions(new ShellRecycleBin()), _log, OpenGuard));
        Assert.Equal(60, result!.Count(Outcome.Done));
        var batch = Assert.Single(store.Batches());
        _batches.AddRange(batch.Parts.Select(p => p.BatchId));
        Assert.True(batch.Parts.Count > 2, $"{batch.Parts.Count} parts");
        store.Restore(batch, RestoreConflict.KeepBoth, batch.Parts[0].Files.Select(f => f.Original).ToHashSet(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(old, Directory.GetLastWriteTimeUtc(folder), TimeSpan.FromSeconds(1));
        store.Restore(Assert.Single(store.Batches()), RestoreConflict.KeepBoth);
        Assert.All(files, f => Assert.True(File.Exists(f)));
        Assert.Equal(old, Directory.GetLastWriteTimeUtc(folder), TimeSpan.FromSeconds(1));
        Assert.Empty(store.Batches());
    }

    // ----- Hard ends in a large cleaning (helper review of 0.17.1). Small lists make several parts out of 60 files. -----

    /// <summary>The power goes off when this line should be written.</summary>
    private sealed class CutLog(IActionLog log, Func<string, bool> cut) : IActionLog
    {
        public bool Append(string line) => cut(line) ? throw new PowerCutException() : log.Append(line);
        public IReadOnlyList<string> ReadAll() => log.ReadAll();
    }

    private static Func<string, bool> Nth(string type, int n) => line => line.Contains($"\"Type\":\"{type}\"", StringComparison.Ordinal) && --n == 0;

    private HoldingStore Small(IActionLog? log = null) => new(log ?? _log, Path.Join(_root, "holding"), holdDrives: () => [HoldDrive!]) { PartBytes = 7_000 };

    /// <summary>60 files of one old folder, held in several parts.</summary>
    private (HoldingManifest Batch, string[] Files, string Folder, DateTime Old) InParts()
    {
        var files = Enumerable.Range(0, 60).Select(i => Make(Path.Join("one", $"f{i:00}.bin"), 20, i)).ToArray();
        var folder = Path.GetDirectoryName(files[0])!;
        var old = DateTime.UtcNow.AddDays(-9);
        Directory.SetLastWriteTimeUtc(folder, old);
        Assert.Equal(60, Small().Run(Plan(RemoveWay.HoldingArea, files), new ActionRunner(new FileActions(new ShellRecycleBin()), _log, OpenGuard))!.Count(Outcome.Done));
        var batch = Assert.Single(Small().Batches());
        _batches.AddRange(batch.Parts.Select(p => p.BatchId));
        Assert.True(batch.Parts.Count > 3, $"{batch.Parts.Count} parts");
        return (batch, files, folder, old);
    }

    // Requirement: ACT-01
    [Fact]
    public void Every_part_is_in_the_log_before_the_first_file_moves()
    {
        if (HoldDrive is null) return;
        var files = Enumerable.Range(0, 60).Select(i => Make(Path.Join("one", $"f{i:00}.bin"), 20, i)).ToArray();
        var named = -1;
        Small().Run(Plan(RemoveWay.HoldingArea, files), new ActionRunner(new FileActions(new ShellRecycleBin()), _log, OpenGuard),
            progress: new Steps(n => { if (n == 1) named = ActionLogFormat.Parse(_log.ReadAll()).Where(l => l.Type == "started").Sum(l => l.Files!.Count); }));
        _batches.AddRange(Small().Batches().SelectMany(b => b.Parts).Select(p => p.BatchId));
        Assert.Equal(60, named);
    }

    /// <summary>An error nobody expected, at the third file.</summary>
    private sealed class Faulty(IFileActions inner) : IFileActions
    {
        private int _asked;
        public bool Unchanged(PlannedFile file) => inner.Unchanged(file);
        public ActResult Delete(PlannedFile file) => inner.Delete(file);
        public ActResult Recycle(PlannedFile file) => inner.Recycle(file);
        public ActResult Hold(PlannedFile file, string batchId, string drive) =>
            ++_asked == 3 ? throw new InvalidOperationException("nobody expected this") : inner.Hold(file, batchId, drive);
    }

    // Requirement: HLD-12, ACT-03
    [Fact]
    public void After_an_unknown_error_no_other_part_runs()
    {
        if (HoldDrive is null) return;
        var files = Enumerable.Range(0, 60).Select(i => Make(Path.Join("one", $"f{i:00}.bin"), 20, i)).ToArray();
        var result = Small().Run(Plan(RemoveWay.HoldingArea, files), new ActionRunner(new Faulty(new FileActions(new ShellRecycleBin())), _log, OpenGuard))!;
        _batches.AddRange(Small().Batches().SelectMany(b => b.Parts).Select(p => p.BatchId));
        Assert.Equal((2, 1, 57), (result.Count(Outcome.Done), result.Count(Outcome.Failed), result.Count(Outcome.Stopped)));
        Assert.Equal(58, files.Count(File.Exists));
    }

    // Requirement: ACT-06
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_part_whose_closing_line_is_missing_is_counted_after_a_hard_end(bool restore)
    {
        if (HoldDrive is null) return;
        var (batch, _, _, _) = InParts();
        var done = batch.Parts.Take(2).Sum(p => p.Files.Count); // the second part was done, its line was never written
        var store = Small(new CutLog(_log, Nth("reconciled", 2)));
        Assert.Throws<PowerCutException>(() => { if (restore) store.Restore(batch, RestoreConflict.KeepBoth); else store.Remove([batch]); });
        var told = Assert.Single(Small().Reconcile());
        Assert.Equal((batch.BatchId, restore ? BrokenOffKind.Restore : BrokenOffKind.Removal, 60 - done), (told.Batch, told.Kind, told.Held));
        Assert.Equal(done, told.Results.Count(r => r.Outcome == Outcome.Done));
        Assert.Empty(Small().Reconcile());
    }

    /// <summary>0.17.0 does not know that the parts belong together and drops the word when it saves a list.</summary>
    // Requirement: HLD-12, ACT-06
    [Fact]
    public void After_an_older_Cetox_saved_the_first_part_it_is_still_one_cleaning()
    {
        if (HoldDrive is null) return;
        var (batch, files, _, _) = InParts();
        File.WriteAllText(Path.Join(_root, "holding", batch.BatchId + ".json"), (batch.Parts[0] with { Group = null }).ToJson());
        batch = Assert.Single(Small().Batches());
        var stopAt = batch.Parts[0].Files.Count + 3;
        Assert.Throws<PowerCutException>(() => Small().Restore(batch, RestoreConflict.KeepBoth, progress: new Steps(n => { if (n == stopAt) throw new PowerCutException(); })));
        var told = Assert.Single(Small().Reconcile());
        Assert.Equal((batch.BatchId, 60 - stopAt), (told.Batch, told.Held));
        Assert.Equal(stopAt, told.Results.Count(r => r.Outcome == Outcome.Done));
        Small().Restore(Assert.Single(Small().Batches()), RestoreConflict.KeepBoth);
        Assert.All(files, f => Assert.True(File.Exists(f)));
    }

    // Requirement: LOK-08
    [Fact]
    public void A_folder_a_program_used_keeps_its_date_after_a_cut_off_restore_of_a_large_cleaning()
    {
        if (HoldDrive is null) return;
        var (batch, _, folder, _) = InParts();
        var used = DateTime.UtcNow.AddMinutes(5); // surely after the cleaning
        Directory.SetLastWriteTimeUtc(folder, used); // a program worked there after the cleaning
        Assert.Throws<PowerCutException>(() => Small().Restore(batch, RestoreConflict.KeepBoth, progress: new Steps(n => { if (n == 3) throw new PowerCutException(); })));
        Small().Reconcile();
        Small().Restore(Assert.Single(Small().Batches()), RestoreConflict.KeepBoth);
        Assert.Equal(used, Directory.GetLastWriteTimeUtc(folder), TimeSpan.FromSeconds(1)); // never the old date: it would look unused
    }

    // Requirement: HLD-09, ACT-06
    [Fact]
    public void A_second_hard_end_while_Cetox_works_out_the_first_still_counts_every_file()
    {
        if (HoldDrive is null) return;
        var files = Enumerable.Range(0, 60).Select(i => Make(Path.Join("one", $"f{i:00}.bin"), 20, i)).ToArray();
        Assert.Throws<PowerCutException>(() => Small().Run(Plan(RemoveWay.HoldingArea, files), new ActionRunner(new FileActions(new ShellRecycleBin()), _log, OpenGuard),
            progress: new Steps(n => { if (n == 30) throw new PowerCutException(); })));
        _batches.AddRange(Directory.GetFiles(Path.Join(_root, "holding"), "*.json").Select(f => Path.GetFileNameWithoutExtension(f)));
        Assert.Throws<PowerCutException>(() => Small(new CutLog(_log, Nth("reconciled", 2))).Reconcile());
        var told = Assert.Single(Small().Reconcile());
        Assert.Equal((60, 30, 30), (told.Results.Count, told.Results.Count(r => r.Outcome == Outcome.Done), told.Held));
        Small().Restore(Assert.Single(Small().Batches()), RestoreConflict.KeepBoth);
        Assert.All(files, f => Assert.True(File.Exists(f)));
    }

    /// <summary>HLD-10: a holding folder other accounts can read, or that takes its permissions from the drive, is not used. An
    /// invented account's folder, so no real one is touched.</summary>
    [Fact]
    public void A_holding_folder_that_is_not_private_is_not_used()
    {
        if (HoldDrive is null) return;
        const string stranger = "S-1-5-21-1-2-3-4998", everyone = "S-1-1-0", administrators = "S-1-5-32-544";
        var folder = HoldingStore.UserRoot(HoldDrive, stranger);
        Directory.CreateDirectory(folder);
        try
        {
            var dir = new DirectoryInfo(folder);
            void Allow(bool own, params string[] who)
            {
                var acl = new System.Security.AccessControl.DirectorySecurity();
                acl.SetOwner(new System.Security.Principal.SecurityIdentifier(administrators));
                acl.SetAccessRuleProtection(isProtected: own, preserveInheritance: false);
                foreach (var w in who)
                    acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier(w),
                        System.Security.AccessControl.FileSystemRights.FullControl, System.Security.AccessControl.AccessControlType.Allow));
                dir.SetAccessControl(acl);
            }
            Allow(own: true, administrators, stranger);
            Assert.Null(HoldingStore.Check(HoldDrive, stranger, create: false)); // private: fine
            Allow(own: true, administrators, stranger, everyone);
            Assert.Contains("open to other accounts", HoldingStore.Check(HoldDrive, stranger, create: false), StringComparison.Ordinal);
            Allow(own: false, administrators, stranger);
            Assert.Contains("takes its permissions from the drive", HoldingStore.Check(HoldDrive, stranger, create: false), StringComparison.Ordinal);
        }
        finally { Directory.Delete(folder); }
    }

    /// <summary>HLD-09, NEV-04: Cetox was cut off after the copy, and a program wrote a new file of the same name and size. The
    /// held copy is the only one of the old content: both stay.</summary>
    [Fact]
    public void After_a_crash_the_held_copy_stays_when_the_file_in_its_place_is_another_one()
    {
        if (HoldDrive is null) return;
        var a = Make("report.bin", 700, 10);
        var hash = Hash(a);
        var plan = Plan(RemoveWay.HoldingArea, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        Assert.Equal(ActKind.Done, new FileActions(new ShellRecycleBin()).Hold(plan.Files[0], plan.Id, HoldDrive).Kind); // then "power cut"
        Make("report.bin", 700, 11);
        var other = Hash(a);
        Assert.NotEqual(hash, other);
        Store().Reconcile();
        Assert.Equal(other, Hash(a));
        Assert.Equal(hash, Hash(FileActions.HeldPath(HoldDrive, Sid, plan.Id, a)));
        Assert.Contains(Store().Batches(), m => m.BatchId == plan.Id);
    }

    [Fact]
    public void An_account_folder_that_is_a_link_is_refused()
    {
        if (HoldDrive is null) return;
        const string stranger = "S-1-5-21-1-2-3-4999";
        var link = HoldingStore.UserRoot(HoldDrive, stranger);
        Directory.CreateDirectory(HoldingStore.SharedRoot(HoldDrive));
        try { Directory.CreateSymbolicLink(link, _root); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; } // no right to make links here
        try
        {
            Assert.Contains("link", HoldingStore.Check(HoldDrive, stranger, create: true), StringComparison.Ordinal);
            Assert.False(HoldingStore.CanHold(HoldDrive, stranger));
        }
        finally { Directory.Delete(link); }
    }

    // ----- Review 0.5: crash safety and honesty (findings 1, 2, 4, 5, 7) -----

    [Fact]
    public void Restore_and_removal_do_nothing_without_their_log_line()
    {
        if (HoldDrive is null) return;
        var a = Make("logless.bin", 100, 24);
        var (plan, result, _) = HoldNow(a);
        var blocker = Path.Join(_root, "not-a-folder");
        File.WriteAllText(blocker, "");
        var broken = Store(new ActionLogFile(Path.Join(blocker, "actions.log")));
        var batch = broken.Batches().Single(m => m.BatchId == plan.Id);
        Assert.All(broken.Restore(batch, RestoreConflict.KeepBoth), r => Assert.Equal((Outcome.Stopped, "log"), (r.Outcome, r.Reason)));
        Assert.All(broken.Remove([batch]), r => Assert.Equal((Outcome.Stopped, "log"), (r.Outcome, r.Reason)));
        Assert.True(File.Exists(result.Files[0].HeldAt));
        Assert.False(File.Exists(a));
    }

    [Fact]
    public void A_file_that_already_has_the_partial_name_is_never_deleted()
    {
        if (HoldDrive is null) return;
        var a = Make("named.bin", 100, 25);
        var (plan, _, store) = HoldNow(a);
        File.WriteAllText(a + ".cetox-partial", "not Cetox's");
        var r = Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth));
        Assert.Equal(Outcome.Failed, r.Outcome);
        Assert.Equal("not Cetox's", File.ReadAllText(a + ".cetox-partial"));
    }

    [Fact]
    public void After_a_power_cut_between_rename_and_delete_the_complete_copy_is_kept()
    {
        if (HoldDrive is null) return;
        var a = Make("cut.bin", 4096, 26);
        var hash = Hash(a);
        var plan = Plan(RemoveWay.HoldingArea, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        var held = FileActions.HeldPath(HoldDrive, Sid, plan.Id, a);
        Directory.CreateDirectory(Path.GetDirectoryName(held)!);
        File.Copy(a, held + ".cetox-partial"); // the copy was complete, the rename did not reach the disk...
        File.Delete(a);                        // ...but the delete of the original did

        var found = Assert.Single(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.Equal(Outcome.Done, Assert.Single(found.Results).Outcome);
        Assert.Equal(hash, Hash(held));
        Assert.False(File.Exists(held + ".cetox-partial"));
        Assert.Equal(Outcome.Done, Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth)).Outcome);
        Assert.Equal(hash, Hash(a));
    }

    [Fact]
    public void A_list_that_could_not_be_saved_at_the_end_is_set_right_at_start()
    {
        if (HoldDrive is null) return;
        var a = Make("unsaved.bin", 100, 27);
        var plan = Plan(RemoveWay.HoldingArea, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        Run(plan); // the batch ends, but Finish never happens (the list stays "holding")
        Assert.DoesNotContain(store.Batches(), m => m.BatchId == plan.Id);
        Assert.Contains(store.Reconcile(), r => r.Batch == plan.Id);
        var batch = Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
        Assert.NotNull(Assert.Single(batch.Files).Sha256);
    }

    [Fact]
    public void A_cut_off_restore_is_worked_out_at_start_and_leaves_nothing_behind()
    {
        if (HoldDrive is null) return;
        var a = Make("one.bin", 100, 28);
        var b = Make("two.bin", 100, 29);
        var (plan, result, store) = HoldNow(a, b);
        _log.Append(ActionLogFormat.Note("restore-started", plan.Id, DateTimeOffset.Now, [a, b]));
        File.WriteAllText(a + ".cetox-partial", "half"); // a: Cetox stopped while copying it back
        var restoredName = Path.Join(_place, "one (restored).bin.cetox-partial");
        File.WriteAllText(restoredName, "half, under its keep-both name");
        var someoneElses = Path.Join(_place, "other.bin.cetox-partial");
        File.WriteAllText(someoneElses, "not for this file");
        File.Move(result.Files[1].HeldAt!, b);           // b: was back before Cetox stopped
        store.Reconcile();
        Assert.False(File.Exists(a + ".cetox-partial"));
        Assert.False(File.Exists(restoredName));
        Assert.True(File.Exists(someoneElses));
        var batch = Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
        Assert.Equal(a, Assert.Single(batch.Files).Original);
        Assert.Empty(ActionLogFormat.UnfinishedNotes(_log.ReadAll(), "restore-started"));
    }

    [Fact]
    public void A_held_copy_that_vanished_is_reported_as_already_gone_and_a_changed_one_stays()
    {
        if (HoldDrive is null) return;
        var a = Make("vanish.bin", 100, 30);
        var b = Make("grow.bin", 100, 31);
        var (plan, result, store) = HoldNow(a, b);
        File.Delete(result.Files[0].HeldAt!);
        File.AppendAllText(result.Files[1].HeldAt!, "more");
        var removed = store.Remove([store.Batches().Single(m => m.BatchId == plan.Id)]);
        Assert.Equal((Outcome.Done, "was already gone from the holding area"), (removed[0].Outcome, Cetox.Core.Texts.English.ReasonWords(removed[0].Reason!)));
        Assert.Equal(Outcome.Failed, removed[1].Outcome);
        Assert.True(File.Exists(result.Files[1].HeldAt!));
        Assert.Equal(b, Assert.Single(store.Batches().Single(m => m.BatchId == plan.Id).Files).Original);
    }

    // ----- Review 0.5: read-only files, the real place, the Recycle Bin policy, one window at a time (6, 8, 9, 10) -----

    [Fact]
    public void Read_only_files_are_deleted_and_held_and_come_back_read_only()
    {
        var a = Make("ro-delete.bin", 100, 32);
        File.SetAttributes(a, FileAttributes.ReadOnly);
        Assert.Equal(Outcome.Done, Assert.Single(Run(Plan(RemoveWay.Permanent, a)).Files).Outcome);
        Assert.False(File.Exists(a));
        if (HoldDrive is null) return;
        var b = Make("ro-hold.bin", 100, 33);
        File.SetAttributes(b, FileAttributes.ReadOnly);
        var (plan, result, store) = HoldNow(b);
        Assert.Equal(Outcome.Done, Assert.Single(result.Files).Outcome);
        Assert.Equal(Outcome.Done, Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth)).Outcome);
        Assert.True((File.GetAttributes(b) & FileAttributes.ReadOnly) != 0);
    }

    [Fact]
    public void A_file_reached_through_a_linked_folder_is_refused_by_its_real_place()
    {
        var real = Path.Join(_root, "real");
        Directory.CreateDirectory(real);
        var file = Path.Join(real, "f.bin");
        File.WriteAllBytes(file, new byte[10]);
        var via = Path.Join(_place, "via");
        try { Directory.CreateSymbolicLink(via, real); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        using (var direct = FileActions.Open(file, 10, null, read: false, out _, out _)) Assert.NotNull(direct);
        using var linked = FileActions.Open(Path.Join(via, "f.bin"), 10, null, read: false, out var fail, out _);
        Assert.Null(linked);
        Assert.Contains("real place", Cetox.Core.Texts.English.ReasonWords(fail.Reason!), StringComparison.Ordinal);
        Assert.True(File.Exists(file));
    }

    // Requirement: WAY-07
    [Fact]
    public void The_Recycle_Bin_is_not_offered_when_a_policy_switches_it_off()
    {
        var drive = Path.GetPathRoot(Path.GetTempPath())!.TrimEnd('\\');
        const string key = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
        Microsoft.Win32.RegistryKey? k;
        try { k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(key, writable: true); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException) { return; }
        using (k)
        {
            var before = k.GetValue("NoRecycleFiles");
            try
            {
                k.SetValue("NoRecycleFiles", 1, Microsoft.Win32.RegistryValueKind.DWord);
                Assert.False(ShellRecycleBin.Fits(drive, 1000, 1000));
            }
            finally
            {
                if (before is null) k.DeleteValue("NoRecycleFiles", throwOnMissingValue: false);
                else k.SetValue("NoRecycleFiles", before);
            }
        }
        Assert.True(ShellRecycleBin.Fits(drive, 1000, 1000));
        Assert.NotNull(ShellRecycleBin.Items(drive));
    }

    [Fact]
    public void Only_one_Cetox_window_at_a_time_works_on_files()
    {
        var path = Path.Join(_root, "actions.lock");
        using (var first = ActionLock.TryTake(path))
        {
            Assert.NotNull(first);
            Assert.Null(ActionLock.TryTake(path));
        }
        using var again = ActionLock.TryTake(path);
        Assert.NotNull(again);
    }

    // ----- Second review 0.5 -----

    [Fact]
    public void The_runner_has_a_second_fixed_drive_so_the_holding_tests_really_run()
    {
        if (Environment.GetEnvironmentVariable("CI") != "true") return; // a developer PC may have one drive
        Assert.NotNull(HoldDrive);
    }

    [Fact]
    public void Recovery_waits_when_the_holding_drive_cannot_be_reached()
    {
        var a = Make("away.bin", 100, 40);
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.HoldingArea, "Q:", [Planned(a)], DateTimeOffset.Now, Confirmed: true);
        var list = new HoldingManifest(1, plan.Id, "Q:", plan.Made, HoldingManifest.Holding, [new(a, @"Q:\Cetox Holding\x", 100)]);
        Directory.CreateDirectory(Path.Join(_root, "holding"));
        File.WriteAllText(IndexFile(plan.Id), list.ToJson());
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        File.Delete(a); // as if it had been moved to a drive that is not there now
        var store = new HoldingStore(_log, Path.Join(_root, "holding"), holdDrives: () => []);
        Assert.DoesNotContain(store.Reconcile(), r => r.Batch == plan.Id);   // nothing concluded...
        Assert.True(File.Exists(IndexFile(plan.Id)));                         // ...the list stays...
        Assert.Contains(ActionLogFormat.Unfinished(_log.ReadAll()), l => l.Batch == plan.Id); // ...and the next start tries again
    }

    [Fact]
    public void A_stray_file_in_the_batch_folder_does_not_keep_a_restored_batch_listed()
    {
        if (HoldDrive is null) return;
        var a = Make("stray-a.bin", 100, 41);
        var (plan, _, store) = HoldNow(a);
        var stray = Path.Join(HoldingStore.BatchFolder(HoldDrive, Sid, plan.Id), "stray.bin");
        File.WriteAllText(stray, "not in the list");
        Assert.Equal(Outcome.Done, Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth)).Outcome);
        Assert.DoesNotContain(store.Batches(), m => m.BatchId == plan.Id);
        Assert.False(File.Exists(IndexFile(plan.Id)));
        Assert.True(File.Exists(stray)); // never deleted unseen...
        Assert.Contains(_log.ReadAll(), l => l.Contains("holding-leftovers", StringComparison.Ordinal) && l.Contains("stray.bin", StringComparison.Ordinal)); // ...but logged
    }

    [Fact]
    public void A_crash_between_rename_and_delete_keeps_the_original_and_drops_the_identical_copy()
    {
        if (HoldDrive is null) return;
        var a = Make("both.bin", 2048, 42);
        var hash = Hash(a);
        var plan = Plan(RemoveWay.HoldingArea, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        var held = FileActions.HeldPath(HoldDrive, Sid, plan.Id, a);
        Directory.CreateDirectory(Path.GetDirectoryName(held)!);
        File.Copy(a, held); // the copy got its name; the original was not deleted yet
        var found = Assert.Single(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.Equal(Outcome.Stopped, Assert.Single(found.Results).Outcome);
        Assert.Equal(hash, Hash(a));
        Assert.False(File.Exists(held));
        Assert.DoesNotContain(store.Batches(), m => m.BatchId == plan.Id);
    }

    private string HeldByHand(CleanupPlan plan, string original, string from, string suffix = "")
    {
        var held = FileActions.HeldPath(HoldDrive!, Sid, plan.Id, original);
        Directory.CreateDirectory(Path.GetDirectoryName(held)!);
        File.Copy(from, held + suffix);
        return held;
    }

    [Fact]
    public void After_a_crash_a_held_file_stays_restorable_when_its_program_made_a_new_one()
    {
        if (HoldDrive is null) return;
        var a = Make("again.bin", 2048, 50);
        var hash = Hash(a);
        var plan = Plan(RemoveWay.HoldingArea, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        HeldByHand(plan, a, a);
        File.WriteAllText(a, "a new one, made while Cetox was gone");
        Assert.Contains(store.Reconcile(), r => r.Batch == plan.Id);
        var batch = Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
        Assert.Equal(Outcome.Done, Assert.Single(store.Restore(batch, RestoreConflict.KeepBoth)).Outcome);
        Assert.Equal(hash, Hash(Path.Join(_place, "again (restored).bin")));
        Assert.Equal("a new one, made while Cetox was gone", File.ReadAllText(a));
    }

    [Fact]
    public void A_partial_copy_that_may_be_the_only_one_is_never_cleaned_away()
    {
        if (HoldDrive is null) return;
        var a = Make("only.bin", 2048, 51);
        var plan = Plan(RemoveWay.HoldingArea, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        var half = Make("half.bin", 1000, 52); // not the listed size, so recovery cannot take it as the file
        var held = HeldByHand(plan, a, half, ".cetox-partial");
        File.Delete(a);
        store.Reconcile();
        Assert.True(File.Exists(held + ".cetox-incomplete"));
        Assert.Contains(_log.ReadAll(), l => l.Contains("holding-leftovers", StringComparison.Ordinal));
    }

    /// <summary>Helper review 0.14, 1: the incomplete copy also survives a later start and the end of its batch, and the
    /// result says so instead of "removed".</summary>
    [Fact]
    public void An_incomplete_copy_survives_the_restore_of_the_rest_of_its_batch()
    {
        if (HoldDrive is null) return;
        var a = Make("whole.bin", 2048, 59);
        var b = Make("cut.bin", 2048, 61);
        var plan = Plan(RemoveWay.HoldingArea, a, b);
        Assert.True(Store().Begin(plan));
        _log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now));
        HeldByHand(plan, a, a);
        var held = HeldByHand(plan, b, Make("half2.bin", 1000, 62), ".cetox-partial");
        File.Delete(a);
        File.Delete(b);
        var results = Store().Reconcile().Single(r => r.Batch == plan.Id).Results;
        Assert.Equal([Outcome.Done, Outcome.Failed], results.Select(r => r.Outcome).ToArray());
        Assert.Contains(".cetox-incomplete", Cetox.Core.Texts.English.ReasonWords(results[1].Reason!), StringComparison.Ordinal);
        var later = Store(); // Cetox started again
        Assert.Empty(later.Reconcile());
        Assert.All(later.Restore(later.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.True(File.Exists(a));
        Assert.True(File.Exists(held + ".cetox-incomplete"));
    }

    [Fact]
    public void A_held_copy_missing_after_a_cut_off_restore_is_said_not_dropped()
    {
        if (HoldDrive is null) return;
        var a = Make("asked.bin", 500, 63);
        var b = Make("other.bin", 500, 64);
        var (plan, result, store) = HoldNow(a, b);
        _log.Append(ActionLogFormat.Note("restore-started", plan.Id, DateTimeOffset.Now, [a])); // only a was asked for
        File.Delete(result.Files[1].HeldAt!);
        var said = store.Reconcile().Single(r => r.Batch == plan.Id).Results;
        Assert.Equal(Outcome.Failed, Assert.Single(said).Outcome);
        Assert.Equal(a, Assert.Single(store.Batches().Single(m => m.BatchId == plan.Id).Files).Original);
    }

    [Theory]
    [InlineData("late.bin")]
    [InlineData("late (restored).bin")]
    public void A_file_already_back_when_a_restore_was_cut_off_is_not_held_too(string backAs)
    {
        if (HoldDrive is null) return;
        var a = Make("late.bin", 2048, 53);
        var hash = Hash(a);
        var (plan, result, store) = HoldNow(a);
        _log.Append(ActionLogFormat.Note("restore-started", plan.Id, DateTimeOffset.Now, [a]));
        if (backAs != "late.bin") File.WriteAllText(a, "newer");
        File.Copy(result.Files[0].HeldAt!, Path.Join(_place, backAs)); // back, but the held copy was not deleted yet
        Assert.Contains(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.Equal(hash, Hash(Path.Join(_place, backAs)));
        Assert.DoesNotContain(store.Batches(), m => m.BatchId == plan.Id);
    }

    /// <summary>Presses Stop after the given number of files, on the working thread itself.</summary>
    private sealed class StopAfter(int files) : IProgress<int>, IDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        public CancellationToken Token => _stop.Token;
        public void Report(int value) { if (value >= files) _stop.Cancel(); }
        public void Dispose() => _stop.Dispose();
    }

    [Fact]
    public void A_stopped_restore_or_removal_leaves_the_rest_held_and_can_go_on_later()
    {
        if (HoldDrive is null) return;
        var files = Enumerable.Range(0, 6).Select(i => Make($"stop{i}.bin", 500, 60 + i)).ToArray();
        var (plan, _, store) = HoldNow(files);
        HoldingManifest Batch() => store.Batches().Single(m => m.BatchId == plan.Id);
        using (var stop = new StopAfter(2))
        {
            var back = store.Restore(Batch(), RestoreConflict.KeepBoth, progress: stop, stop: stop.Token);
            Assert.Equal(2, back.Count(r => r.Outcome == Outcome.Done));
            Assert.Equal(4, back.Count(r => r.Outcome == Outcome.Stopped));
        }
        Assert.Equal(4, Batch().Files.Count);
        using (var stop = new StopAfter(1))
        {
            var gone = store.Remove([Batch()], stop, stop.Token);
            Assert.Equal(1, gone.Count(r => r.Outcome == Outcome.Done));
        }
        Assert.Equal(3, Batch().Files.Count);
        Assert.All(store.Restore(Batch(), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
        Assert.Equal(5, files.Count(File.Exists));
        Assert.Empty(ActionLogFormat.Unfinished(_log.ReadAll()));
    }

    // Requirement: ACT-04
    [Fact]
    public void Stop_works_inside_a_big_file_and_leaves_the_original()
    {
        if (HoldDrive is null) return;
        var a = Make("big.bin", 3_000_000, 57);
        var hash = Hash(a);
        var plan = Plan(RemoveWay.HoldingArea, a);
        Assert.True(Store().Begin(plan));
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        var r = new FileActions(new ShellRecycleBin(), stop: stop.Token).Hold(plan.Files[0], plan.Id, HoldDrive);
        Assert.Equal(ActKind.Stopped, r.Kind);
        Assert.Equal(hash, Hash(a));
        Assert.False(File.Exists(FileActions.HeldPath(HoldDrive, Sid, plan.Id, a) + ".cetox-partial"));
    }

    // Requirement: ACT-08
    [Theory] // second review R-12: names in other scripts, and one with an emoji and a combining mark
    [InlineData("Документы")]
    [InlineData("المستندات")]
    [InlineData("เอกสาร")]
    [InlineData("書類")]
    [InlineData("Übergröße é 📁")]
    public void Names_in_every_script_are_held_and_come_back(string folder)
    {
        if (HoldDrive is null) return;
        var a = Make(Path.Join(folder, folder + ".bin"), 700, 58);
        var hash = Hash(a);
        var (plan, result, store) = HoldNow(a);
        Assert.Equal(Outcome.Done, Assert.Single(result.Files).Outcome);
        Assert.False(File.Exists(a));
        Assert.Equal(Outcome.Done, Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth)).Outcome);
        Assert.Equal(hash, Hash(a));
        Assert.Contains(ActionLogFormat.Parse(_log.ReadAll()), l => (l.Files ?? []).Any(f => f.Path == a));
    }

    /// <summary>Review D-09: a file only kept in the cloud is never counted or listed, so it is never downloaded.</summary>
    [Fact]
    public void A_cloud_only_file_is_not_looked_at()
    {
        var here = Make("here.bin", 100, 1);
        var cloud = Make("cloud.bin", 100, 2);
        File.SetAttributes(cloud, FileAttributes.Offline);
        var seen = new List<string>();
        Cetox.Core.Cleanup.CleanupMeasurer.Walk(Path.GetDirectoryName(here)!, null, null, CancellationToken.None, (p, _, _) => seen.Add(p));
        Assert.Contains(here, seen);
        Assert.DoesNotContain(cloud, seen);
    }

    /// <summary>Review D-09: past its limit the log is put aside, with its second copy, and a new one begins; never while
    /// a batch is unfinished.</summary>
    [Fact]
    public void A_full_log_is_put_aside_but_never_with_an_unfinished_batch_in_it()
    {
        var path = Path.Join(_root, "rotate", "actions.log");
        var log = new ActionLogFile(path) { HistoryPath = Path.Join(_root, "rotate-copy", "actions.log") };
        var plan = Plan(RemoveWay.Permanent, Make("r.bin", 10));
        Assert.True(log.Append(ActionLogFormat.Started(plan, DateTimeOffset.Now)));
        var filler = ActionLogFormat.Note("test", "-", DateTimeOffset.Now, [new string('x', 1 << 20)]);
        for (var i = 0; i < 21; i++) Assert.True(log.Append(filler));
        Assert.True(new FileInfo(path).Length > ActionLogFile.Limit);
        Assert.False(File.Exists(path + ".1"), "an unfinished batch is still in it");
        Assert.True(log.Append(ActionLogFormat.Finished(new BatchResult(plan.Id, plan.Way, [new(plan.Files[0].Path, 10, Outcome.Done)], Started: true, LogComplete: true), DateTimeOffset.Now)));
        Assert.True(log.Append(ActionLogFormat.Note("test", "-", DateTimeOffset.Now, ["new log"])));
        Assert.True(File.Exists(path + ".1") && File.Exists(log.HistoryPath + ".1"));
        Assert.Single(log.ReadAll());
    }

    /// <summary>Review D-09 (L-04): a holding drive that really is full, a small virtual disk made for this test (CI only: it
    /// needs an administrator). The file that does not fit stays, no half copy is left, and the rest is not touched.</summary>
    // Requirement: ACT-05
    [Fact]
    public void A_drive_that_is_really_full_leaves_every_file_where_it_was()
    {
        if (Environment.GetEnvironmentVariable("CI") != "true") return; // needs an administrator
        var letter = Enumerable.Range('R', 8).Select(c => (char)c).First(c => !Directory.Exists(c + @":\"));
        var disk = Path.Join(_root, "small.vhd");
        void Diskpart(params string[] lines)
        {
            var script = Path.Join(_root, "disk.txt");
            File.WriteAllLines(script, lines);
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("diskpart", ["/s", script]) { RedirectStandardOutput = true })!;
            var said = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            Assert.True(p.ExitCode == 0, said);
        }
        Directory.CreateDirectory(_root);
        Diskpart($"create vdisk file=\"{disk}\" maximum=40 type=fixed", $"select vdisk file=\"{disk}\"", "attach vdisk", "create partition primary",
            "format fs=ntfs quick", $"assign letter={letter}");
        try
        {
            var small = Make("small.bin", 1_000_000, 70);
            var big = Make("big.bin", 60_000_000, 71);
            var after = Make("after.bin", 1000, 72);
            var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.HoldingArea, letter + ":", [Planned(small), Planned(big), Planned(after)], DateTimeOffset.Now, Confirmed: true);
            var store = Store();
            Assert.True(store.Begin(plan));
            var result = Run(plan);
            Assert.Equal([Outcome.Done, Outcome.SkippedNoRoom, Outcome.SkippedNoRoom], result.Files.Select(f => f.Outcome).ToArray());
            Assert.True(File.Exists(big) && File.Exists(after));
            Assert.Empty(Directory.GetFiles(HoldingStore.BatchFolder(letter + ":", Sid, plan.Id), "*.cetox-partial", SearchOption.AllDirectories));
            Assert.True(store.Finish(result, letter + ":", plan.Made));
            Assert.All(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth), r => Assert.Equal(Outcome.Done, r.Outcome));
            Assert.True(File.Exists(small));
        }
        finally
        {
            Diskpart($"select vdisk file=\"{disk}\"", "detach vdisk");
        }
    }

    [Fact]
    public void One_folder_named_like_a_short_name_does_not_stop_the_batch()
    {
        if (HoldDrive is null) return;
        var odd = Make(@"backup~1\odd.bin", 100, 54);
        var a = Make("plain.bin", 100, 55);
        var plan = Plan(RemoveWay.HoldingArea, odd, a);
        var store = Store();
        Assert.True(store.Begin(plan));
        var result = Run(plan);
        Assert.Equal([Outcome.SkippedGuard, Outcome.Done], result.Files.Select(f => f.Outcome).ToArray());
        Assert.True(store.Finish(result, HoldDrive, plan.Made));
        Assert.True(File.Exists(odd));
        Assert.Single(store.Batches().Single(m => m.BatchId == plan.Id).Files);
    }

    [Fact]
    public void A_path_too_long_for_the_Recycle_Bin_says_so()
    {
        var a = Make(Path.Join(new string('d', 120), new string('e', 120), "long.bin"), 100, 56);
        Assert.True(a.Length >= 260);
        var r = new FileActions(new ShellRecycleBin()).Recycle(Planned(a));
        Assert.Equal(ActKind.Failed, r.Kind);
        Assert.Contains("too long", Cetox.Core.Texts.English.ReasonWords(r.Reason!), StringComparison.Ordinal);
        Assert.True(File.Exists(a));
    }

    [Fact]
    public void An_account_folder_open_to_other_accounts_is_refused()
    {
        if (HoldDrive is null) return;
        const string stranger = "S-1-5-21-1-2-3-4998";
        var folder = HoldingStore.UserRoot(HoldDrive, stranger);
        Directory.CreateDirectory(folder); // plain folder: permissions inherited from the drive
        try
        {
            Assert.NotNull(HoldingStore.Check(HoldDrive, stranger, create: false));
            Assert.False(HoldingStore.CanHold(HoldDrive, stranger));
        }
        finally { Directory.Delete(folder); }
    }

    [Fact]
    public void During_a_batch_the_account_folder_cannot_be_renamed_or_swapped()
    {
        if (HoldDrive is null) return;
        var a = Make("pinned.bin", 100, 43);
        var store = Store();
        var plan = Plan(RemoveWay.HoldingArea, a);
        using (var pin = store.Start(plan))
        {
            Assert.NotNull(pin);
            var mine = HoldingStore.UserRoot(HoldDrive, Sid);
            var moved = mine + "-moved";
            var error = Record.Exception(() => Directory.Move(mine, moved));
            if (error is null) Directory.Move(moved, mine); // put it back before failing
            Assert.True(error is IOException or UnauthorizedAccessException, $"the folder could be renamed during a batch ({error})");
            var result = Run(plan);
            Assert.True(store.Finish(result, HoldDrive, plan.Made));
        }
        Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
    }

    // ----- 0.5.1 -----

    // Requirement: ACT-06
    [Fact]
    public void A_crash_is_recorded_and_told_once_at_the_next_start()
    {
        var log = new CrashLog(Path.Join(_root, "app"));
        Assert.Null(log.TakeUnseen());
        log.Write(new InvalidOperationException("shown, not a crash"), "0.5.1", closing: false);
        Assert.Null(log.TakeUnseen()); // an error that was shown and kept Cetox open is only recorded
        try { throw new InvalidOperationException("The calling thread cannot access this object"); }
        catch (InvalidOperationException ex) { log.Write(ex, "0.5.1", closing: true); }
        var seen = log.TakeUnseen();
        Assert.True(seen.HasValue);
        var details = seen.GetValueOrDefault().Details;
        Assert.Contains("Cetox 0.5.1 · closed", details, StringComparison.Ordinal);
        Assert.Contains("The calling thread cannot access this object", details, StringComparison.Ordinal);
        Assert.DoesNotContain("shown, not a crash", details, StringComparison.Ordinal); // the last record only
        Assert.Null(log.TakeUnseen()); // told once
        Assert.Contains("shown, not a crash", File.ReadAllText(log.FilePath), StringComparison.Ordinal);

        // No user name, PC name or user folder in the record (P-002), so "Copy details" can be shared.
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        log.Write(new IOException($"Access to the path '{Path.Join(profile, "AppData", "x.tmp")}' is denied on {Environment.MachineName} for {Environment.UserName}."), "0.5.1", closing: true);
        var scrubbed = log.TakeUnseen().GetValueOrDefault().Details;
        Assert.Contains("<user folder>", scrubbed, StringComparison.Ordinal);
        Assert.DoesNotContain(profile, scrubbed, StringComparison.OrdinalIgnoreCase);
        if (Environment.MachineName.Length >= 3) Assert.DoesNotContain(Environment.MachineName, scrubbed, StringComparison.OrdinalIgnoreCase);
        if (Environment.UserName.Length >= 3) Assert.DoesNotContain(Environment.UserName, scrubbed, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_removal_cut_off_by_a_crash_is_worked_out_at_start()
    {
        if (HoldDrive is null) return;
        var a = Make("cut-remove-a.bin", 100, 50);
        var b = Make("cut-remove-b.bin", 100, 51);
        var (plan, result, store) = HoldNow(a, b);
        _log.Append(ActionLogFormat.Note("remove-started", plan.Id, DateTimeOffset.Now, [a, b]));
        File.Delete(result.Files[0].HeldAt!); // a was removed, then Cetox was ended
        var found = Assert.Single(store.Reconcile(), r => r.Batch == plan.Id);
        Assert.Equal((a, Outcome.Done), (Assert.Single(found.Results).Path, found.Results[0].Outcome));
        var batch = Assert.Single(store.Batches(), m => m.BatchId == plan.Id);
        Assert.Equal(b, Assert.Single(batch.Files).Original);
        Assert.True(File.Exists(result.Files[1].HeldAt!));
        Assert.Empty(ActionLogFormat.UnfinishedNotes(_log.ReadAll(), "remove-started"));
    }

    // ----- 0.9 part E (owner's 0.5.1 notes) -----

    /// <summary>Paths of 260 characters and more (L-05): Windows answers "cannot find the path specified" to a direct
    /// call without the long-path form, although the file is there. A held copy's path is about 90 characters longer than
    /// the original, so deep cache files failed (owner's 0.5.1 log, "Windows refused 74").</summary>
    // Requirement: ACT-08
    [Fact]
    public void Files_with_paths_over_260_characters_are_held_restored_and_deleted()
    {
        var deep = _place;
        while (deep.Length < 230) deep = Path.Join(deep, "a-rather-long-cache-folder-name");
        Directory.CreateDirectory(deep);
        var a = Path.Join(deep, "f_00000a-cache-entry-with-a-long-name.bin");
        File.WriteAllBytes(a, new byte[300]);
        Assert.True(a.Length > 260, a.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var hash = Hash(a);
        if (HoldDrive is not null)
        {
            var (plan, result, store) = HoldNow(a);
            Assert.Equal(Outcome.Done, Assert.Single(result.Files).Outcome);
            Assert.True(result.Files[0].HeldAt!.Length > 300);
            Assert.Equal(Outcome.Done, Assert.Single(store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth)).Outcome);
            Assert.Equal(hash, Hash(a));
        }
        Assert.Equal(Outcome.Done, Assert.Single(Run(Plan(RemoveWay.Permanent, a)).Files).Outcome);
        Assert.False(File.Exists(a));
    }

    [Fact]
    public void A_file_removed_by_its_own_program_before_Cetox_reaches_it_is_already_gone()
    {
        var a = Make("vanishes.tmp", 100, 60);
        var plan = Plan(RemoveWay.Permanent, a);
        File.Delete(a);
        Assert.Equal(Outcome.SkippedGone, Assert.Single(Run(plan).Files).Outcome);
        // Its whole folder gone too ("cannot find the path specified"): still already gone.
        var folder = Path.Join(_place, "tool-session");
        Directory.CreateDirectory(folder);
        var b = Path.Join(folder, "work.tmp");
        File.WriteAllBytes(b, new byte[50]);
        var plan2 = Plan(RemoveWay.Permanent, b);
        Directory.Delete(folder, recursive: true);
        Assert.Equal(Outcome.SkippedGone, Assert.Single(Run(plan2).Files).Outcome);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string newName, string existing, IntPtr security);
}

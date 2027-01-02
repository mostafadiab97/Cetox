using System.Security.Cryptography;
using System.Text;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Alone, after the other tests: these take long, and "find again" looks at every batch on the holding drive.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LargeHoldingAlone
{
    public const string Name = "Large holding";
}

/// <summary>Stands for the power going off: no code of Cetox knows it, so none can handle it.</summary>
public sealed class PowerCutException() : Exception("the power went off");

/// <summary>
/// One very large cleaning on the real disks, and what the tests ask about it. Files are spoken of by number: paths here are
/// thousands of characters long and would bury a failure message.
/// </summary>
internal sealed class LargeCleaning : IDisposable
{
    public static readonly string Sid = HoldingStore.CurrentSid();

    /// <summary>The runner's second fixed drive; null on a PC without one (<see cref="ActionTests"/> proves the runner has it).</summary>
    public static string? HoldDrive => DriveInfo.GetDrives().FirstOrDefault(d => d.DriveType == DriveType.Fixed && d.IsReady
        && !Path.GetTempPath().StartsWith(d.Name, StringComparison.OrdinalIgnoreCase))?.Name.TrimEnd('\\');

    private readonly string _drive;
    private readonly int _size;
    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-large-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly Dictionary<string, int> _numbers;
    private readonly HashSet<string> _batchIds = new(StringComparer.Ordinal);

    public string Place { get; }
    public string Index { get; }
    public ActionLogFile Log { get; }
    public CleanupPlan Plan { get; }
    public IReadOnlyList<string> Paths { get; }
    /// <summary>The date every folder has before the cleaning; file n was changed n seconds later.</summary>
    public DateTime Old { get; } = DateTime.UtcNow.Date.AddDays(-20);
    public int Count => Paths.Count;

    public LargeCleaning(string drive, int count, int size, Func<int, string> nameInPlace)
    {
        (_drive, _size) = (drive, size);
        Place = Path.Join(_root, "cache");
        Index = Path.Join(_root, "holding");
        Directory.CreateDirectory(Place);
        Directory.CreateDirectory(Path.Join(_root, "log"));
        Log = new ActionLogFile(Path.Join(_root, "log", "actions.log"));
        Paths = [.. Enumerable.Range(0, count).Select(i => Path.Join(Place, nameInPlace(i)))];
        _numbers = Paths.Select((p, i) => (p, i)).ToDictionary(x => x.p, x => x.i, StringComparer.OrdinalIgnoreCase);
        foreach (var folder in Paths.Select(p => Path.GetDirectoryName(p)!).Distinct(StringComparer.Ordinal)) Directory.CreateDirectory(folder);
        var planned = new PlannedFile[count];
        Parallel.For(0, count, i =>
        {
            File.WriteAllBytes(Paths[i], Content(i));
            File.SetCreationTimeUtc(Paths[i], Created(i));
            File.SetLastWriteTimeUtc(Paths[i], Written(i));
            var f = new FileInfo(Paths[i]);
            planned[i] = new PlannedFile(Paths[i], f.Length, FileActions.Changed(f.LastWriteTimeUtc, f.CreationTimeUtc), "test", Place);
        });
        foreach (var folder in Folders())
        {
            Directory.SetCreationTimeUtc(folder, Old);
            Directory.SetLastWriteTimeUtc(folder, Old);
        }
        Plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.HoldingArea, drive, planned, DateTimeOffset.Now, Confirmed: true);
        _batchIds.Add(Plan.Id);
    }

    public void Dispose()
    {
        foreach (var id in _batchIds) Delete(HoldingStore.BatchFolder(_drive, Sid, id));
        Delete(_root);

        static void Delete(string folder)
        {
            try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private DateTime Created(int i) => Old.AddSeconds(i).AddDays(-1);

    private DateTime Written(int i) => Old.AddSeconds(i);

    private byte[] Content(int i)
    {
        var data = new byte[_size];
        new Random(i).NextBytes(data);
        return data;
    }

    public List<string> Folders() => [Place, .. Directory.EnumerateDirectories(Place, "*", SearchOption.AllDirectories)];

    public int Number(string path) => _numbers.TryGetValue(path, out var i) ? i : -1;

    public List<int> Numbers(IEnumerable<string> paths) => [.. paths.Select(Number).Order()];

    public List<int> Numbers(IEnumerable<FileResult> results, Outcome outcome) => Numbers(results.Where(r => r.Outcome == outcome).Select(r => r.Path));

    public List<int> InPlace() => [.. Enumerable.Range(0, Count).Where(i => File.Exists(Paths[i]))];

    public HoldingStore Store() => new(Log, Index, holdDrives: () => [_drive]);

    /// <summary>The real file actions, watched. <paramref name="afterHold"/> gets the number of files moved so far.</summary>
    public BatchResult? Run(HoldingStore store, CancellationToken stop = default, IProgress<int>? progress = null, Action<int>? beforeHold = null,
        Action<int>? afterHold = null, IActionLog? log = null)
    {
        try { return store.Run(Plan, new ActionRunner(new Hands(_batchIds, beforeHold, afterHold), log ?? Log, new SafetyGuard([], [])), stop, progress); }
        finally { KnowTheLists(); }
    }

    /// <summary>A part that was prepared and got no file yet has a list and a folder too.</summary>
    private void KnowTheLists() => _batchIds.UnionWith(ListFiles().Select(f => Path.GetFileNameWithoutExtension(f)!));

    /// <summary>What the holding area shows of this cleaning: one entry, whatever number of lists lies behind it (HLD-12).</summary>
    public HoldingManifest One(IEnumerable<HoldingManifest> shown)
    {
        var mine = Mine(shown);
        Assert.True(mine.Count == 1, $"shown as {mine.Count} batches, not as one");
        Assert.Equal(Plan.Id, mine[0].BatchId);
        return mine[0];
    }

    public List<HoldingManifest> Mine(IEnumerable<HoldingManifest> shown) =>
        [.. shown.Where(m => m.BatchId == Plan.Id || m.Files.Any(f => Number(f.Original) >= 0))];

    public List<string> ListFiles() => Directory.Exists(Index) ? [.. Directory.GetFiles(Index, "*.json")] : [];

    /// <summary>Cetox 0.17.0 knows nothing of large cleanings: every stored list is, on its own, one that it reads, and it works
    /// out where a held file lies from the list's own id. Together they name every held file once.</summary>
    public int ListsAreSoundFor0170(IReadOnlyCollection<int> held)
    {
        var named = new List<string>();
        var groups = new List<string?>();
        foreach (var file in ListFiles())
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var size = new FileInfo(file).Length;
            Assert.True(size <= 64 << 20, $"{name}: {size} bytes, more than 0.17.0 reads");
            var list = HoldingManifest.FromJson(File.ReadAllText(file));
            Assert.True(list is not null, $"{name} is not a sound list");
            if (Mine([list]).Count == 0) continue; // "find again" may have brought batches of others on the holding drive
            Assert.Equal(1, list.Version);
            Assert.Equal(name, list.BatchId);
            Assert.Equal(HoldingManifest.Held, list.State);
            foreach (var f in list.Files)
            {
                var number = Number(f.Original);
                Assert.True(f.Sha256 is not null, $"file {number} has no fingerprint in {name}");
                Assert.True(File.Exists(FileActions.HeldPath(_drive, Sid, list.BatchId, f.Original)), $"file {number} is not where 0.17.0 looks for it");
            }
            named.AddRange(list.Files.Select(f => f.Original));
            groups.Add(list.Group);
        }
        Assert.Equal(held.Order(), Numbers(named));
        if (groups.Count > 1) Assert.Equal(Plan.Id, Assert.Single(groups.Distinct()));
        return groups.Count;
    }

    /// <summary>The copies beside the held files: what a new installation finds (HLD-07).</summary>
    public void CopiesBesideTheFilesAreSound()
    {
        foreach (var file in ListFiles())
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var copy = Path.Join(HoldingStore.BatchFolder(_drive, Sid, id), "manifest.json");
            Assert.True(File.Exists(copy), $"no copy of list {id}");
            Assert.True(new FileInfo(copy).Length <= 64 << 20, $"the copy of list {id} is too large");
            var list = HoldingManifest.FromJson(File.ReadAllText(copy));
            Assert.True(list is not null, $"the copy of list {id} is not sound");
            Assert.Equal(id, list.BatchId);
            Assert.Equal(Numbers(HoldingManifest.FromJson(File.ReadAllText(file))!.Files.Select(f => f.Original)), Numbers(list.Files.Select(f => f.Original)));
        }
    }

    /// <summary>HLD-02: content and both dates as before the cleaning.</summary>
    public void AreBack(IEnumerable<int> files)
    {
        var wrong = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(files, i =>
        {
            if (!File.Exists(Paths[i])) wrong.Add($"{i}: not there");
            else if (!File.ReadAllBytes(Paths[i]).AsSpan().SequenceEqual(Content(i))) wrong.Add($"{i}: other content");
            else if (File.GetLastWriteTimeUtc(Paths[i]) != Written(i)) wrong.Add($"{i}: changed {File.GetLastWriteTimeUtc(Paths[i]):u}, was {Written(i):u}");
            else if (File.GetCreationTimeUtc(Paths[i]) != Created(i)) wrong.Add($"{i}: made {File.GetCreationTimeUtc(Paths[i]):u}, was {Created(i):u}");
        });
        Assert.True(wrong.IsEmpty, $"{wrong.Count} files are not as they were: {string.Join("; ", wrong.Take(5))}");
    }

    /// <summary>HLD-01: each held copy is the original, and the fingerprint kept with it is that of the original.</summary>
    public void AreHeldTrue(IEnumerable<FileResult> done)
    {
        var wrong = new List<string>();
        foreach (var r in done)
        {
            var i = Number(r.Path);
            var content = Content(i);
            if (r.HeldAt is null || !File.Exists(r.HeldAt)) wrong.Add($"{i}: no held copy");
            else if (!File.ReadAllBytes(r.HeldAt).AsSpan().SequenceEqual(content)) wrong.Add($"{i}: other content");
            else if (!string.Equals(r.Sha256, Convert.ToHexString(SHA256.HashData(content)), StringComparison.OrdinalIgnoreCase)) wrong.Add($"{i}: other fingerprint");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} held copies are wrong: {string.Join("; ", wrong.Take(5))}");
    }

    /// <summary>LOK-08: a folder only Cetox touched has its old date, so the next look does not take it for a folder in use.</summary>
    public void FoldersHaveTheirOldDates(params string[] except)
    {
        var late = Folders().Where(f => !except.Contains(f, StringComparer.OrdinalIgnoreCase) && (Directory.GetLastWriteTimeUtc(f) - Old).Duration() > TimeSpan.FromSeconds(2)).ToList();
        Assert.True(late.Count == 0, $"{late.Count} folders look used, the first is {late.FirstOrDefault()?.Length} characters deep: {(late.Count == 0 ? "" : Directory.GetLastWriteTimeUtc(late[0]).ToString("u", null))}");
    }

    public void NothingIsLeftInTheHoldingArea()
    {
        Assert.Empty(Mine(Store().Batches()));
        Assert.True(ListFiles().Count == 0, "a list is left");
        Assert.DoesNotContain(_batchIds, id => Directory.Exists(HoldingStore.BatchFolder(_drive, Sid, id)));
    }

    public bool AnythingHeldOnDisk() => _batchIds.Any(id => Directory.Exists(Path.Join(HoldingStore.BatchFolder(_drive, Sid, id), "files")));

    public string BatchFolderOf(string id) => HoldingStore.BatchFolder(_drive, Sid, id);

    /// <summary>
    /// The disk as it is when the power goes off. An exception lets "finally" blocks run on its way out and a power cut does not:
    /// what they write to Cetox's lists and log is undone by <see cref="PutBack"/>, so the next start sees the true moment.
    /// </summary>
    public sealed class Moment
    {
        private readonly LargeCleaning _of;
        private readonly Dictionary<string, byte[]> _files;

        public Moment(LargeCleaning of)
        {
            _of = of;
            of.KnowTheLists();
            _files = Own().ToDictionary(f => f, Read, StringComparer.OrdinalIgnoreCase);
        }

        private List<string> Own() =>
        [
            .. new[] { _of.Index, Path.GetDirectoryName(_of.Log.Path)! }.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*", SearchOption.AllDirectories)),
            .. _of._batchIds.Select(id => Path.Join(_of.BatchFolderOf(id), "manifest.json")).Where(File.Exists),
        ];

        private static byte[] Read(string file)
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var data = new byte[stream.Length];
            stream.ReadExactly(data);
            return data;
        }

        public void PutBack()
        {
            foreach (var later in Own().Where(f => !_files.ContainsKey(f))) File.Delete(later);
            foreach (var (file, data) in _files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, data);
            }
        }
    }

    private sealed class Hands(HashSet<string> batchIds, Action<int>? before, Action<int>? after) : IFileActions
    {
        private readonly FileActions _real = new(new ShellRecycleBin());
        private int _held;

        public bool Unchanged(PlannedFile file) => _real.Unchanged(file);
        public bool Gone(PlannedFile file) => _real.Gone(file);
        public bool Exists(string path) => _real.Exists(path);
        public long? SizeOf(string path) => _real.SizeOf(path);
        public bool? SameContent(string kept, string other, CancellationToken stop) => _real.SameContent(kept, other, stop);
        public ActResult Delete(PlannedFile file) => throw new InvalidOperationException("a holding cleaning deletes nothing");
        public ActResult Recycle(PlannedFile file) => throw new InvalidOperationException("a holding cleaning recycles nothing");
        public IReadOnlyList<FileResult> RemoveEmptyFolders(string folder, string keptFolder, IReadOnlySet<string> planned) => _real.RemoveEmptyFolders(folder, keptFolder, planned);

        public ActResult Hold(PlannedFile file, string batchId, string drive)
        {
            batchIds.Add(batchId);
            before?.Invoke(_held);
            var result = _real.Hold(file, batchId, drive);
            if (result.Kind == ActKind.Done) after?.Invoke(++_held);
            return result;
        }
    }
}

/// <summary>Runs on the working thread itself, unlike <see cref="Progress{T}"/>, and remembers what was reported.</summary>
internal sealed class Steps(Action<int>? at = null) : IProgress<int>
{
    public List<int> Seen { get; } = [];

    public void Report(int value)
    {
        Seen.Add(value);
        at?.Invoke(value);
    }
}

/// <summary>
/// HLD-12: a cleaning too large for one stored list. 1,000 files are enough for that when each path is about 12,000 characters
/// of letters that take six bytes each in the list. Every folder gets files from the whole cleaning, so no split of the work keeps
/// a folder to itself. Written from the requirements, before the code (D-079).
/// </summary>
[Trait("Category", "Long")] // minutes: a CI job of its own
[Collection(LargeHoldingAlone.Name)]
public sealed class LargeHoldingTests : IDisposable
{
    private const int Files = 1_000, Leaves = 40, Levels = 47, TwoThirds = 667;

    private static readonly string Deep = string.Join('\\', Enumerable.Range(0, Levels).Select(l => $"{l:000}" + string.Concat(Enumerable.Repeat("ملف&+📁", 35))));

    private static string Leaf(int i) => Path.Join(Deep, $"leaf {i % Leaves:00}");

    private LargeCleaning? _made;

    public void Dispose() => _made?.Dispose();

    private LargeCleaning Make(string drive)
    {
        _made = new LargeCleaning(drive, Files, 64, i => Path.Join(Leaf(i), $"f_{i:000000}.bin"));
        // The premise of this class: one list of all of it is more than can be read back.
        var one = new HoldingManifest(HoldingManifest.CurrentVersion, _made.Plan.Id, drive, _made.Plan.Made, HoldingManifest.Held,
            [.. _made.Paths.Select(p => new HeldEntry(p, FileActions.HeldPath(drive, LargeCleaning.Sid, _made.Plan.Id, p), 64, new string('A', 64)))]);
        Assert.True(Encoding.UTF8.GetByteCount(one.ToJson()) > HoldingManifest.MaxBytes * 3L / 2, "the test's cleaning is not too large for one list");
        return _made;
    }

    private static List<int> All => [.. Enumerable.Range(0, Files)];

    private static void AllDone(LargeCleaning c, BatchResult? result)
    {
        Assert.NotNull(result);
        Assert.Equal(c.Plan.Id, result.BatchId);
        Assert.True(result.Started && result.LogComplete);
        Assert.Equal(All, c.Numbers(result.Files, Outcome.Done)); // each file, once
        Assert.Equal(Files, result.Files.Count);
    }

    // Requirement: HLD-12, HLD-01, ACT-01
    [Fact]
    public void A_cleaning_too_large_for_one_list_is_held_and_shown_as_one()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var store = c.Store();
        var steps = new Steps();
        List<int>? logged = null;
        var result = c.Run(store, progress: steps, beforeHold: held =>
        {
            if (held == 0) logged ??= c.Numbers(ActionLogFormat.Parse(c.Log.ReadAll()).SelectMany(l => l.Files ?? []).Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase));
        });

        AllDone(c, result);
        Assert.Equal(All, logged); // ACT-01: the whole list, not that of a first part, before the first file
        Assert.Equal(steps.Seen.Order(), steps.Seen);
        Assert.Equal(Files, steps.Seen[^1]);
        Assert.Empty(c.InPlace());
        c.AreHeldTrue(result!.Files);

        var shown = c.One(store.Batches());
        Assert.Equal(All, c.Numbers(shown.Files.Select(f => f.Original)));
        Assert.Equal(Files * 64L, shown.Bytes);
        Assert.Empty(c.Mine(store.Unreachable().Select(a => a.Batch)));
        Assert.True(c.ListsAreSoundFor0170(All) > 1, "one list cannot hold it");
        c.CopiesBesideTheFilesAreSound();
        Assert.Empty(c.Store().Reconcile()); // it ended well: the next start has nothing to tell
    }

    // Requirement: HLD-12, HLD-06, HLD-08, ACT-04
    [Fact]
    public void It_is_removed_for_good_as_one_and_said_as_one_when_its_drive_is_away()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var store = c.Store();
        AllDone(c, c.Run(store));

        // The drive is unplugged: every list names one that is not there.
        var lists = c.ListFiles().ToDictionary(f => f, File.ReadAllText);
        foreach (var (file, json) in lists)
        {
            var m = HoldingManifest.FromJson(json)!;
            File.WriteAllText(file, (m with { Drive = "Q:", Files = m.Files.Select(f => f with { Held = "Q" + f.Held[1..] }).ToList() }).ToJson());
        }
        var cut = new HoldingStore(c.Log, c.Index, holdDrives: () => []);
        Assert.Empty(c.Mine(cut.Batches()));
        var away = cut.Unreachable();
        Assert.Equal(All, c.Numbers(c.One(away.Select(a => a.Batch)).Files.Select(f => f.Original)));
        Assert.False(away.Single(a => a.Batch.BatchId == c.Plan.Id).DriveThere);
        Assert.False(cut.Forget(c.One(away.Select(a => a.Batch)))); // it may come back
        foreach (var (file, json) in lists) File.WriteAllText(file, json);

        // Stop in the middle of the removal: the rest stays held, still one.
        using var stop = new CancellationTokenSource();
        var gone = store.Remove([c.One(store.Batches())], new Steps(n => { if (n >= Files / 2) stop.Cancel(); }), stop.Token);
        var removed = c.Numbers(gone, Outcome.Done);
        Assert.InRange(removed.Count, Files / 2, Files / 2 + 1);
        Assert.Equal(All, c.Numbers(gone.Select(r => r.Path)));
        var rest = All.Except(removed).ToList();
        Assert.Equal(rest, c.Numbers(c.One(c.Store().Batches()).Files.Select(f => f.Original)));
        c.ListsAreSoundFor0170(rest);

        Assert.Equal(rest, c.Numbers(store.Remove([c.One(store.Batches())]), Outcome.Done));
        c.NothingIsLeftInTheHoldingArea();
        Assert.Empty(c.InPlace());
    }

    // Requirement: HLD-12, HLD-02, HLD-06, LOK-08
    [Fact]
    public void Ticked_files_and_then_all_come_back_as_they_were()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var store = c.Store();
        AllDone(c, c.Run(store));
        var used = Path.Join(c.Place, Leaf(5));
        Thread.Sleep(50); // a later tick of Windows' file clock (ActionTests, LOK-08)
        File.WriteAllText(Path.Join(used, "new.txt"), "a program is here");
        File.Delete(Path.Join(used, "new.txt"));

        var ticked = All.Where(i => i % 97 == 0).ToList(); // from one end of the cleaning to the other
        var some = store.Restore(c.One(store.Batches()), RestoreConflict.KeepBoth, ticked.Select(i => c.Paths[i]).ToHashSet(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(ticked, c.Numbers(some, Outcome.Done));
        Assert.Equal(ticked, c.InPlace());
        c.AreBack(ticked);
        var rest = All.Except(ticked).ToList();
        Assert.Equal(rest, c.Numbers(c.One(c.Store().Batches()).Files.Select(f => f.Original)));
        c.ListsAreSoundFor0170(rest);

        var back = store.Restore(c.One(store.Batches()), RestoreConflict.KeepBoth);
        Assert.Equal(rest, c.Numbers(back, Outcome.Done));
        Assert.Equal(rest.Count, back.Count);
        c.AreBack(All);
        c.FoldersHaveTheirOldDates(except: used);
        Assert.True(Directory.GetLastWriteTimeUtc(used) > c.Old.AddDays(1), "a program used it after the cleaning");
        c.NothingIsLeftInTheHoldingArea();
    }

    // Requirement: HLD-12, ACT-04
    [Fact]
    public void Stop_in_the_middle_keeps_what_was_moved_listed_and_the_rest_in_place()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var store = c.Store();
        using var stop = new CancellationTokenSource();
        var result = c.Run(store, stop.Token, new Steps(n => { if (n >= TwoThirds) stop.Cancel(); }));
        Assert.NotNull(result);
        Assert.Equal(c.Plan.Id, result.BatchId);
        Assert.Equal(All, c.Numbers(result.Files.Select(r => r.Path))); // each file exactly one outcome
        var moved = c.Numbers(result.Files, Outcome.Done);
        var left = c.Numbers(result.Files, Outcome.Stopped);
        Assert.InRange(moved.Count, TwoThirds, TwoThirds + 1);
        Assert.Equal(Files, moved.Count + left.Count);
        Assert.Equal(left, c.InPlace());
        c.AreBack(left); // untouched

        store = c.Store();
        Assert.Empty(store.Reconcile()); // Stop is no hard end
        Assert.Equal(moved, c.Numbers(c.One(store.Batches()).Files.Select(f => f.Original)));
        c.ListsAreSoundFor0170(moved);
        Assert.Equal(moved, c.Numbers(store.Restore(c.One(store.Batches()), RestoreConflict.KeepBoth), Outcome.Done));
        c.AreBack(All);
        c.FoldersHaveTheirOldDates();
        c.NothingIsLeftInTheHoldingArea();
    }

    // Requirement: HLD-12, HLD-07, HLD-02
    [Fact]
    public void A_new_installation_finds_it_again_as_one_and_refuses_changed_copies()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var result = c.Run(c.Store());
        AllDone(c, result);
        Directory.Delete(c.Index, recursive: true); // what uninstalling does to Cetox's own lists

        var fresh = c.Store();
        Assert.Empty(c.Mine(fresh.Batches()));
        Assert.Equal(All, c.Numbers(c.One(fresh.FindAgain()).Files.Select(f => f.Original)));
        Assert.Empty(c.Mine(fresh.FindAgain())); // found once
        Assert.Equal(All, c.Numbers(c.One(fresh.Batches()).Files.Select(f => f.Original)));
        c.ListsAreSoundFor0170(All);

        int[] changed = [3, Files - 3]; // near both ends of the cleaning, same size
        foreach (var i in changed)
        {
            var held = result!.Files.Single(r => c.Number(r.Path) == i).HeldAt!;
            var bytes = File.ReadAllBytes(held);
            bytes[0] ^= 0xFF;
            File.WriteAllBytes(held, bytes);
        }
        var others = All.Except(changed).ToList();
        var back = fresh.Restore(c.One(fresh.Batches()), RestoreConflict.KeepBoth);
        Assert.Equal(All, c.Numbers(back.Select(r => r.Path)));
        Assert.Equal(others, c.Numbers(back, Outcome.Done));
        Assert.Equal(others, c.InPlace());
        c.AreBack(others);
        Assert.Equal(changed, c.Numbers(c.One(c.Store().Batches()).Files.Select(f => f.Original))); // still held, still one
    }

    /// <summary>An error nobody expected at one file ends the whole cleaning, not only the part it happened in.</summary>
    // Requirement: HLD-12, ACT-03
    [Fact]
    public void After_an_unknown_error_nothing_more_is_moved()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var result = c.Run(c.Store(), afterHold: held => { if (held == 20) throw new PowerCutException(); });
        Assert.Equal(20, All.Except(c.InPlace()).Count());
        Assert.Equal(Files, result!.Files.Count);
        Assert.Equal(Files - 20, result.Count(Outcome.Stopped));
        Assert.Empty(ActionLogFormat.Unfinished(c.Log.ReadAll()));
    }

    // Requirement: HLD-12, HLD-09, ACT-06, LOK-08
    [Fact]
    public void After_a_hard_end_in_the_holding_the_next_start_tells_of_one_cleaning_and_restores_it()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        LargeCleaning.Moment? cut = null;
        Assert.Throws<PowerCutException>(() => c.Run(c.Store(), progress: new Steps(n =>
        {
            if (n != TwoThirds) return;
            cut = new LargeCleaning.Moment(c);
            throw new PowerCutException();
        })));
        cut!.PutBack();
        var left = c.InPlace();
        var moved = All.Except(left).ToList();
        Assert.Equal(TwoThirds, moved.Count);

        var store = c.Store(); // the next start
        var told = Assert.Single(store.Reconcile());
        Assert.Equal((c.Plan.Id, BrokenOffKind.Holding, TwoThirds), (told.Batch, told.Kind, told.Held));
        Assert.Equal(All, c.Numbers(told.Results.Select(r => r.Path))); // every file of the cleaning, once
        Assert.Equal(moved, c.Numbers(told.Results, Outcome.Done));
        Assert.Equal(left, c.Numbers(told.Results, Outcome.Stopped));
        Assert.Contains($"{TwoThirds}", told.Line(Cetox.Core.Texts.English), StringComparison.Ordinal);
        Assert.Empty(c.Store().Reconcile()); // told once
        Assert.Empty(ActionLogFormat.Unfinished(c.Log.ReadAll()));

        store = c.Store();
        Assert.Equal(moved, c.Numbers(c.One(store.Batches()).Files.Select(f => f.Original)));
        c.ListsAreSoundFor0170(moved);
        Assert.Equal(moved, c.Numbers(store.Restore(c.One(store.Batches()), RestoreConflict.KeepBoth), Outcome.Done));
        c.AreBack(All);
        c.FoldersHaveTheirOldDates();
        c.NothingIsLeftInTheHoldingArea();
    }

    // Requirement: HLD-12, HLD-09, ACT-06, LOK-08
    [Fact]
    public void After_a_hard_end_in_the_restore_the_next_start_tells_of_one_restore_and_finishes_it()
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        var store = c.Store();
        AllDone(c, c.Run(store));
        LargeCleaning.Moment? cut = null;
        Assert.Throws<PowerCutException>(() => store.Restore(c.One(store.Batches()), RestoreConflict.KeepBoth, progress: new Steps(n =>
        {
            if (n < TwoThirds) return;
            cut = new LargeCleaning.Moment(c);
            throw new PowerCutException();
        })));
        cut!.PutBack();
        var back = c.InPlace();
        Assert.InRange(back.Count, TwoThirds, TwoThirds + 1);
        var held = All.Except(back).ToList();

        store = c.Store(); // the next start
        var told = Assert.Single(store.Reconcile());
        Assert.Equal((c.Plan.Id, BrokenOffKind.Restore, held.Count), (told.Batch, told.Kind, told.Held));
        Assert.Equal(back, c.Numbers(told.Results, Outcome.Done));
        Assert.Empty(c.Store().Reconcile()); // told once

        store = c.Store();
        Assert.Equal(held, c.Numbers(c.One(store.Batches()).Files.Select(f => f.Original)));
        c.ListsAreSoundFor0170(held);
        Assert.Equal(held, c.Numbers(store.Restore(c.One(store.Batches()), RestoreConflict.KeepBoth), Outcome.Done));
        c.AreBack(All);
        c.FoldersHaveTheirOldDates();
        c.NothingIsLeftInTheHoldingArea();
    }

    // Requirement: HLD-12, HLD-09, ACT-01
    [Theory]
    [InlineData(true)]  // the folder of the lists cannot be made
    [InlineData(false)] // the log takes no line
    public void Without_its_lists_or_its_log_line_nothing_is_moved(bool noIndex)
    {
        if (LargeCleaning.HoldDrive is not { } drive) return;
        var c = Make(drive);
        IActionLog log = noIndex ? c.Log : new NoLog();
        var blocker = Path.Join(Path.GetDirectoryName(c.Index), "a-file");
        File.WriteAllText(blocker, "");
        var store = new HoldingStore(log, noIndex ? Path.Join(blocker, "holding") : c.Index, holdDrives: () => [drive]);
        var calls = 0;
        var result = c.Run(store, beforeHold: _ => calls++, log: log);
        if (noIndex) Assert.Null(result);
        else Assert.True(result is null or { Started: false });
        Assert.Equal(0, calls);
        Assert.Equal(All, c.InPlace());
        c.AreBack(All);
        c.FoldersHaveTheirOldDates();
        Assert.False(c.AnythingHeldOnDisk());
        Assert.Empty(c.Mine(store.Batches()));
    }

    private sealed class NoLog : IActionLog
    {
        public bool Append(string line) => false;
        public IReadOnlyList<string> ReadAll() => [];
    }
}

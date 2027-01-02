using System.Diagnostics;
using Cetox.Core.Actions;
using Cetox.Core.Diagnostics;
using Microsoft.Win32.SafeHandles;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.Windows.Tests;

/// <summary>Temporary (inbox 177): where the time and the memory go. Not for main.</summary>
[Trait("Category", "Large")]
[Collection(LargeHoldingAlone.Name)]
public sealed class ExperimentTests(ITestOutputHelper output)
{
    private void Say(string text) => output.WriteLine("PERF " + text);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileExW(string from, string to, uint flags);

    [Fact]
    public void Times_files_are_measured()
    {
        var hold = LargeCleaning.HoldDrive!;
        var onC = Path.Join(Path.GetTempPath(), "cetox-exp-" + Guid.NewGuid().ToString("N")[..8]);
        var onD = Path.Join(hold + "\\", "cetox-exp-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            foreach (var d in DriveInfo.GetDrives()) Say($"{d.Name} {d.DriveType} {d.DriveFormat} free {d.AvailableFreeSpace >> 30} GB");
            Say($"temp {Path.GetTempPath()[..3]}, hold {hold}, {Environment.ProcessorCount} processors");
            const int n = 1500;
            var data = new byte[200];
            for (var round = 0; round < 2; round++)
                foreach (var (name, root) in new[] { ("C", onC), ("D", onD) })
                {
                    foreach (var (what, flush, flags) in new[] { ("no flush, plain rename", false, 0u), ("flush, plain rename", true, 0u), ("no flush, rename written through", false, 8u), ("both", true, 8u) })
                    {
                        var folder = Path.Join(root, "raw" + round + what.Length);
                        Directory.CreateDirectory(folder);
                        var w = Stopwatch.StartNew();
                        for (var i = 0; i < n; i++)
                        {
                            var p = Path.Join(folder, $"{i}");
                            using (var f = new FileStream(p + ".part", FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16)) { f.Write(data); f.Flush(flush); }
                            Assert.True(MoveFileExW(p + ".part", p, flags));
                        }
                        Say($"without Cetox, {name}: {what}: {w.Elapsed.TotalMilliseconds / n:0.00} ms a file");
                    }
                }
            // Cetox's own move, both ways, with files of the same kind; then several at once.
            var turn = 0;
            foreach (var threads in new[] { 1, 2, 4, 8, 16, 1 })
                foreach (var (name, from, to) in new[] { ("C to D", onC, onD), ("D to C", onD, onC) })
                {
                    var (a, b) = (Path.Join(from, "a" + turn), Path.Join(to, "b" + turn++));
                    for (var i = 0; i < n; i++)
                    {
                        Directory.CreateDirectory(Path.Join(a, $"{i / 10}"));
                        File.WriteAllBytes(Path.Join(a, $"{i / 10}", $"{i}"), data);
                    }
                    var times = threads == 1 ? PartTimes.Start() : null;
                    var w = Stopwatch.StartNew();
                    var bad = 0;
                    void One(int i)
                    {
                        using var source = FileActions.Open(Path.Join(a, $"{i / 10}", $"{i}"), 200, null, read: true, out _, out var facts);
                        if (source is null || FileActions.MoveChecked(source, facts, Path.Join(b, $"{i / 10}", $"{i}"), to[..2]).Kind != ActKind.Done) Interlocked.Increment(ref bad);
                    }
                    if (threads == 1) for (var i = 0; i < n; i++) One(i);
                    else Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, One);
                    Say($"Cetox, {name}, {threads} at once: {w.Elapsed.TotalMilliseconds / n:0.00} ms a file, {bad} failed{(times is null ? "" : "; " + times.Finish())}");
                }
        }
        finally
        {
            foreach (var d in new[] { onC, onD }) if (Directory.Exists(d)) Directory.Delete(d, true);
        }
    }

    /// <summary>300,000 entries without files: what the lists and results alone need.</summary>
    [Fact]
    public void Memory_files_are_weighed()
    {
        const int n = 300_000;
        var drive = LargeCleaning.HoldDrive!;
        var root = Path.Join(Path.GetTempPath(), "cetox-exp-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Join(root, "place"));
        var index = Path.Join(root, "holding");
        var log = new ActionLogFile(Path.Join(root, "log", "actions.log"));
        Directory.CreateDirectory(Path.Join(root, "log"));
        var place = Path.Join(root, "place");
        var ids = new HashSet<string>();
        try
        {
            Weigh("empty test", () => 0);
            var files = Enumerable.Range(0, n).Select(i => new PlannedFile(Path.Join(place, $"{i / 3000:000}-{new string('p', 50)}", $"{i / 10:00000}-{new string('v', 50)}", $"f_{i:000000}.bin"),
                200, DateTime.UtcNow.AddDays(-20), "test", place)).ToList();
            var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.HoldingArea, drive, files, DateTimeOffset.Now, Confirmed: true);
            Say($"the plan is {files.Sum(f => f.Path.Length * 2L + 22) >> 20} MB of paths");
            var store = new HoldingStore(log, index, holdDrives: () => [drive]);
            var held = Weigh("hold (nothing there)", () => store.Run(plan, new ActionRunner(new Pretend(), log, new SafetyGuard([], []))));
            Assert.NotNull(held);
            Say($"done {held.Count(Outcome.Done)}");
            foreach (var f in Directory.GetFiles(index, "*.json")) ids.Add(Path.GetFileNameWithoutExtension(f));
            held = null;
            var shown = Weigh("Batches()", store.Batches);
            Assert.Equal(n, shown.Single(m => m.BatchId == plan.Id).Files.Count);
            var back = Weigh("restore (nothing there)", () => store.Restore(shown.Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth));
            Say($"results {back.Count}, {back.GroupBy(r => r.Outcome).Select(g => g.Key + " " + g.Count()).FirstOrDefault()}");
            GC.KeepAlive(files);
        }
        finally
        {
            foreach (var id in ids) { var f = HoldingStore.BatchFolder(drive, HoldingStore.CurrentSid(), id); if (Directory.Exists(f)) Directory.Delete(f, true); }
            Directory.Delete(root, true);
        }
    }

    private T Weigh<T>(string what, Func<T> work)
    {
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        var before = GC.GetTotalMemory(true) >> 20;
        long Private() { using var p = Process.GetCurrentProcess(); return p.PrivateMemorySize64 >> 20; }
        var start = Private();
        long peak = start, live = before;
        using var done = new ManualResetEventSlim();
        var watcher = new Thread(() => { while (!done.Wait(50)) { peak = Math.Max(peak, Private()); live = Math.Max(live, GC.GetTotalMemory(false) >> 20); } });
        watcher.Start();
        var w = Stopwatch.StartNew();
        var result = work();
        var took = w.Elapsed;
        done.Set();
        watcher.Join();
        var after = GC.GetTotalMemory(true) >> 20;
        Say($"{what}: {took.TotalSeconds:0.0} s; in use before {before} MB, after {after} MB, most managed {live} MB; private before {start} MB, peak {peak} MB");
        GC.KeepAlive(result);
        return result;
    }

    private sealed class Pretend : IFileActions
    {
        private static readonly string Hash = new('A', 64);
        public bool Unchanged(PlannedFile file) => true;
        public bool Gone(PlannedFile file) => false;
        public bool Exists(string path) => true;
        public long? SizeOf(string path) => 200;
        public bool? SameContent(string kept, string other, CancellationToken stop) => true;
        public ActResult Delete(PlannedFile file) => throw new NotSupportedException();
        public ActResult Recycle(PlannedFile file) => throw new NotSupportedException();
        public ActResult Hold(PlannedFile file, string batchId, string drive) => new(ActKind.Done, HeldAt: FileActions.HeldPath(drive, HoldingStore.CurrentSid(), batchId, file.Path), Sha256: Hash.Substring(0));
        public IReadOnlyList<FileResult> RemoveEmptyFolders(string folder, string keptFolder, IReadOnlySet<string> planned) => [];
    }
}

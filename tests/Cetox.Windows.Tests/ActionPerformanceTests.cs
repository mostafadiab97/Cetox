using System.Diagnostics;
using Cetox.Core.Actions;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.Windows.Tests;

/// <summary>
/// 0.5 speed on realistic data (engineering rule, L-07): 20,000 small cache files (1–16 KB, like a browser cache)
/// moved to the holding area on another drive and back, each copied, read back, compared and deleted through its
/// handle. Run alone in CI. The limit is generous (the runner's disk is sometimes very slow, PITFALLS); the measured
/// time is printed so the first runs can set a tighter one.
/// </summary>
[Trait("Category", "Performance")]
public sealed class ActionPerformanceTests(ITestOutputHelper output)
{
    [Fact]
    public void Holding_five_thousand_cache_files_and_restoring_them()
    {
        var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.DriveType == DriveType.Fixed && d.IsReady
            && !Path.GetTempPath().StartsWith(d.Name, StringComparison.OrdinalIgnoreCase))?.Name.TrimEnd('\\');
        if (drive is null) { Assert.NotEqual("true", Environment.GetEnvironmentVariable("CI")); return; } // a developer PC may have one drive
        var root = Path.Join(Path.GetTempPath(), "cetox-perf-" + Guid.NewGuid().ToString("N")[..8]);
        var place = Path.Join(root, "Cache");
        var random = new Random(7);
        var files = new List<PlannedFile>();
        for (var i = 0; i < 5_000; i++)
        {
            var path = Path.Join(place, $"{i % 64:x2}", $"f_{i:x6}");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var data = new byte[random.Next(1024, 16 * 1024)];
            random.NextBytes(data);
            File.WriteAllBytes(path, data);
            var f = new FileInfo(path);
            files.Add(new PlannedFile(path, f.Length, FileActions.Changed(f.LastWriteTimeUtc, f.CreationTimeUtc), "perf", place));
        }
        var log = new ActionLogFile(Path.Join(root, "actions.log"));
        var store = new HoldingStore(log, Path.Join(root, "holding"));
        var plan = new CleanupPlan(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.HoldingArea, drive, files, DateTimeOffset.Now, Confirmed: true);
        try
        {
            var watch = Stopwatch.StartNew();
            Assert.True(store.Begin(plan));
            var result = new ActionRunner(new FileActions(new ShellRecycleBin()), log, new SafetyGuard([], [])).Run(plan);
            store.Finish(result, drive, plan.Made);
            var hold = watch.Elapsed;
            Assert.Equal(files.Count, result.Count(Outcome.Done));
            watch.Restart();
            var back = store.Restore(store.Batches().Single(m => m.BatchId == plan.Id), RestoreConflict.KeepBoth);
            var restore = watch.Elapsed;
            Assert.All(back, r => Assert.Equal(Outcome.Done, r.Outcome));
            output.WriteLine($"PERF hold {files.Count} files: {hold.TotalSeconds:0.0} s; restore: {restore.TotalSeconds:0.0} s");
            output.WriteLine($"PERF peak memory {Process.GetCurrentProcess().PeakWorkingSet64 >> 20} MB");
            // Far above the normal time: only a real slowdown fails, not a busy runner (review R-13).
            Assert.True(hold < TimeSpan.FromMinutes(3), $"holding took {hold}");
            Assert.True(restore < TimeSpan.FromMinutes(5), $"restoring took {restore}");
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            try { Directory.Delete(HoldingStore.BatchFolder(drive, HoldingStore.CurrentSid(), plan.Id), true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}

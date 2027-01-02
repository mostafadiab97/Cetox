using System.Diagnostics;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.Windows.Tests;

/// <summary>
/// HLD-12 at its true size: 300,000 real files in 30,000 folders, paths of about 200 characters, held on the other drive and
/// restored. Takes about an hour on the runner, so it has its own category and is run alone. Times and memory are printed; only
/// the work on lists has a limit, moving files depends on the disk.
/// </summary>
[Trait("Category", "Large")]
[Collection(LargeHoldingAlone.Name)]
public sealed class LargeHoldingPerformanceTests(ITestOutputHelper output)
{
    private const int Files = 300_000, StopAt = 100_000;

    // Requirement: HLD-12, HLD-01, HLD-07
    [Fact]
    public void Three_hundred_thousand_files_are_held_and_shown_as_one() => All(restore: false);

    // Requirement: HLD-12, HLD-02, ACT-04, LOK-08
    [Fact]
    public void Three_hundred_thousand_files_are_restored_also_after_a_Stop() => All(restore: true);

    /// <summary>Two machines share the work: each makes and holds the files, one looks closely at the lists, one restores.</summary>
    private void All(bool restore)
    {
        if (LargeCleaning.HoldDrive is not { } drive) { Assert.NotEqual("true", Environment.GetEnvironmentVariable("CI")); return; } // a developer PC may have one drive
        var watch = Stopwatch.StartNew();
        using var c = new LargeCleaning(drive, Files, 200, i => Path.Join(
            $"{i / 3000:000}-{new string('p', 50)}", $"{i / 10:00000}-{new string('v', 50)}", $"f_{i:000000}.bin"));
        Print("make the files");
        Assert.InRange(c.Paths[0].Length, 160, 240);
        var all = Enumerable.Range(0, Files).ToList();
        var store = c.Store();

        // The look and the review, as the page does them (inbox 166).
        var place = new CleanupLocation("large", CleanupGroup.Developer, CleanupRisk.CheckFirst, ["{Here}"]);
        var tokens = new Dictionary<string, string> { ["Here"] = c.Place };
        watch.Restart();
        Assert.Equal(Files, CleanupMeasurer.Measure(place, tokens, DateTimeOffset.Now).Files);
        Print("look");
        watch.Restart();
        var planned = PlanBuilder.Files([place], tokens, DateTimeOffset.Now);
        Print("list for the review");
        Assert.Equal(Files, planned.Count);
        watch.Restart();
        Assert.Equal(RemoveWay.HoldingArea, WayChooser.Judge(Protection.Drives("C:"), "C:", planned, new Dictionary<string, BinRoom?>()).Preselect.Way);
        var judge = watch.Elapsed;
        output.WriteLine($"PERF judge the ways (at every tick): {judge.TotalMilliseconds:0} ms");

        watch.Restart();
        var steps = new Steps();
        var result = c.Run(store, progress: steps);
        Print("hold");
        Assert.NotNull(result);
        Assert.Equal(c.Plan.Id, result.BatchId);
        Assert.True(all.SequenceEqual(c.Numbers(result.Files, Outcome.Done)), $"held {result.Count(Outcome.Done)} of {Files}");
        Assert.Equal(Files, steps.Seen[^1]);
        Assert.Empty(c.InPlace());
        c.AreHeldTrue(result.Files);

        watch.Restart();
        var batches = store.Batches();
        var list = watch.Elapsed;
        Print("Batches()");
        Assert.True(all.SequenceEqual(c.Numbers(c.One(batches).Files.Select(f => f.Original))), "the one batch does not show every file");
        watch.Restart();
        output.WriteLine($"PERF {c.ListsAreSoundFor0170(all)} lists");
        Print("check the lists as 0.17.0 would");

        if (!restore)
        {
            // A new installation: its own, empty folder for lists.
            watch.Restart();
            var found = new HoldingStore(c.Log, c.Index + "-new", holdDrives: () => [drive]).FindAgain();
            Print("FindAgain()");
            Assert.Equal(Files, c.One(found).Files.Count);
            watch.Restart();
            var log = ActionLogFormat.Summary(Cetox.Core.Texts.English, c.Log.EachWithOlder(), File.Exists);
            Print("show the log");
            Assert.Contains("300,000", log, StringComparison.Ordinal);
            Limits();
            return;
        }

        // Stop after a third of the restore, then the rest.
        watch.Restart();
        using var stop = new CancellationTokenSource();
        var first = store.Restore(c.One(batches), RestoreConflict.KeepBoth, progress: new Steps(n => { if (n >= StopAt) stop.Cancel(); }), stop: stop.Token);
        Print("restore until Stop");
        var back = c.Numbers(first, Outcome.Done);
        Assert.InRange(back.Count, StopAt, StopAt + 1);
        Assert.Equal(Files, first.Count);
        Assert.Equal(Files - back.Count, first.Count(r => r.Outcome == Outcome.Stopped));
        var rest = c.One(store.Batches());
        Assert.Equal(Files - back.Count, rest.Files.Count);

        watch.Restart();
        var second = store.Restore(rest, RestoreConflict.KeepBoth);
        Print("restore the rest");
        Assert.Equal(Files - back.Count, second.Count(r => r.Outcome == Outcome.Done));
        c.AreBack(all);
        c.FoldersHaveTheirOldDates();
        c.NothingIsLeftInTheHoldingArea();
        Limits();

        void Limits()
        {
            Assert.True(judge < TimeSpan.FromSeconds(1), $"judging the ways took {judge}");
            Assert.True(list < TimeSpan.FromSeconds(10), $"Batches() took {list}");
        }

        void Print(string what) => output.WriteLine($"PERF {what}, {Files} files: {watch.Elapsed.TotalSeconds:0.0} s; peak memory so far {Peak()} MB");

        static long Peak() { using var process = Process.GetCurrentProcess(); return process.PeakWorkingSet64 >> 20; }
    }
}

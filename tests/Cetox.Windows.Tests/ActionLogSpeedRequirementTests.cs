using System.Diagnostics;
using System.Globalization;
using Cetox.Core.Actions;
using Xunit;
using Xunit.Abstractions;

namespace Cetox.Windows.Tests;

/// <summary>ACT-10, ACT-01, ACT-09: the action log stays quick when it is large, a line is on the disk before a file is
/// touched, and nothing of the log is lost when it is put aside or Cetox is installed anew. Written from the requirements,
/// before the code (D-079).</summary>
public sealed class ActionLogSpeedRequirementTests(ITestOutputHelper output) : IDisposable
{
    private static readonly DateTimeOffset Day = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-logspeed-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Installed => Path.Join(_root, "Cetox");
    private string Current => Path.Join(Installed, "actions.log");
    private string Copy => Path.Join(_root, "Cetox history", "actions.log");

    /// <summary>A log as a start of Cetox opens it: a new object each time.</summary>
    private ActionLogFile Log(bool background = false, bool copy = true) => new(Current)
    {
        HistoryPath = copy ? Copy : null,
        ReservePath = Path.Join(_root, "reserve.bin"),
        CopyInBackground = background,
    };

    private static string Note(string batch, int size = 1) => ActionLogFormat.Note("found-again", batch, Day, [new string('x', size)]);

    private static List<string> Batches(IReadOnlyList<string> lines) => ActionLogFormat.Parse(lines).Select(l => l.Batch).ToList();

    private static List<string> Names(string prefix, int count) =>
        Enumerable.Range(0, count).Select(i => prefix + i.ToString("000", CultureInfo.InvariantCulture)).ToList();

    /// <summary>Lines of a tenth of a MB, enough to pass the limit.</summary>
    private static List<string> FillPastLimit(ActionLogFile log, string prefix)
    {
        var names = Names(prefix, 11);
        foreach (var n in names) Assert.True(log.Append(Note(n, 100 << 10)));
        Assert.True(new FileInfo(log.Path).Length > ActionLogFile.Limit, "the test's log is past the limit");
        return names;
    }

    private static void WriteLines(string path, IEnumerable<string> lines)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Concat(lines.Select(l => l + "\n")));
    }

    /// <summary>Reads as another program would, while Cetox may still have the file open.</summary>
    private static string OnDisk(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(file);
        return reader.ReadToEnd();
    }

    private static CleanupPlan Plan(params string[] files) => new(CleanupPlan.NewId(DateTimeOffset.Now), RemoveWay.Permanent, null,
        files.Select(f => new FileInfo(f)).Select(f => new PlannedFile(f.FullName, f.Exists ? f.Length : 10,
            f.Exists ? FileActions.Changed(f.LastWriteTimeUtc, f.CreationTimeUtc) : DateTime.UtcNow, "test", f.DirectoryName!)).ToList(),
        DateTimeOffset.Now, Confirmed: true);

    private static string Finished(CleanupPlan plan) => ActionLogFormat.Finished(new BatchResult(plan.Id, plan.Way,
        plan.Files.Select(f => new FileResult(f.Path, f.Size, Outcome.Done)).ToList(), Started: true, LogComplete: true), DateTimeOffset.Now);

    // ---- Size and putting aside ----

    /// <summary>ACT-10: the log is put aside from 1 MB on (20 MB until 0.15.0).</summary>
    [Fact]
    public void ACT_10_the_limit_of_the_log_is_1_MB() => Assert.InRange((long)ActionLogFile.Limit, 1_000_000L, 1L << 20);

    [Fact]
    public void ACT_10_a_small_log_stays_where_it_is_at_a_start()
    {
        Assert.True(Log().Append(Note("a")));
        Log().PutAsideIfLarge();
        Assert.False(File.Exists(Current + ".1"));
        Assert.Equal(["a"], Batches(Log().ReadAll()));
        Assert.Equal(["a"], Batches(Log().ReadWithOlder()));
    }

    [Fact]
    public void ACT_10_a_start_without_a_log_has_nothing_to_put_aside()
    {
        Log().PutAsideIfLarge();
        Assert.Empty(Log().ReadWithOlder());
        Assert.True(Log().Append(Note("a")));
        Assert.Equal(["a"], Batches(Log().ReadWithOlder()));
    }

    /// <summary>ACT-10, ACT-09: a large log becomes an older file, a new one begins, and every line can still be read, the
    /// oldest first.</summary>
    [Fact]
    public void ACT_10_a_large_log_is_put_aside_at_a_start_and_stays_readable()
    {
        var old = FillPastLimit(Log(), "a");
        Log().PutAsideIfLarge();
        Assert.True(File.Exists(Current + ".1"));
        Assert.Empty(Log().ReadAll());
        Assert.True(Log().Append(Note("new")));
        Assert.Equal(["new"], Batches(Log().ReadAll()));
        Assert.Equal([.. old, "new"], Batches(Log().ReadWithOlder()));
    }

    /// <summary>ACT-09: the lines that were put aside are not brought back a second time by the start-up check.</summary>
    [Fact]
    public void ACT_09_more_starts_neither_double_nor_lose_a_line()
    {
        var all = FillPastLimit(Log(), "a");
        for (var start = 0; start < 3; start++)
        {
            var log = Log();
            log.KeepHistory();
            log.PutAsideIfLarge();
            Assert.Equal(all, Batches(Log().ReadWithOlder()));
            all.Add("start" + start);
            Assert.True(log.Append(Note(all[^1])));
        }
        Assert.Equal(all, Batches(Log().ReadWithOlder()));
        Assert.False(File.Exists(Current + ".2"), "put aside once only");
    }

    /// <summary>NEV-09, ACT-10: a cleaning that was cut off is worked out from the log at the next start, so it stays there.</summary>
    [Fact]
    public void ACT_10_an_unfinished_cleaning_is_never_put_aside()
    {
        var plan = Plan(Path.Join(_root, "gone.tmp"));
        Assert.True(Log().Append(ActionLogFormat.Started(plan, DateTimeOffset.Now)));
        var later = FillPastLimit(Log(), "a");
        Log().PutAsideIfLarge();
        Assert.False(File.Exists(Current + ".1"));
        Assert.Contains(ActionLogFormat.Unfinished(Log().ReadAll()), l => l.Batch == plan.Id);
        Assert.Equal(later, Batches(Log().ReadAll()).Where(b => b != plan.Id));

        Assert.True(Log().Append(Finished(plan)));
        Log().PutAsideIfLarge();
        Assert.True(File.Exists(Current + ".1"), "finished: now it can go aside");
        Assert.Empty(Log().ReadAll());
    }

    /// <summary>NEV-09: the same for a restore and a removal from the holding area.</summary>
    [Theory]
    [InlineData("restore-started")]
    [InlineData("remove-started")]
    public void ACT_10_an_unfinished_restore_or_removal_is_never_put_aside(string kind)
    {
        Assert.True(Log().Append(ActionLogFormat.Note(kind, "cut-off", DateTimeOffset.Now, [Path.Join(_root, "gone.tmp")])));
        FillPastLimit(Log(), "a");
        Assert.NotEmpty(ActionLogFormat.UnfinishedNotes(Log().ReadAll(), kind));
        Log().PutAsideIfLarge();
        Assert.False(File.Exists(Current + ".1"));
        Assert.NotEmpty(ActionLogFormat.UnfinishedNotes(Log().ReadAll(), kind));
    }

    /// <summary>ACT-09: a log another program holds cannot be moved; the start goes on and no line is lost.</summary>
    [Fact]
    public void ACT_09_a_large_log_that_is_held_open_loses_nothing()
    {
        var all = FillPastLimit(Log(), "a");
        using (new FileStream(Current, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) // may be written, not moved
            Log().PutAsideIfLarge();
        Assert.True(Log().Append(Note("after")));
        Assert.Equal([.. all, "after"], Batches(Log().ReadWithOlder()));
    }

    // ---- Numbers of the older files, and how long they are kept ----

    /// <summary>ACT-09: a higher number is newer, and a number is not used again when an older file is gone.</summary>
    [Fact]
    public void ACT_09_older_files_get_the_next_number_and_none_is_used_twice()
    {
        var first = FillPastLimit(Log(), "a");
        Log().PutAsideIfLarge();
        var second = FillPastLimit(Log(), "b");
        Log().PutAsideIfLarge();
        Assert.Equal(first, Batches(File.ReadAllLines(Current + ".1")));
        Assert.Equal(second, Batches(File.ReadAllLines(Current + ".2")));

        File.Delete(Current + ".1");
        File.Delete(Copy + ".1");
        var third = FillPastLimit(Log(), "c");
        Log().PutAsideIfLarge();
        Assert.False(File.Exists(Current + ".1"), "1 was used before");
        Assert.Equal(second, Batches(File.ReadAllLines(Current + ".2")));
        Assert.Equal(third, Batches(File.ReadAllLines(Current + ".3")));
        Assert.Equal([.. second, .. third], Batches(Log().ReadWithOlder()));
    }

    /// <summary>ACT-09: at least 20 MB of older lines stay, the newest ones, without a gap and in order (also past the
    /// ninth file, where "10" sorts before "2" as text), here and after an uninstall and new install.</summary>
    [Fact]
    public void ACT_09_at_least_20_MB_of_older_lines_are_kept_in_order()
    {
        var written = new List<string>();
        for (var file = 0; file < 25; file++)
        {
            written.AddRange(FillPastLimit(Log(), $"f{file:00}-"));
            Log().PutAsideIfLarge();
        }
        Assert.Empty(Log().ReadAll()); // everything is in older files now
        void Kept(string when)
        {
            var lines = Log().ReadWithOlder();
            Assert.True(lines.Sum(l => (long)l.Length) >= 20_000_000, $"{when}: only {lines.Sum(l => (long)l.Length):N0} characters are left");
            Assert.Equal(written.TakeLast(lines.Count), Batches(lines));
        }
        Kept("after 25 files");
        Directory.Delete(Installed, recursive: true); // what the uninstaller does
        Log().KeepHistory();
        Kept("after a new install");
    }

    /// <summary>ACT-09: a log of nearly 20 MB written by 0.15.0, with its older file, is taken over whole.</summary>
    [Fact]
    public void ACT_09_the_large_log_of_an_earlier_version_is_kept_whole()
    {
        var older = Names("older", 5);
        var large = Names("large", 180);
        foreach (var path in new[] { Current, Copy })
        {
            WriteLines(path + ".1", older.Select(n => Note(n, 100 << 10)));
            WriteLines(path, large.Select(n => Note(n, 100 << 10)));
        }
        var log = Log();
        log.KeepHistory();
        log.PutAsideIfLarge();
        Assert.True(new FileInfo(Current + ".2").Length > 18_000_000);
        Assert.Equal(older, Batches(File.ReadAllLines(Current + ".1")));
        Assert.True(log.Append(Note("new")));
        Assert.Equal(["new"], Batches(Log().ReadAll()));
        Assert.Equal([.. older, .. large, "new"], Batches(Log().ReadWithOlder()));

        Directory.Delete(Installed, recursive: true);
        Log().KeepHistory();
        Assert.Equal([.. older, .. large, "new"], Batches(Log().ReadWithOlder()));
    }

    // ---- Uninstall and new install ----

    /// <summary>ACT-09: after an uninstall the older files come back too, and the next one gets a new number.</summary>
    [Fact]
    public void ACT_09_older_files_come_back_after_an_uninstall()
    {
        var all = FillPastLimit(Log(), "a");
        Log().PutAsideIfLarge();
        all.AddRange(FillPastLimit(Log(), "b"));
        Log().PutAsideIfLarge();
        Assert.True(Log().Append(Note("c")));
        all.Add("c");

        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(all, Batches(Log().ReadWithOlder()));

        all.AddRange(FillPastLimit(Log(), "d"));
        Log().PutAsideIfLarge();
        Assert.Equal(all, Batches(Log().ReadWithOlder()));
        Directory.Delete(Installed, recursive: true);
        Log().KeepHistory();
        Assert.Equal(all, Batches(Log().ReadWithOlder()));
    }

    // ---- The second copy in the background ----

    /// <summary>ACT-09: the copy made in the background holds every line, in order, once it is waited for.</summary>
    [Fact]
    public void ACT_09_the_copy_made_in_the_background_brings_everything_back()
    {
        var log = Log(background: true);
        var all = Names("n", 60);
        foreach (var n in all) Assert.True(log.Append(Note(n, 1000)));
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(60)));
        Assert.Equal(all, Batches(File.ReadAllLines(Copy)));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(all, Batches(Log().ReadWithOlder()));
    }

    /// <summary>ACT-09: putting the log aside while a copy is still under way loses and doubles nothing in the copy.</summary>
    [Fact]
    public void ACT_09_putting_aside_right_after_a_write_keeps_the_background_copy_whole()
    {
        var log = Log(background: true);
        var all = FillPastLimit(log, "a");
        log.PutAsideIfLarge(); // not waited for the copy first
        Assert.True(log.Append(Note("b")));
        all.Add("b");
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(60)));
        Assert.Equal(all, Batches(Log().ReadWithOlder()));
        Directory.Delete(Installed, recursive: true);
        Log().KeepHistory();
        Assert.Equal(all, Batches(Log().ReadWithOlder()));
    }

    /// <summary>ACT-10, ACT-01, NEV-06: another program (a scanner, a backup) holds the copy the whole time. Each line is on
    /// the disk when Append returns, nobody waits for the copy, and "the copy is up to date" is not said while it is not.
    /// The next write makes up for the missed lines.</summary>
    [Fact]
    public void ACT_10_a_held_copy_delays_no_line_and_is_made_up_for_later()
    {
        var log = Log(background: true);
        Assert.True(log.Append(Note("first")));
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(60)));
        var held = Names("held", 10);
        using (new FileStream(Copy, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var watch = Stopwatch.StartNew();
            foreach (var n in held)
            {
                Assert.True(log.Append(Note(n)));
                Assert.Contains(n, OnDisk(Current), StringComparison.Ordinal);
            }
            output.WriteLine($"10 lines with the copy held: {watch.ElapsedMilliseconds} ms");
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"ten lines took {watch.Elapsed}");
            Assert.False(log.WaitForCopy(TimeSpan.FromSeconds(1)), "the copy cannot be up to date");
        }
        Assert.True(log.Append(Note("last")));
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(60)));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(["first", .. held, "last"], Batches(Log().ReadWithOlder()));
    }

    /// <summary>Looks at the disk at the moment the log says that the first line is written.</summary>
    private sealed class Watched(ActionLogFile log, Action afterFirst) : IActionLog
    {
        private bool _seen;

        public bool Append(string line)
        {
            var ok = log.Append(line);
            if (!_seen) { _seen = true; afterFirst(); }
            return ok;
        }

        public IReadOnlyList<string> ReadAll() => log.ReadAll();
    }

    /// <summary>ACT-01: with the copy in the background too, the whole list is on the disk while every file is still there.</summary>
    [Fact]
    public void ACT_01_the_list_is_on_the_disk_before_the_first_file_goes()
    {
        var place = Directory.CreateDirectory(Path.Join(_root, "cache")).FullName;
        var files = Names("file", 5).Select(n => Path.Join(place, n + ".tmp")).ToArray();
        foreach (var f in files) File.WriteAllBytes(f, new byte[100]);
        var plan = Plan(files);
        var looked = false;
        var log = Log(background: true);
        var watched = new Watched(log, () =>
        {
            looked = true;
            Assert.All(files, f => Assert.True(File.Exists(f), f));
            var started = Assert.Single(ActionLogFormat.Unfinished(OnDisk(Current).Split('\n', StringSplitOptions.RemoveEmptyEntries)));
            Assert.Equal(plan.Id, started.Batch);
            Assert.Equal(files, (started.Files ?? []).Select(f => f.Path));
        });
        var result = new ActionRunner(new FileActions(new ShellRecycleBin()), watched, new SafetyGuard([], [])).Run(plan);
        Assert.True(looked);
        Assert.Equal(files.Length, result.Count(Outcome.Done));
        Assert.All(files, f => Assert.False(File.Exists(f), f));
        Assert.Empty(ActionLogFormat.Unfinished(log.ReadAll()));
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(60)));
    }

    // ---- Time ----

    /// <summary>ACT-10: writing a line takes as long in a log of 60 MB (with a cut-off cleaning in it, so it cannot be put
    /// aside) as in an empty one. Compared with the same machine's own time, and with much room: reading 60 MB again for
    /// each of the lines would take many times longer.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Category", "Performance")]
    public void ACT_10_the_size_of_the_log_does_not_matter(bool withCopy)
    {
        const int lines = 60;
        TimeSpan Time()
        {
            var watch = Stopwatch.StartNew();
            // Without the copy, each line comes from a new start; with it, one Cetox writes them all.
            var log = Log(background: withCopy, copy: withCopy);
            for (var i = 0; i < lines; i++)
                Assert.True((withCopy ? log : Log(copy: false)).Append(Note("t" + i)));
            var took = watch.Elapsed;
            if (withCopy) Assert.True(log.WaitForCopy(TimeSpan.FromMinutes(2)));
            return took;
        }
        var empty = Time();
        var filler = Note("filler", 1 << 20);
        List<string> large = [ActionLogFormat.Started(Plan(Path.Join(_root, "gone.tmp")), DateTimeOffset.Now), .. Enumerable.Repeat(filler, 60)];
        WriteLines(Current, large);
        if (withCopy) WriteLines(Copy, large);
        var full = Time();
        output.WriteLine($"PERF {lines} log lines, copy {withCopy}: empty log {empty.TotalMilliseconds:0} ms, 60 MB {full.TotalMilliseconds:0} ms");
        Assert.True(full < empty * 3 + TimeSpan.FromSeconds(2), $"60 MB: {full}, empty: {empty}");
    }
}

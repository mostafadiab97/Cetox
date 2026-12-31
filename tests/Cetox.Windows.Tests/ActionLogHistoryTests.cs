using Cetox.Core.Actions;
using Cetox.Windows;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>Inbox 71: uninstalling empties Cetox's folder; the action log comes back from its second copy.</summary>
public sealed class ActionLogHistoryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-history-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Installed => Path.Join(_root, "Cetox");
    private ActionLogFile Log(bool copy = true) => new(Path.Join(Installed, "actions.log"))
    {
        HistoryPath = copy ? Path.Join(_root, "Cetox history", "actions.log") : null,
        ReservePath = Path.Join(_root, "reserve.bin"),
    };

    private static string Note(string batch) => ActionLogFormat.Note("found-again", batch, new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero), ["x"]);

    private static List<string> Batches(ActionLogFile log) => ActionLogFormat.Parse(log.ReadAll()).Select(l => l.Batch).ToList();

    // Requirement: ACT-09
    [Fact]
    public void The_log_comes_back_after_an_uninstall_and_goes_on()
    {
        var log = Log();
        Assert.True(log.Append(Note("a")));
        Assert.True(log.Append(Note("b")));
        Directory.Delete(Installed, recursive: true); // what the uninstaller does
        var again = Log();
        Assert.True(again.KeepHistory());
        Assert.Equal(["a", "b"], Batches(again));
        Assert.True(again.Append(Note("c")));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(["a", "b", "c"], Batches(Log()));
    }

    [Fact]
    public void A_log_from_an_older_Cetox_is_copied_at_the_first_start_and_nothing_comes_twice()
    {
        Assert.True(Log(copy: false).Append(Note("a"))); // 0.12.0: no copy
        Assert.False(Log().KeepHistory());
        Assert.False(Log().KeepHistory());
        Assert.Equal(["a"], Batches(Log()));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(["a"], Batches(Log()));
    }

    [Fact]
    public void Lines_written_without_the_copy_are_joined_after_the_earlier_ones()
    {
        Assert.True(Log().Append(Note("a")));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().Append(Note("b"))); // written before the start-up check: the copy is left alone
        Assert.True(Log().KeepHistory());
        Assert.Equal(["a", "b"], Batches(Log()));
        Assert.False(Log().KeepHistory());
    }

    /// <summary>A line the copy missed (a scanner held the file) is made up for with the next one, so "started" never
    /// comes back without its "finished".</summary>
    [Fact]
    public void A_missed_line_is_made_up_for_at_the_next_write()
    {
        var log = Log();
        Assert.True(log.Append(Note("a")));
        using (new FileStream(log.HistoryPath!, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.True(log.Append(Note("b")));
        Assert.True(log.Append(Note("c")));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(["a", "b", "c"], Batches(Log()));
    }

    [Fact]
    public void A_very_long_history_comes_back_too()
    {
        var line = ActionLogFormat.Note("found-again", "big", DateTimeOffset.UnixEpoch, [new string('x', 1 << 20)]) + "\n";
        Directory.CreateDirectory(Path.Join(_root, "Cetox history"));
        using (var w = new StreamWriter(Path.Join(_root, "Cetox history", "actions.log")))
        {
            w.Write(Note("first") + "\n");
            for (var i = 0; i < 24; i++) w.Write(line.Replace("big", "big" + i, StringComparison.Ordinal)); // past the 20 MB of one log
        }
        Assert.True(Log().KeepHistory());
        Assert.Equal(25, Batches(Log()).Count);
    }

    /// <summary>Second review: a line cut off by a power loss costs only itself, not the next line too.</summary>
    [Fact]
    public void A_cut_off_line_does_not_swallow_the_next_one()
    {
        var log = Log();
        Assert.True(log.Append(Note("a")));
        File.AppendAllText(log.Path, Note("cut")[..20]);
        Assert.True(log.Append(Note("b")));
        Assert.Equal(["a", "b"], Batches(log));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().KeepHistory());
        Assert.Equal(["a", "b"], Batches(Log()));
    }

    [Fact]
    public void A_copy_that_is_not_a_log_brings_nothing_back_and_a_blocked_copy_never_stops_an_action()
    {
        Directory.CreateDirectory(Path.Join(_root, "Cetox history"));
        File.WriteAllText(Path.Join(_root, "Cetox history", "actions.log"), "not a log\nnor this\n");
        Assert.False(Log().KeepHistory());
        Assert.Empty(Log().ReadAll());
        var blocker = Path.Join(_root, "a file");
        File.WriteAllText(blocker, "x");
        var blocked = new ActionLogFile(Path.Join(Installed, "actions.log")) { HistoryPath = Path.Join(blocker, "actions.log"), ReservePath = Path.Join(_root, "reserve.bin") };
        Assert.True(blocked.Append(Note("a")));
        Assert.False(blocked.KeepHistory());
        Assert.Equal(["a"], Batches(blocked));
    }

    private static string Large(string batch) => ActionLogFormat.Note("found-again", batch, DateTimeOffset.UnixEpoch, [new string('x', (int)ActionLogFile.Limit + 1000)]);

    /// <summary>ACT-09, second review of 0.16.0: older files come back too when a line was written before the check at the start.</summary>
    [Fact]
    public void ACT_09_older_files_come_back_when_a_line_was_written_before_the_check()
    {
        var log = Log();
        Assert.True(log.Append(Large("old")));
        Log().PutAsideIfLarge();
        Assert.True(File.Exists(log.Path + ".1"));
        Assert.True(Log().Append(Note("a")));
        Directory.Delete(Installed, recursive: true);
        Assert.True(Log().Append(Note("b")));
        Log().KeepHistory();
        Assert.Equal(["old", "a", "b"], ActionLogFormat.Parse(Log().ReadWithOlder()).Select(l => l.Batch));
    }

    /// <summary>ACT-10, second review of 0.16.0: after the last line of a large batch the log is put aside beside the work.</summary>
    [Fact]
    public void ACT_10_a_large_batch_is_put_aside_beside_the_work_once_it_ended()
    {
        var log = new ActionLogFile(Path.Join(Installed, "actions.log"))
        {
            HistoryPath = Path.Join(_root, "Cetox history", "actions.log"), ReservePath = Path.Join(_root, "reserve.bin"), CopyInBackground = true,
        };
        Assert.True(log.Append(ActionLogFormat.Note("restore-started", "r", DateTimeOffset.UnixEpoch, [new string('x', (int)ActionLogFile.Limit + 1000)])));
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(30)));
        Assert.False(File.Exists(log.Path + ".1")); // not ended: the next start needs it
        Assert.True(log.Append(ActionLogFormat.Note("reconciled", "r", DateTimeOffset.UnixEpoch, [])));
        Assert.True(log.WaitForCopy(TimeSpan.FromSeconds(30)));
        Assert.True(File.Exists(log.Path + ".1"));
        Assert.True(File.Exists(log.HistoryPath + ".1"));
        Assert.Equal(2, ActionLogFormat.Parse(log.ReadWithOlder()).Count);
    }
}

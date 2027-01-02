using Cetox.Core.Overview;
using Cetox.Core.Reports;
using Cetox.Core.Space;
using Cetox.Core.Watch;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class SpaceHistoryClockTests
{
    /// <summary>Review R-14: the PC's clock was wrong once. A day later than today is dropped at the next note, so it cannot
    /// distort "dropped in 7 days"; today and the days before stay.</summary>
    // Requirement: SPC-03
    [Fact]
    public void A_day_in_the_future_is_dropped_at_the_next_note()
    {
        var now = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 31, 12, 0, 0)));
        var history = new Cetox.Core.Watch.SpaceHistory();
        history.Record([new DriveFacts("C:", 1000, 500)], now.AddDays(-1));
        history.Record([new DriveFacts("C:", 1000, 100)], now.AddDays(30));
        history.Record([new DriveFacts("C:", 1000, 400)], now);
        Assert.Equal([500L, 400L], history.Points.OrderBy(p => p.Day).Select(p => p.Free));
    }

    /// <summary>A clock that ran years ahead for a day (an empty battery on the board) must not make the days before look too
    /// old to keep, neither for free space nor for memory.</summary>
    // Requirement: SPC-03, HWA-01
    [Fact]
    public void A_clock_years_ahead_does_not_cost_the_history()
    {
        var now = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 31, 12, 0, 0)));
        var history = new Cetox.Core.Watch.SpaceHistory();
        var memory = new Cetox.Core.Reports.MemoryFacts(16L << 30, 8L << 30);
        for (var d = 10; d > 0; d--)
        {
            history.Record([new DriveFacts("C:", 1000, 500 + d)], now.AddDays(-d));
            history.RecordMemory(memory, now.AddDays(-d));
        }
        history.Record([new DriveFacts("C:", 1000, 1)], now.AddYears(5));
        history.RecordMemory(memory, now.AddYears(5));
        history.Record([new DriveFacts("C:", 1000, 400)], now);
        history.RecordMemory(memory, now);
        Assert.Equal(11, history.Points.Count);
        Assert.Equal(11, history.Memory.Count);
        Assert.All(history.Points, p => Assert.True(p.Day.Year < 2030));
        Assert.All(history.Memory, m => Assert.True(m.Day.Year < 2030));
    }

    /// <summary>It still does not grow without end: the newest days of each drive stay.</summary>
    [Fact]
    public void The_history_keeps_a_limited_number_of_days_of_each_drive()
    {
        var history = new Cetox.Core.Watch.SpaceHistory();
        var start = new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero);
        for (var d = 0; d < Cetox.Core.Watch.SpaceHistory.DaysKept + 50; d++)
            history.Record([new DriveFacts("C:", 1000, 500), new DriveFacts("D:", 1000, 500)], start.AddDays(d));
        foreach (var drive in history.Points.GroupBy(p => p.Drive))
        {
            Assert.Equal(Cetox.Core.Watch.SpaceHistory.DaysKept, drive.Count());
            Assert.Equal(DateOnly.FromDateTime(start.AddDays(50).LocalDateTime), drive.Min(p => p.Day));
        }
    }
}

public sealed class WatchTests : IDisposable
{
    private static readonly TextSet T = Texts.English;
    private const long Gb = 1L << 30;
    private readonly string _root = Directory.CreateTempSubdirectory("cetox-watch-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static DateTimeOffset Day(int d) => new(2026, 12, d, 10, 0, 0, TimeSpan.FromHours(2));

    // Requirement: SPC-03
    [Fact]
    public void One_reading_per_drive_per_day_and_old_days_stay_until_newer_ones_need_the_room()
    {
        var h = new SpaceHistory();
        h.Record([new DriveFacts("C:", 100 * Gb, 30 * Gb)], Day(1));
        h.Record([new DriveFacts("C:", 100 * Gb, 29 * Gb)], Day(1).AddHours(5));
        h.Record([new DriveFacts("C:", 100 * Gb, 28 * Gb)], Day(2));
        Assert.Equal(2, h.Points.Count);
        Assert.Equal(29 * Gb, h.Points[0].Free);
        h.Record([new DriveFacts("C:", 100 * Gb, 28 * Gb)], Day(2).AddDays(SpaceHistory.DaysKept + 2));
        Assert.Equal(3, h.Points.Count); // by number, not by age: a clock years ahead must not cost the history
    }

    [Fact]
    public void A_fast_drop_is_an_early_warning_before_the_drive_is_low()
    {
        var h = new SpaceHistory();
        h.Record([new DriveFacts("C:", 200 * Gb, 60 * Gb)], Day(1));
        h.Record([new DriveFacts("C:", 200 * Gb, 52 * Gb)], Day(8));
        Assert.Equal(8 * Gb, h.Dropped("C:", Day(8)));
        var f = Findings.Build(T, [new DriveFacts("C:", 200 * Gb, 52 * Gb)], null, history: h, now: Day(8));
        var card = Assert.Single(f);
        Assert.Equal(FindingLevel.Attention, card.Level);
        Assert.StartsWith("C: lost 8.0 GB", card.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void The_users_warning_level_decides_what_is_low()
    {
        var drives = new[] { new DriveFacts("C:", 100 * Gb, 14 * Gb) };
        Assert.Empty(Findings.Build(T, drives, null, warnPercent: 10));
        var card = Assert.Single(Findings.Build(T, drives, null, warnPercent: 15));
        Assert.Contains("15%", card.Detail, StringComparison.Ordinal);
    }

    private SpaceScanResult Scan() => SpaceScanner.Scan(_root);

    private void Make(string relative, long bytes)
    {
        var path = Path.Join(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var f = new FileStream(path, FileMode.Create);
        f.SetLength(bytes); // sparse is fine: sizes are what count
    }

    // Requirement: SPC-03
    [Fact]
    public void What_grew_points_at_the_folder_that_really_grew()
    {
        Make(@"Users\me\Downloads\a.bin", 60L << 20);
        Make(@"Users\me\Videos\v.bin", 200L << 20);
        var h = new SpaceHistory();
        h.Record(Scan());
        Make(@"Users\me\Downloads\b.bin", 400L << 20);
        h.Record(Scan());
        var pair = h.LastTwo(_root);
        Assert.NotNull(pair);
        var grew = SpaceHistory.Grew(pair!.Value.Before, pair.Value.After);
        Assert.Equal(@"Users\me\Downloads", Assert.Single(grew).Path); // not "Users" or "Users\me"
        Assert.Equal(400L << 20, grew[0].Delta);
    }

    // Requirement: SPC-03
    [Fact]
    public void A_folder_new_since_a_scan_of_an_older_version_grew_at_least_from_its_limit()
    {
        var before = new ScanSnapshot("C:\\", DateTimeOffset.Now.AddDays(-1), new() { ["A"] = 500L << 20 });
        var after = new ScanSnapshot("C:\\", DateTimeOffset.Now, new() { ["A"] = 500L << 20, ["B"] = 160L << 20 });
        var g = Assert.Single(SpaceHistory.Grew(before, after));
        Assert.Equal((160L - 50, true), (g.Delta >> 20, g.AtLeast)); // 50 MB: the limit up to 0.17.0
    }

    /// <summary>Only the last two scans are compared: the small folders of the others go, so the file stays small.</summary>
    // Requirement: SPC-03
    [Fact]
    public void Small_folders_are_kept_of_the_last_two_scans_only()
    {
        Make("Small/a.bin", 5L << 20);
        Make("Big/a.bin", 60L << 20);
        var h = new SpaceHistory();
        for (var i = 0; i < 4; i++) h.Record(Scan());
        Assert.Equal([1, 1, 2, 2], h.Scans.OrderBy(s => s.Time).Select(s => s.Folders.Count));
        Assert.Equal([50, 50, 1, 1], h.Scans.OrderBy(s => s.Time).Select(s => (int)(s.Min >> 20)));
    }

    [Fact]
    public void A_stopped_scan_is_not_kept()
    {
        var h = new SpaceHistory();
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        Make(@"x\a.bin", 10);
        h.Record(SpaceScanner.Scan(_root, null, stop.Token));
        Assert.Empty(h.Scans);
    }
}

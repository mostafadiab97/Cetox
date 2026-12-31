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
    public void One_reading_per_drive_per_day_and_old_days_dropped()
    {
        var h = new SpaceHistory();
        h.Record([new DriveFacts("C:", 100 * Gb, 30 * Gb)], Day(1));
        h.Record([new DriveFacts("C:", 100 * Gb, 29 * Gb)], Day(1).AddHours(5));
        h.Record([new DriveFacts("C:", 100 * Gb, 28 * Gb)], Day(2));
        Assert.Equal(2, h.Points.Count);
        Assert.Equal(29 * Gb, h.Points[0].Free);
        h.Record([new DriveFacts("C:", 100 * Gb, 28 * Gb)], Day(2).AddDays(SpaceHistory.DaysKept + 2));
        Assert.Single(h.Points);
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

    [Fact]
    public void A_folder_new_in_the_snapshot_grows_from_the_snapshot_limit_not_from_zero()
    {
        var before = new ScanSnapshot("C:\\", DateTimeOffset.Now.AddDays(-1), new() { ["A"] = 500L << 20 });
        var after = new ScanSnapshot("C:\\", DateTimeOffset.Now, new() { ["A"] = 500L << 20, ["B"] = 160L << 20 });
        var g = Assert.Single(SpaceHistory.Grew(before, after));
        Assert.Equal(160L - 50, g.Delta >> 20);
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

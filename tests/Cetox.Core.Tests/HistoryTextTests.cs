using Cetox.Core.Watch;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The 0.3.1 "Today" line under the free-space chart (review 0.4, finding 4: the fix had no test).</summary>
public sealed class HistoryTextTests
{
    private static readonly TextSet T = Texts.English;
    private static readonly DateOnly Today = new(2026, 12, 12);
    private const long Gb = 1L << 30;

    [Fact]
    public void Today_line_shows_the_newest_free_space_of_today()
    {
        var days = new List<DrivePoint> { new(Today.AddDays(-1), "C:", 40 * Gb, 100 * Gb), new(Today, "C:", 30 * Gb, 100 * Gb) };
        var line = HistoryText.Summary(T, days, Today);
        Assert.Equal(T.HistoryToday(SizeFormat.Bytes(30 * Gb)), line);
    }

    [Fact]
    public void No_today_line_when_Cetox_has_not_noted_today()
    {
        var days = new List<DrivePoint> { new(Today.AddDays(-2), "C:", 40 * Gb, 100 * Gb), new(Today.AddDays(-1), "C:", 35 * Gb, 100 * Gb) };
        Assert.Equal("", HistoryText.Summary(T, days, Today));
    }

    [Fact]
    public void With_one_day_the_line_also_says_the_chart_fills_from_the_second_day()
    {
        var days = new List<DrivePoint> { new(Today, "C:", 30 * Gb, 100 * Gb) };
        var line = HistoryText.Summary(T, days, Today);
        Assert.StartsWith(T.HistoryToday(SizeFormat.Bytes(30 * Gb)), line, StringComparison.Ordinal);
        Assert.EndsWith(T.HistoryEmpty, line, StringComparison.Ordinal);
    }

    [Fact]
    public void With_no_days_only_the_note() => Assert.Equal(T.HistoryEmpty, HistoryText.Summary(T, [], Today));
}

using System.Text.RegularExpressions;
using Cetox.Core.Hardware;
using Cetox.Core.Reports;
using Cetox.Core.Status;
using Cetox.Core.Watch;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>HWA-01 to HWA-04: honest advice about memory and drives. Written from the requirement, before the code (D-079).
/// The words are checked for their sense only.</summary>
public sealed class HardwareAdviceRequirementTests
{
    private const long Gb = 1L << 30;

    /// <summary>17 of these 20 are exactly the 85 % at which a day is tight.</summary>
    private const long Total = 20_000_000_000, ExactlyTight = 17_000_000_000, Tight = 18_500_000_000, Relaxed = 9_000_000_000;

    private static readonly DateOnly Today = new(2026, 12, 31);
    private static readonly MemoryFacts Now = new(Total, 8_000_000_000);

    private static MemoryDay Day(int daysAgo, long used, long total = Total, int measurements = 4) => new(Today.AddDays(-daysAgo), total, measurements, used);

    private static IEnumerable<MemoryDay> Days(int from, int count, long used, long total = Total) =>
        Enumerable.Range(from, count).Select(d => Day(d, used, total));

    private static Advice Memory(IEnumerable<MemoryDay> days, MemoryFacts? now) => HardwareAdvisor.Memory(Texts.English, days.ToList(), now, Today);

    private static AdviceKind Kind(IEnumerable<MemoryDay> days) => Memory(days, Now).Kind;

    private static string Words(Advice a) => a.Title + "\n" + a.Text;

    private static void HasNumber(int number, string text) => Assert.Matches($@"(?<![\d.,]){number}(?!\d|[.,]\d)", text);

    /// <summary>HWA-04, D-003, NFR-09: something is said; no maker, no shop, no price, no link, no alarm, no blame.</summary>
    private static void IsHonest(Advice a)
    {
        Assert.False(string.IsNullOrWhiteSpace(a.Title), "has a title");
        Assert.False(string.IsNullOrWhiteSpace(a.Text), "has a reason");
        Assert.DoesNotMatch(new Regex(@"\b(Samsung|Crucial|Micron|Kingston|Corsair|Western Digital|WD|Seagate|SanDisk|Toshiba|Kioxia|Hynix|Intel|AMD|"
            + @"Amazon|eBay|Newegg|Best Buy|MediaMarkt|Alibaba|AliExpress)\b|https?:|www\.|[€$£]", RegexOptions.IgnoreCase), Words(a));
        Assert.DoesNotMatch(new Regex(@"!|danger|disaster|catastroph|panic|act now|hurry|your fault|you should have|outdated|buy now",
            RegexOptions.IgnoreCase), Words(a));
    }

    // ---- Memory: how many days ----

    /// <summary>HWA-02: until five different days are measured there is no advice, however full the memory was.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void HWA_02_too_few_days_is_not_enough_measured_yet(int days)
    {
        foreach (var used in new[] { Tight, Relaxed })
        {
            var a = Memory(Days(0, days, used), Now);
            Assert.Equal(AdviceKind.NotEnoughMeasured, a.Kind);
            Assert.Matches("(?i)not enough", Words(a));
            Assert.Matches("(?i)measured", Words(a));
            IsHonest(a);
        }
    }

    /// <summary>HWA-01: the fifth day is enough.</summary>
    [Fact]
    public void HWA_01_five_days_are_enough()
    {
        Assert.Equal(AdviceKind.MoreMemory, Kind(Days(0, 5, Tight)));
        Assert.Equal(AdviceKind.MemoryEnough, Kind(Days(0, 5, Relaxed)));
    }

    /// <summary>HWA-01: several different days: one day measured a thousand times is one day.</summary>
    [Fact]
    public void HWA_01_one_day_measured_many_times_is_one_day()
    {
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind([Day(0, Tight, measurements: 1000)]));
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Enumerable.Repeat(Day(1, Tight), 20)));
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(0, 4, Tight).Concat(Days(0, 4, Tight))));
    }

    /// <summary>HWA-01: days with gaps count as well; nobody opens Cetox every day.</summary>
    [Fact]
    public void HWA_01_the_days_need_not_follow_each_other() =>
        Assert.Equal(AdviceKind.MoreMemory, Kind(new[] { 1, 6, 12, 20, 28 }.Select(d => Day(d, Tight))));

    /// <summary>HWA-01: the order of the days says nothing.</summary>
    [Fact]
    public void HWA_01_the_order_of_the_days_does_not_matter()
    {
        var days = Days(0, 5, Tight).Concat(Days(5, 4, Relaxed)).ToList();
        var expected = Memory(days, Now);
        Assert.Equal(AdviceKind.MoreMemory, expected.Kind);
        Assert.Equal(expected, Memory(Enumerable.Reverse(days), Now));
        Assert.Equal(expected, Memory(days.OrderBy(d => d.Day.DayNumber * 7 % 9), Now));
    }

    /// <summary>HWA-01: only the last 30 days count.</summary>
    [Fact]
    public void HWA_01_days_long_ago_do_not_count()
    {
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(31, 30, Tight)));
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(0, 4, Tight).Append(Day(31, Tight)).Append(Day(400, Tight))));
        Assert.Equal(AdviceKind.MoreMemory, Kind(Days(0, 4, Tight).Append(Day(29, Tight))));
        Assert.Equal(AdviceKind.MemoryEnough, Kind(Days(0, 5, Relaxed).Concat(Days(31, 30, Tight))));
    }

    /// <summary>HWA-01: days in the future (the PC's clock was wrong) were never measured.</summary>
    [Fact]
    public void HWA_01_days_in_the_future_do_not_count()
    {
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(-10, 10, Tight)));
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(0, 4, Tight).Append(Day(-1, Tight))));
        Assert.Equal(AdviceKind.MemoryEnough, Kind(Days(0, 5, Relaxed).Concat(Days(-10, 10, Tight))));
    }

    /// <summary>HWA-01: after more memory was put in, the full days of before say nothing about the PC of now.</summary>
    [Fact]
    public void HWA_01_days_with_another_amount_of_memory_do_not_count()
    {
        var before = Days(3, 20, 9_800_000_000, total: Total / 2).ToList();
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(before.Concat(Days(0, 3, Relaxed))));
        Assert.Equal(AdviceKind.MemoryEnough, Kind(before.Select(d => d with { Day = d.Day.AddDays(-2) }).Concat(Days(0, 5, Relaxed))));
        // Taken out again: the days with more memory do not count either.
        Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(0, 20, Tight, total: Total * 2)));
    }

    // ---- Memory: the limits ----

    /// <summary>HWA-01: a day is tight from exactly 85 % on.</summary>
    [Fact]
    public void HWA_01_a_day_is_tight_from_85_per_cent_on()
    {
        Assert.Equal(AdviceKind.MoreMemory, Kind(Days(0, 6, ExactlyTight)));
        Assert.Equal(AdviceKind.MemoryEnough, Kind(Days(0, 6, ExactlyTight - 1_000_000)));
    }

    /// <summary>HWA-01: more memory from exactly half of the days on; a few heavy days are no reason to spend money.</summary>
    [Theory]
    [InlineData(3, 3, AdviceKind.MoreMemory)]
    [InlineData(2, 3, AdviceKind.MemoryEnough)]
    [InlineData(3, 2, AdviceKind.MoreMemory)]
    [InlineData(5, 5, AdviceKind.MoreMemory)]
    [InlineData(4, 6, AdviceKind.MemoryEnough)]
    [InlineData(1, 29, AdviceKind.MemoryEnough)]
    public void HWA_01_more_memory_only_when_half_of_the_days_were_tight(int tight, int relaxed, AdviceKind expected) =>
        Assert.Equal(expected, Kind(Days(0, tight, Tight).Concat(Days(tight, relaxed, Relaxed))));

    /// <summary>HWA-01: only from what was measured on several days, never from this one moment.</summary>
    [Fact]
    public void HWA_01_this_moment_alone_decides_nothing()
    {
        var full = new MemoryFacts(Total, 100_000_000);
        var empty = new MemoryFacts(Total, 18_000_000_000);
        Assert.Equal(AdviceKind.MemoryEnough, Memory(Days(0, 8, Relaxed), full).Kind);
        Assert.Equal(AdviceKind.MoreMemory, Memory(Days(0, 8, Tight), empty).Kind);
        Assert.Equal(AdviceKind.NotEnoughMeasured, Memory([], full).Kind);
    }

    /// <summary>HWA-01: the numbers are shown: days that were tight, days measured, and the amount of memory.</summary>
    [Fact]
    public void HWA_01_the_reason_holds_the_numbers()
    {
        var now = new MemoryFacts(16 * Gb, 6 * Gb);
        var more = Memory(Days(0, 7, 15 * Gb, 16 * Gb).Concat(Days(7, 2, 5 * Gb, 16 * Gb)), now);
        Assert.Equal(AdviceKind.MoreMemory, more.Kind);
        HasNumber(7, more.Text);
        HasNumber(9, more.Text);
        Assert.Matches(@"(?<![\d.,])16(\.0)?\s?GB", more.Text);
        IsHonest(more);

        var enough = Memory(Days(0, 1, 15 * Gb, 16 * Gb).Concat(Days(1, 8, 5 * Gb, 16 * Gb)), now);
        Assert.Equal(AdviceKind.MemoryEnough, enough.Kind);
        HasNumber(9, enough.Text);
        IsHonest(enough);
    }

    // ---- Memory: values that could not be read ----

    /// <summary>HWA-04, STA-01: the memory could not be read: no advice, whatever was measured before.</summary>
    [Fact]
    public void HWA_04_memory_that_could_not_be_read_gets_no_advice()
    {
        foreach (var now in new[] { null, new MemoryFacts(0, 0), new MemoryFacts(-1, 0) })
            foreach (var days in new[] { [], Days(0, 10, Tight).ToList(), Days(0, 10, Relaxed).ToList(), Days(0, 10, 0, total: 0).ToList() })
            {
                var a = Memory(days, now);
                Assert.Equal(AdviceKind.CouldNotRead, a.Kind);
                Assert.Matches("(?i)not (be )?read", Words(a));
                IsHonest(a);
            }
    }

    /// <summary>HWA-04: a damaged day (nothing measured, less than nothing or more than all in use) is no measured day.</summary>
    [Fact]
    public void HWA_04_a_day_with_impossible_values_does_not_count()
    {
        MemoryDay[] damaged = [Day(4, Tight, measurements: 0), Day(4, Tight, measurements: -3), Day(4, -1), Day(4, Total * 3), Day(4, Tight, total: 0)];
        Assert.All(damaged, d => Assert.Equal(AdviceKind.NotEnoughMeasured, Kind(Days(0, 4, Tight).Append(d))));
    }

    // ---- Measuring ----

    private static DateTimeOffset At(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(2));

    private static MemoryFacts Used(long gb, long total = 16) => new(total * Gb, (total - gb) * Gb);

    /// <summary>HWA-01: several measurements of one day are one day with their true average, however many there are.</summary>
    [Fact]
    public void HWA_01_the_measurements_of_one_day_are_averaged()
    {
        var h = new SpaceHistory();
        h.RecordMemory(Used(4), At(10, 9));
        h.RecordMemory(Used(4), At(10, 12));
        h.RecordMemory(Used(16), At(10, 18)); // the average is 8, not 10
        var day = Assert.Single(h.Memory);
        Assert.Equal(new DateOnly(2026, 12, 10), day.Day);
        Assert.Equal(16 * Gb, day.Total);
        Assert.Equal(3, day.Measurements);
        Assert.InRange(day.AverageUsed, 8 * Gb - 16, 8 * Gb + 16);

        for (var i = 0; i < 2000; i++) h.RecordMemory(Used(60, 64), At(11, 9, i % 60));
        var busy = Assert.Single(h.Memory, d => d.Day.Day == 11);
        Assert.Equal(2000, busy.Measurements);
        Assert.InRange(busy.AverageUsed, 60 * Gb - (1 << 20), 60 * Gb + (1 << 20)); // no drift
    }

    /// <summary>HWA-01: a day is a day on the user's own clock.</summary>
    [Fact]
    public void HWA_01_midnight_on_the_users_clock_starts_a_new_day()
    {
        var h = new SpaceHistory();
        h.RecordMemory(Used(4), At(10, 23, 59));
        h.RecordMemory(Used(8), At(11, 0, 1)); // the same day in UTC
        Assert.Equal([new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11)], h.Memory.Select(d => d.Day).Order());
    }

    /// <summary>HWA-04: what could not be read is not recorded as 0.</summary>
    [Fact]
    public void HWA_04_an_unreadable_measurement_is_not_recorded()
    {
        var h = new SpaceHistory();
        h.RecordMemory(null, At(10, 9));
        h.RecordMemory(new MemoryFacts(0, 0), At(10, 10));
        Assert.Empty(h.Memory);
        h.RecordMemory(Used(8), At(10, 11));
        h.RecordMemory(null, At(10, 12));
        h.RecordMemory(new MemoryFacts(0, 0), At(10, 13));
        var day = Assert.Single(h.Memory);
        Assert.Equal((1, 8 * Gb), (day.Measurements, day.AverageUsed));
    }

    /// <summary>HWA-01: memory put in at noon: the afternoon is not averaged with the full morning of the smaller memory.</summary>
    [Fact]
    public void HWA_01_a_day_with_new_memory_is_not_mixed_with_the_old_amount()
    {
        var h = new SpaceHistory();
        h.RecordMemory(Used(8, 8), At(10, 9));
        h.RecordMemory(Used(4, 16), At(10, 15));
        Assert.Equal(4 * Gb, Assert.Single(h.Memory, d => d.Total == 16 * Gb).AverageUsed);
    }

    /// <summary>HWA-01, HWA-02: from measuring to advice, day by day.</summary>
    [Fact]
    public void HWA_01_measured_days_lead_to_advice()
    {
        var h = new SpaceHistory();
        var seen = new List<AdviceKind>();
        for (var d = 1; d <= 6; d++)
        {
            h.RecordMemory(Used(15), At(d, 9));
            h.RecordMemory(Used(15), At(d, 20));
            seen.Add(HardwareAdvisor.Memory(Texts.English, h.Memory, Used(3), new DateOnly(2026, 12, d)).Kind);
        }
        Assert.Equal([.. Enumerable.Repeat(AdviceKind.NotEnoughMeasured, 4), AdviceKind.MoreMemory, AdviceKind.MoreMemory], seen);
    }

    // ---- Drives ----

    private static IReadOnlyList<Advice> Drive(string? type, DiskHealth health, double? free, bool windows = true, string letters = "C:") =>
        HardwareAdvisor.Drive(Texts.English, new DriveForAdvice(letters, type, health, free, windows));

    private static List<AdviceKind> Kinds(string? type, DiskHealth health, double? free, bool windows = true) =>
        Drive(type, health, free, windows).Select(a => a.Kind).ToList();

    /// <summary>HWA-03: nothing to advise: one line that says so.</summary>
    [Theory]
    [InlineData("SSD", true)]
    [InlineData("SSD", false)]
    [InlineData("HDD", false)] // a hard disk for films or backups is fine
    public void HWA_03_a_good_drive_is_fine(string type, bool windows) => Assert.Equal([AdviceKind.DriveFine], Kinds(type, DiskHealth.Healthy, 50, windows));

    /// <summary>HWA-03: Windows on a hard disk: an SSD makes it faster, with the reason.</summary>
    [Fact]
    public void HWA_03_Windows_on_a_hard_disk_gets_the_advice_for_a_faster_drive()
    {
        var a = Assert.Single(Drive("HDD", DiskHealth.Healthy, 50));
        Assert.Equal(AdviceKind.FasterDrive, a.Kind);
        Assert.Matches("(?i)hard (disk|drive)|HDD", Words(a));
        Assert.Matches(@"\bSSD\b", Words(a));
    }

    /// <summary>HWA-03: a failing or worn drive comes first, whatever else there is to say, and the files come before the drive.</summary>
    [Fact]
    public void HWA_03_a_failing_or_worn_drive_comes_first()
    {
        foreach (var health in new[] { DiskHealth.Unhealthy, DiskHealth.Warning })
            foreach (var type in new[] { "SSD", "HDD", null })
                foreach (var free in new double?[] { 50, 3, null })
                    foreach (var windows in new[] { true, false })
                    {
                        var a = Drive(type, health, free, windows)[0];
                        Assert.Equal(AdviceKind.ReplaceDrive, a.Kind);
                        Assert.Matches("(?i)back.?up|save|copy", Words(a));
                        Assert.Matches("(?i)files|data", Words(a));
                    }
    }

    /// <summary>HWA-03: nearly full is less than 10 per cent free, not 10 itself.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(3, true)]
    [InlineData(9.99, true)]
    [InlineData(10, false)]
    [InlineData(10.01, false)]
    [InlineData(100, false)]
    public void HWA_03_nearly_full_is_below_10_per_cent_free(double free, bool full)
    {
        foreach (var windows in new[] { true, false })
            Assert.Equal([full ? AdviceKind.DriveFull : AdviceKind.DriveFine], Kinds("SSD", DiskHealth.Healthy, free, windows));
    }

    /// <summary>HWA-03: the reason for "nearly full" holds the number, and the advice is to free space, not to buy.</summary>
    [Fact]
    public void HWA_03_a_nearly_full_drive_is_told_with_its_number()
    {
        var a = Assert.Single(Drive("SSD", DiskHealth.Healthy, 7));
        Assert.Matches(@"(?<![\d.,])7(\.0)?\s?(%|per ?cent)", Words(a));
        Assert.Matches("(?i)free|space|room", Words(a));
        Assert.DoesNotMatch("(?i)\\b(buy|purchase)\\b", Words(a));
    }

    /// <summary>HWA-03: a hard disk that is also nearly full: the full drive is not hidden behind the wish for a new one.</summary>
    [Fact]
    public void HWA_03_a_full_hard_disk_with_Windows_is_told_that_it_is_full() =>
        Assert.Contains(AdviceKind.DriveFull, Kinds("HDD", DiskHealth.Healthy, 4));

    /// <summary>HWA-04, STA-01, NEV-06: a value that matters could not be read: never "fine", and no advice from that value.</summary>
    [Fact]
    public void HWA_04_a_drive_that_could_not_be_read_is_not_called_fine()
    {
        foreach (var windows in new[] { true, false })
        {
            Assert.Equal([AdviceKind.CouldNotRead], Kinds("SSD", DiskHealth.Unknown, 50, windows));
            Assert.Equal([AdviceKind.CouldNotRead], Kinds("SSD", DiskHealth.Healthy, null, windows));
            Assert.All(Kinds(null, DiskHealth.Unknown, null, windows), k => Assert.Equal(AdviceKind.CouldNotRead, k));
        }
        Assert.Equal([AdviceKind.CouldNotRead], Kinds(null, DiskHealth.Healthy, 50)); // is Windows on a hard disk? not known
        Assert.All(Drive("SSD", DiskHealth.Unknown, 50), a => Assert.Matches("(?i)not (be )?read|does not say|did not say", Words(a)));
    }

    /// <summary>HWA-04: a free space that cannot be true is one that could not be read: neither full nor fine.</summary>
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void HWA_04_an_impossible_free_space_is_not_believed(double free) =>
        Assert.Equal([AdviceKind.CouldNotRead], Kinds("SSD", DiskHealth.Healthy, free));

    /// <summary>HWA-03, HWA-04: over every combination of type, health, free space and use.</summary>
    [Fact]
    public void HWA_04_every_combination_keeps_the_rules()
    {
        foreach (var type in new[] { "SSD", "HDD", null })
            foreach (var health in Enum.GetValues<DiskHealth>())
                foreach (var free in new double?[] { null, 0, 5, 9.99, 10, 50, 100 })
                    foreach (var windows in new[] { true, false })
                        foreach (var letters in new[] { "C:", "C: and D:" })
                        {
                            var all = Drive(type, health, free, windows, letters);
                            var kinds = all.Select(a => a.Kind).ToList();
                            var on = $"{type ?? "?"} {health} {free} Windows={windows}: {string.Join(", ", kinds)}";
                            Assert.True(kinds.Count > 0 && kinds.Distinct().Count() == kinds.Count, on);
                            Assert.True(!kinds.Contains(AdviceKind.DriveFine) || kinds.Count == 1, on);
                            Assert.True(!kinds.Contains(AdviceKind.DriveFine) || health == DiskHealth.Healthy && free >= 10, on);
                            Assert.True(!kinds.Contains(AdviceKind.FasterDrive) || type == "HDD" && windows, on);
                            Assert.Equal(health is DiskHealth.Unhealthy or DiskHealth.Warning, kinds.Contains(AdviceKind.ReplaceDrive));
                            Assert.True(!kinds.Contains(AdviceKind.DriveFull) || free < 10, on);
                            Assert.DoesNotContain(kinds, k => k is AdviceKind.MoreMemory or AdviceKind.MemoryEnough or AdviceKind.NotEnoughMeasured);
                            Assert.All(all, IsHonest);
                            Assert.All(all, a => Assert.Contains(letters, Words(a), StringComparison.Ordinal)); // which drive it is about
                        }
    }

    /// <summary>HWA-03 (review of 0.16.0, 6 and 7): only the full letter is called full; the report has one colon after a drive.</summary>
    [Fact]
    public void HWA_03_the_full_letter_is_named_and_the_report_has_one_colon()
    {
        var t = Texts.English;
        var drive = Assert.Single(HardwareAdvisor.Drives(t, [new("C:", 1000, 600), new("D:", 1000, 40)], [new("x", "SSD", DiskHealth.Healthy, 0)],
            new Dictionary<string, int> { ["C:"] = 0, ["D:"] = 0 }, "C:"));
        var full = Assert.Single(HardwareAdvisor.Drive(t, drive));
        Assert.Equal(AdviceKind.DriveFull, full.Kind);
        Assert.Contains("D:", full.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("C:", full.Title, StringComparison.Ordinal);

        var unread = HardwareAdvisor.All(t, [], null, new DateOnly(2026, 12, 31), HardwareAdvisor.Drives(t, [new("E:", 1000, 600)], [], new Dictionary<string, int>(), "C:"));
        var input = new ReportInput("0.16.0", DateTimeOffset.Now, new WindowsFacts(null, null, null, null), [], null, null, null, null, Advice: unread);
        Assert.Contains("Drive E: This could not", HealthReport.Build(t, input), StringComparison.Ordinal);
        Assert.Contains(ReportOutline.Build(t, input).AllText(), l => l.Contains("Drive E: This could not", StringComparison.Ordinal));
    }
}

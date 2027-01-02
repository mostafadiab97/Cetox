using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Review S-02: the rules that stood in the Clean up page, tested without a window.</summary>
public sealed class PageRuleTests
{
    private static readonly TextSet T = Texts.English;
    private static readonly DateTime Day = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    private static PlannedFile F(string path, long size = 10, string place = "temp", string? keep = null, string? copy = null) =>
        new(path, size, Day, place, @"C:\x", UserChose: true, KeepCopy: keep, CopyFolder: copy);

    private static CleanupPlan Plan(RemoveWay way, params PlannedFile[] files) => new("b", way, "D:", files, DateTimeOffset.UnixEpoch, Confirmed: true);

    private static BatchResult Result(RemoveWay way, params FileResult[] files) => new("b", way, files, Started: true, LogComplete: true);

    // Requirement: ACT-03
    [Fact]
    public void The_result_says_what_went_what_stayed_and_the_space_measured()
    {
        var plan = Plan(RemoveWay.HoldingArea, F(@"C:\x\a"), F(@"C:\x\b"));
        var result = Result(RemoveWay.HoldingArea, new(@"C:\x\a", 10, Outcome.Done), new(@"C:\x\b", 10, Outcome.SkippedInUse));
        Assert.EndsWith("on drive D.", T.ResultHeld(1, "1 KB", "D:"), StringComparison.Ordinal); // "D:." read like two full stops (inbox 165)
        Assert.Equal([T.ResultHeld(1, SizeFormat.Bytes(10), "D:"), T.ResultLeft(Outcome.SkippedInUse, 1), T.FreedMeasured("C:", 4096), "more"],
            ResultLines.Sheet(T, plan, result, null, [("C:", 4096)], ["more"]));
        Assert.False(ResultLines.AllWent(result, null, []));
    }

    [Fact]
    public void When_nothing_started_only_that_is_said()
    {
        var plan = Plan(RemoveWay.Permanent, F(@"C:\x\a"));
        Assert.Equal(["why not", "more"], ResultLines.Sheet(T, plan, null, "why not", [("C:", 1)], ["more"]));
        Assert.Equal([T.NotStartedLog], ResultLines.Sheet(T, plan, BatchResult.NotStarted(plan), null, [("C:", 1)], []));
        Assert.False(ResultLines.AllWent(BatchResult.NotStarted(plan), null, []));
        Assert.False(ResultLines.AllWent(null, "why not", []));
    }

    [Fact]
    public void The_tick_needs_everything_gone_and_nothing_else_to_say()
    {
        var all = Result(RemoveWay.Permanent, new FileResult(@"C:\x\a", 10, Outcome.Done));
        Assert.True(ResultLines.AllWent(all, null, []));
        Assert.False(ResultLines.AllWent(all, null, ["bin gained fewer"]));
        Assert.False(ResultLines.AllWent(all with { LogComplete = false }, null, []));
        Assert.False(ResultLines.AllWent(all with { Folders = [new(@"C:\x", 0, Outcome.Failed, "busy")] }, null, []));
        Assert.Contains(T.LogIncomplete, ResultLines.Sheet(T, Plan(RemoveWay.Permanent, F(@"C:\x\a")), all with { LogComplete = false }, null, [], []));
    }

    [Fact]
    public void Show_which_puts_what_stayed_first_and_gives_the_reason_in_words()
    {
        var result = Result(RemoveWay.RecycleBin, new(@"C:\x\a", 1, Outcome.Done), new(@"C:\x\b", 1, Outcome.Failed, Reasons.HardLinks))
            with { Folders = [new(@"C:\x\copy", 0, Outcome.Done)] };
        var lines = ResultLines.Which(T, result, problemsOnly: false);
        Assert.Equal(3, lines.Count);
        Assert.Contains(@"C:\x\b   (" + T.ReasonWords(Reasons.HardLinks) + ")", lines[0], StringComparison.Ordinal);
        Assert.Contains(@"C:\x\copy\   (" + T.EmptyFolder + ")", lines[2], StringComparison.Ordinal);
        Assert.Single(ResultLines.Which(T, result, problemsOnly: true));
    }

    [Fact]
    public void A_copied_folder_counts_only_its_own_files_and_folders()
    {
        var plan = Plan(RemoveWay.RecycleBin, F(@"C:\x\copy\1", copy: @"C:\x\copy"), F(@"C:\x\copy\2", copy: @"C:\x\copy"), F(@"C:\x\copy2\1"));
        var result = Result(RemoveWay.RecycleBin, new(@"C:\x\copy\1", 10, Outcome.Done), new(@"C:\x\copy\2", 10, Outcome.SkippedInUse), new(@"C:\x\copy2\1", 10, Outcome.Done))
            with { Folders = [new(@"C:\x\copy\sub", 0, Outcome.Done), new(@"C:\x\copy2", 0, Outcome.Failed)] };
        Assert.Equal([T.CopiedFolderResult(@"C:\x\copy", 1, 2, 1, 0, T.LogLeft(Outcome.SkippedInUse, 1))], ResultLines.CopiedFolders(T, plan, result));
    }

    [Fact]
    public void A_restore_that_could_not_write_its_log_line_says_nothing_was_done()
    {
        FileResult[] none = [new(@"C:\a", 1, Outcome.Stopped, Reasons.Log)];
        Assert.Equal(T.NotStartedLog, ResultLines.Said(T, none, T.RestoredResult));
        Assert.Equal(T.RestoredResult(1, 1), ResultLines.Said(T, [new(@"C:\b", 1, Outcome.Done), .. none], T.RestoredResult));
    }

    [Theory]
    [InlineData(PreselectWhy.EncryptedSource, "holding", RemoveWay.RecycleBin)] // D-060 comes before a remembered way
    [InlineData(PreselectWhy.HoldingArea, "recycle", RemoveWay.RecycleBin)]
    [InlineData(PreselectWhy.HoldingArea, "holding", RemoveWay.HoldingArea)]
    [InlineData(PreselectWhy.HoldingArea, "permanent", RemoveWay.HoldingArea)] // never "Delete permanently"
    [InlineData(PreselectWhy.HoldingArea, null, RemoveWay.HoldingArea)]
    public void The_way_chosen_before_the_user_picks_one(PreselectWhy why, string? remembered, RemoveWay expected) =>
        Assert.Equal(expected, new WayJudgement(["D:"], RecycleFits: true, new(RemoveWay.HoldingArea, "D:", why)).Way(remembered));

    [Fact]
    public void A_remembered_way_that_does_not_fit_is_not_chosen()
    {
        Assert.Equal(RemoveWay.RecycleBin, new WayJudgement([], true, new(RemoveWay.RecycleBin, null, PreselectWhy.NoOtherDrive)).Way("holding"));
        Assert.Null(new WayJudgement([], false, new(null, null, PreselectWhy.NothingFits)).Way("recycle"));
    }

    [Fact]
    public void The_users_holding_drive_stays_while_it_fits()
    {
        var judged = new WayJudgement(["D:", "E:"], true, new(RemoveWay.HoldingArea, "D:", PreselectWhy.HoldingArea));
        Assert.Equal("E:", judged.HoldDrive("E:", userChose: true));
        Assert.Equal("D:", judged.HoldDrive("E:", userChose: false));
        Assert.Equal("D:", judged.HoldDrive("F:", userChose: true)); // no longer fits
        Assert.Null(new WayJudgement([], true, new(null, null, PreselectWhy.NothingFits)).HoldDrive("D:", userChose: true));
    }

    [Fact]
    public void A_file_ticked_twice_is_planned_once_and_names_the_copy_that_stays()
    {
        var both = PlanBuilder.Together([F(@"C:\x\safe")], [F(@"C:\x\big", place: "big-old"), F(@"c:\X\BIG", place: "duplicates", keep: @"C:\x\keep")]);
        Assert.Equal(2, both.Count);
        Assert.Equal(@"C:\x\keep", both[1].KeepCopy);
    }

    [Fact]
    public void Every_old_driver_ends_with_one_outcome()
    {
        var plan = Plan(RemoveWay.Permanent, F(@"C:\Windows\INF\oem1.inf"), F(@"C:\Windows\INF\oem2.inf"), F(@"C:\Windows\INF\oem3.inf"));
        var result = OldDrivers.Result(plan, [new("OEM1.inf", true, null, false), new("oem2.inf", false, "busy", false)], null);
        Assert.Equal([Outcome.Done, Outcome.Failed, Outcome.Failed], result.Files.Select(f => f.Outcome));
        Assert.Equal(["busy", Reasons.NoAnswerFor], result.Files.Skip(1).Select(f => f.Reason!));
    }

    // Requirement: ADM-03
    [Fact]
    public void The_note_for_IT_names_each_place_its_size_and_where_it_is()
    {
        var places = CleanupCatalog.All.Where(l => l.Id is "windows-temp" or "memory-dumps").ToList();
        var lines = AdminCatalog.NoteForIt(T, places, [new CleanupItem(places.Single(p => p.Id == "windows-temp"), 5 << 20, 3, [])], @"C:\Windows");
        Assert.Equal(T.AdminReportTitle, lines[0]);
        Assert.Contains(lines, l => l.Contains(T.PlaceName("windows-temp"), StringComparison.Ordinal) && l.Contains(SizeFormat.Bytes(5 << 20), StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains(T.PlaceName("memory-dumps"), StringComparison.Ordinal) && l.Contains(T.SizeNotReadable, StringComparison.Ordinal));
        Assert.Contains(@"    C:\Windows\Temp", lines);
        Assert.Equal(T.AdminReportHow, lines[^1]);
    }

    [Fact]
    public void Programs_are_named_only_for_places_that_exist()
    {
        var named = CleanupCatalog.All.Where(l => CleanupCatalog.AppsOf(l.Id).Count > 0).Select(l => l.Id).ToList();
        Assert.Equal(9, named.Count); // classic Teams and Spotify since 0.17.0 (CHK-02)
        Assert.Empty(CleanupCatalog.AppsOf("temp"));
    }

    [Fact]
    public void The_log_shows_the_newest_batch_first_and_an_empty_log_says_so()
    {
        var now = DateTimeOffset.UnixEpoch;
        var plan = Plan(RemoveWay.HoldingArea, F(@"C:\x\a"));
        string[] log = [ActionLogFormat.Started(plan, now), ActionLogFormat.Finished(Result(RemoveWay.HoldingArea, new FileResult(@"C:\x\a", 10, Outcome.Done)), now),
            ActionLogFormat.Reconciled("c", [new(@"C:\x\b", 1, Outcome.Failed, Reasons.HeldMissing)], now.AddDays(1), Reasons.NoteRestore)];
        var lines = ActionLogFormat.Summary(T, log, _ => true).Split(Environment.NewLine);
        Assert.Equal(2, lines.Length);
        Assert.Contains(T.ReasonWords(Reasons.NoteRestore), lines[0], StringComparison.Ordinal);
        Assert.Contains(T.ReasonWords(Reasons.HeldMissing), lines[0], StringComparison.Ordinal);
        Assert.Contains(T.WayName(RemoveWay.HoldingArea) + " D:", lines[1], StringComparison.Ordinal);
        Assert.Equal(T.LogEmpty, ActionLogFormat.Summary(T, [], _ => true));
    }

    private sealed class Heard : IProgress<int>
    {
        public List<int> Values { get; } = [];
        public void Report(int value) => Values.Add(value);
    }

    /// <summary>Review P-04: 200,000 files do not make 200,000 messages; the first and the last are always said.</summary>
    [Fact]
    public void A_big_batch_reports_ten_times_a_second_and_always_the_end()
    {
        var heard = new Heard();
        var time = TimeSpan.Zero;
        var said = new Throttled(heard, 200_000, () => time);
        for (var i = 1; i <= 200_000; i++)
        {
            said.Report(i);
            time += TimeSpan.FromMilliseconds(0.01); // two seconds in all
        }
        Assert.InRange(heard.Values.Count, 15, 25);
        Assert.Equal((1, 200_000), (heard.Values[0], heard.Values[^1]));
        new Throttled(null, 1).Report(1); // nobody listens: nothing happens
    }
}

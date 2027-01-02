using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The independent "never touch" check (0.5 plan, section 4).</summary>
public sealed class SafetyGuardTests
{
    private const string Profile = @"C:\Users\someone";
    private static readonly SafetyGuard Guard = new(
        [$@"{Profile}\Documents", $@"{Profile}\Desktop", $@"{Profile}\Pictures", $@"{Profile}\OneDrive", @"C:\Windows", @"C:\Program Files", @"D:\Cetox Holding"],
        [Profile, $@"{Profile}\AppData", $@"{Profile}\AppData\Local", $@"{Profile}\AppData\Roaming"]);

    private static PlannedFile F(string path, string root) => new(path, 10, DateTime.UnixEpoch, "test", root);

    [Fact]
    public void A_cache_file_inside_its_place_is_allowed() =>
        Assert.Null(Guard.Refuse(F($@"{Profile}\AppData\Local\Temp\a\b.tmp", $@"{Profile}\AppData\Local\Temp")));

    [Theory]
    [InlineData(@"C:\Users\someone\AppData\Local\Temp\..\..\..\Documents\x.docx")] // climbs out
    [InlineData(@"AppData\Local\Temp\x.tmp")]                                     // relative
    [InlineData(@"\\server\share\Temp\x.tmp")]                                    // network
    [InlineData(@"\\.\C:\Users\someone\AppData\Local\Temp\x.tmp")]                 // device path
    [InlineData(@"C:\Users\someone\AppData\Local\Temp\.\x.tmp")]
    [InlineData(@"C:\Users\someone\AppData\Local\Temp\x.tmp.")]                    // Windows would trim the dot
    [InlineData(@"C:\Users\someone\AppData\Local\Temp\a:b")]                       // alternate data stream
    [InlineData(@"C:\Users\someone\AppData\Local\Temp\DOCUME~1\x.docx")]           // short name could hide a folder
    public void Odd_paths_are_refused(string path) =>
        Assert.NotNull(Guard.Refuse(F(path, $@"{Profile}\AppData\Local\Temp")));

    [Fact]
    public void A_file_outside_its_place_is_refused()
    {
        Assert.NotNull(Guard.Refuse(F($@"{Profile}\AppData\Local\Tempest\x.tmp", $@"{Profile}\AppData\Local\Temp"))); // look-alike name
        Assert.NotNull(Guard.Refuse(F($@"{Profile}\AppData\Local\Temp", $@"{Profile}\AppData\Local\Temp")));          // the place itself
    }

    [Theory]
    [InlineData(@"C:\")]
    [InlineData(@"C:\Users\someone")]
    [InlineData(@"C:\Users\someone\AppData")]
    [InlineData(@"c:\users\SOMEONE\appdata\local")] // case does not matter
    public void Too_general_places_are_refused(string root) =>
        Assert.NotNull(Guard.Refuse(F(root.TrimEnd('\\') + @"\x\y.tmp", root)));

    [Theory]
    [InlineData(@"C:\Users\someone\Documents\Cache\x.db", @"C:\Users\someone\Documents\Cache")] // a "cache" inside Documents
    [InlineData(@"C:\Users\someone\OneDrive\Temp\x.tmp", @"C:\Users\someone\OneDrive\Temp")]
    [InlineData(@"C:\Windows\Temp\x.tmp", @"C:\Windows\Temp")]
    [InlineData(@"D:\Cetox Holding\b1\x.tmp", @"D:\Cetox Holding\b1")]                          // the holding area itself
    [InlineData(@"C:\Users\someone\Stuff\Documents2\x.tmp", @"C:\Users\someone\Stuff")]          // fine path, but...
    public void Protected_folders_are_never_touched(string path, string root)
    {
        var why = Guard.Refuse(F(path, root));
        if (root.EndsWith("Stuff", StringComparison.Ordinal)) Assert.Null(why); // "Documents2" is not Documents
        else Assert.NotNull(why);
    }

    [Fact]
    public void A_place_that_contains_a_protected_folder_is_refused() =>
        Assert.NotNull(Guard.Refuse(F($@"{Profile}\Downloads2\x.tmp", @"C:\Users")));

    /// <summary>Every place 0.5 can clean passes the guard on an ordinary profile, so a refusal on a real PC means a
    /// real oddity there, never a catalog mistake.</summary>
    [Fact]
    public void Every_safe_place_of_the_catalog_passes_the_guard_on_an_ordinary_profile()
    {
        var tokens = new Dictionary<string, string>
        {
            ["UserProfile"] = Profile, ["LocalAppData"] = $@"{Profile}\AppData\Local", ["AppData"] = $@"{Profile}\AppData\Roaming",
            ["Temp"] = $@"{Profile}\AppData\Local\Temp", ["Windows"] = @"C:\Windows", ["SystemDrive"] = "C:", ["ProgramData"] = @"C:\ProgramData",
        };
        var places = CleanupCatalog.All.Where(PlanBuilder.CanPlan).ToList();
        Assert.True(places.Count >= 8, "the Safe places of 0.5");
        foreach (var place in places)
            foreach (var pattern in place.Paths)
            {
                var root = pattern;
                foreach (var (k, v) in tokens) root = root.Replace("{" + k + "}", v, StringComparison.OrdinalIgnoreCase);
                root = root.Replace(@"\*\", @"\Default\", StringComparison.Ordinal);
                Assert.Null(Guard.Refuse(F(root + @"\f_000001", root)));
            }
    }

    [Fact]
    // Requirement: CHK-01, NEV-01
    public void Only_Safe_and_Check_first_places_can_be_planned()
    {
        foreach (var place in CleanupCatalog.All.Where(p => p.Risk is not (CleanupRisk.Safe or CleanupRisk.CheckFirst) || p.Scanner is not null))
            Assert.Throws<ArgumentException>(() => PlanBuilder.Files([place], new Dictionary<string, string>(), DateTimeOffset.Now));
    }
}

/// <summary>Which way is pre-selected (D-040 Q35 A, D-044 Q39 A).</summary>
public sealed class WayChooserTests
{
    private const long Gb = 1L << 30;

    // Requirement: WAY-01
    [Fact]
    public void Holding_area_on_the_fixed_drive_with_most_room()
    {
        var p = WayChooser.Preselect([new("C:", true, true, 50 * Gb, true), new("D:", true, true, 20 * Gb, true), new("E:", true, true, 80 * Gb, true)], "C:", 2 * Gb, true);
        Assert.Equal(RemoveWay.HoldingArea, p.Way);
        Assert.Equal("E:", p.HoldingDrive);
    }

    // Requirement: WAY-02
    [Fact]
    public void Only_the_Windows_drive_means_the_Recycle_Bin_and_why() =>
        Assert.Equal(new Preselection(RemoveWay.RecycleBin, null, PreselectWhy.NoOtherDrive),
            WayChooser.Preselect([new("C:", true, true, 50 * Gb, true)], "C:", 2 * Gb, true));

    [Fact]
    public void Removable_network_unready_or_locked_drives_never_hold()
    {
        DriveSpace[] drives =
        [
            new("C:", true, true, 50 * Gb, true), new("E:", false, true, 500 * Gb, true), // USB stick / network
            new("F:", true, false, 500 * Gb, true), new("G:", true, true, 500 * Gb, false), // not ready / no rights
        ];
        var p = WayChooser.Preselect(drives, "C:", 2 * Gb, true);
        Assert.Equal(RemoveWay.RecycleBin, p.Way);
        Assert.Equal(PreselectWhy.NoOtherDrive, p.Why); // none of them can be used for holding
    }

    [Fact]
    public void A_usable_drive_without_room_says_so() =>
        Assert.Equal(PreselectWhy.OtherDrivesFull,
            WayChooser.Preselect([new("C:", true, true, 50 * Gb, true), new("D:", true, true, 2 * Gb, true)], "C:", 2 * Gb, true).Why);

    [Fact]
    public void A_drive_must_keep_one_gigabyte_after_the_batch()
    {
        Assert.Null(WayChooser.HoldingDrive([new("D:", true, true, 3 * Gb - 1, true)], "C:", 2 * Gb));
        Assert.Equal("D:", WayChooser.HoldingDrive([new("D:", true, true, 3 * Gb, true)], "C:", 2 * Gb));
    }

    // Requirement: WAY-03
    [Fact]
    public void Nothing_fits_means_nothing_pre_selected_never_permanent()
    {
        var p = WayChooser.Preselect([new("C:", true, true, 50 * Gb, true), new("D:", true, true, 1 * Gb, true)], "C:", 2 * Gb, recycleBinFits: false);
        Assert.Null(p.Way);
        Assert.Equal(PreselectWhy.NothingFits, p.Why);
    }
}

public sealed class HoldingExpiryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    // Requirement: HLD-04, HLD-05
    [Fact]
    public void Batches_are_listed_after_seven_days_oldest_first()
    {
        HeldBatch[] batches =
        [
            new("new", "D:", Now.AddDays(-6).AddHours(-23), 1, 1),
            new("week", "D:", Now.AddDays(-7), 2, 1),
            new("old", "D:", Now.AddDays(-30), 3, 1),
        ];
        Assert.Equal(["old", "week"], HoldingExpiry.Expired(batches, Now, HoldingExpiry.DefaultDays).Select(b => b.Id).ToArray());
    }

    [Theory]
    [InlineData(null, 7)]
    [InlineData(0, 7)]
    [InlineData(1, 1)]
    [InlineData(90, 90)]
    [InlineData(91, 7)]
    public void Kept_days_setting_is_read_safely(int? setting, int expected) => Assert.Equal(expected, HoldingExpiry.Days(setting));
}

public sealed class ActionLogTests
{
    /// <summary>Owner's 0.5.0 test (inbox 20): the log line says why files were not done.</summary>
    [Fact]
    public void The_log_line_says_why_files_were_not_done()
    {
        static ActionLogFormat.ResultLine R(Outcome o, string? reason = null) => new(@"C:\a\x", 1, o, reason, null);
        var results = new List<ActionLogFormat.ResultLine>();
        results.AddRange(Enumerable.Repeat(R(Outcome.Done), 3));
        results.AddRange(Enumerable.Repeat(R(Outcome.SkippedInUse, "in use"), 1500));
        results.AddRange(Enumerable.Repeat(R(Outcome.SkippedChanged), 2));
        results.AddRange(Enumerable.Repeat(R(Outcome.Failed, "Access is denied."), 4));
        results.Add(R(Outcome.Failed, "The disk is write-protected."));
        results.Add(R(Outcome.Failed, "Something rare."));
        var why = ActionLogFormat.WhyLeft(Texts.English, results);
        Assert.Equal("changed since the review 2 · in use by another program 1,500 · Windows refused 6 (Access is denied. ×4; Something rare. ×1)", why);
        Assert.Equal("", ActionLogFormat.WhyLeft(Texts.English, [R(Outcome.Done)]));
        // Windows' own messages name each file: still counted as one reason (short review 0.5.1).
        var named = Enumerable.Range(0, 9).Select(i => R(Outcome.Failed, $"Access to the path 'C:\\a\\f{i}.tmp' is denied.")).ToList();
        Assert.Equal("Windows refused 9 (Access to the path '…' is denied. ×9)", ActionLogFormat.WhyLeft(Texts.English, named));
        Assert.Equal("Windows refused 1 (no reason given ×1)", ActionLogFormat.WhyLeft(Texts.English, [R(Outcome.Failed)]));
        // Lines from 0.5: "cannot find the path" is already gone only when the file is really gone now; a file still
        // there (a too-long path gives the same message) stays "Windows refused".
        var old = new[] { new ActionLogFormat.ResultLine(@"C:\a\gone.tmp", 1, Outcome.Failed, "The system cannot find the path specified.", null),
                          new ActionLogFormat.ResultLine(@"C:\a\there.tmp", 1, Outcome.Failed, "The system cannot find the path specified.", null),
                          new ActionLogFormat.ResultLine(@"C:\a\x.tmp", 1, Outcome.SkippedGone, null, null) };
        Assert.Equal("Windows refused 1 (The system cannot find the path specified. ×1) · already gone 2",
            ActionLogFormat.WhyLeft(Texts.English, old, p => p.EndsWith("there.tmp", StringComparison.Ordinal)));
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_batch_without_its_closing_line_is_found_and_broken_lines_are_skipped()
    {
        var plan = RunnerTests.Plan(3, RemoveWay.HoldingArea) with { Id = "b1" };
        var done = RunnerTests.Plan(1, RemoveWay.Permanent) with { Id = "b2" };
        string[] lines =
        [
            ActionLogFormat.Started(plan, Now),
            ActionLogFormat.Started(done, Now),
            ActionLogFormat.Finished(new BatchResult("b2", RemoveWay.Permanent, [], true, true), Now),
            "{\"v\":1,\"type\":\"star", // cut by a power cut
        ];
        var open = Assert.Single(ActionLogFormat.Unfinished(lines));
        Assert.Equal("b1", open.Batch);
        Assert.Equal(3, open.Files!.Count);
        Assert.Equal(@"D:", open.Drive);
    }

    [Fact]
    public void Reconcile_keeps_a_held_file_whose_name_is_taken_again_and_never_calls_an_unseen_file_removed()
    {
        var held = RunnerTests.Plan(1, RemoveWay.HoldingArea);
        var back = ActionLogFormat.Reconcile(ActionLogFormat.Parse([ActionLogFormat.Started(held, Now)])[0], _ => true, p => "held:" + p);
        Assert.Equal(Outcome.Done, back[0].Outcome);
        Assert.Equal("held:" + held.Files[0].Path, back[0].HeldAt);

        var deleted = ActionLogFormat.Parse([ActionLogFormat.Started(RunnerTests.Plan(1, RemoveWay.Permanent), Now)])[0];
        Assert.Equal(Outcome.Failed, ActionLogFormat.Reconcile(deleted, _ => null, _ => null)[0].Outcome);
    }

    [Fact]
    public void Reconcile_tells_untouched_held_and_removed_files_apart()
    {
        var plan = RunnerTests.Plan(3, RemoveWay.HoldingArea);
        var started = ActionLogFormat.Parse([ActionLogFormat.Started(plan, Now)])[0];
        var onDisk = new HashSet<string> { plan.Files[0].Path, "held:" + plan.Files[1].Path };
        var r = ActionLogFormat.Reconcile(started, p => onDisk.Contains(p), p => "held:" + p);
        Assert.Equal([Outcome.Stopped, Outcome.Done, Outcome.Done], r.Select(x => x.Outcome).ToArray());
        Assert.Equal("held:" + plan.Files[1].Path, r[1].HeldAt);
        Assert.Null(r[2].HeldAt);
    }
}

/// <summary>The runner with fake file operations: every safety rule of the plan's table that Core can prove.</summary>
public sealed class RunnerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly SafetyGuard Guard = new([@"C:\Users\someone\Documents"], [@"C:\Users\someone"]);

    internal static CleanupPlan Plan(int n, RemoveWay way, bool confirmed = true) => new(
        "b", way, way == RemoveWay.HoldingArea ? "D:" : null,
        Enumerable.Range(0, n).Select(i => new PlannedFile($@"C:\Users\someone\AppData\Local\Temp\f{i}.tmp", 100 + i, DateTime.UnixEpoch, "user-temp",
            @"C:\Users\someone\AppData\Local\Temp")).ToList(), Now, confirmed);

    private sealed class Log(bool canWrite = true, bool canClose = true) : IActionLog
    {
        public readonly List<string> Lines = [];
        public List<string>? Events;

        public bool Append(string line)
        {
            var ok = Lines.Count == 0 ? canWrite : canClose;
            if (ok) { Lines.Add(line); Events?.Add("log"); }
            return ok;
        }

        public IReadOnlyList<string> ReadAll() => Lines;
    }

    /// <summary>Per path: what each call answers (in order); records every path touched.</summary>
    private sealed class Files : IFileActions
    {
        public readonly Dictionary<string, Queue<ActResult>> Answers = new(StringComparer.Ordinal);
        public readonly HashSet<string> ChangedPaths = new(StringComparer.Ordinal);
        public readonly List<string> Touched = [];
        public readonly List<string> Events = [];
        public Exception? Throw;

        public bool Unchanged(PlannedFile file) => !ChangedPaths.Contains(file.Path) && !GonePaths.Contains(file.Path);

        public readonly HashSet<string> GonePaths = new(StringComparer.Ordinal);

        public bool Gone(PlannedFile file) => GonePaths.Contains(file.Path);

        public readonly HashSet<string> Missing = new(StringComparer.Ordinal);

        public bool Exists(string path) => !Missing.Contains(path);

        public readonly Dictionary<string, long> Sizes = new(StringComparer.Ordinal);

        public long? SizeOf(string path) => Sizes.TryGetValue(path, out var s) ? s : null;

        public readonly HashSet<string> Differs = new(StringComparer.Ordinal);

        public readonly HashSet<string> Unreadable = new(StringComparer.Ordinal);

        public bool? SameContent(string kept, string other, CancellationToken stop) => Unreadable.Contains(kept) ? null : !Differs.Contains(kept);

        public ActResult Delete(PlannedFile file) => Act("delete", file);

        public ActResult Recycle(PlannedFile file) => Act("recycle", file);

        public ActResult Hold(PlannedFile file, string batchId, string drive) => Act($"hold {batchId} {drive}", file) is { Kind: ActKind.Done } r
            ? r with { HeldAt = $@"{drive}\Cetox Holding\{batchId}\x" } : Act("hold-again", file);

        private ActResult Act(string what, PlannedFile file)
        {
            if (what == "hold-again") return _last;
            Touched.Add(file.Path);
            Events.Add(what);
            if (Throw is { } ex) throw ex;
            _last = Answers.TryGetValue(file.Path, out var q) && q.Count > 0 ? q.Dequeue() : new ActResult(ActKind.Done);
            return _last;
        }

        private ActResult _last;
    }

    private static (ActionRunner Runner, Files Files, Log Log, List<int> Sleeps) Make(bool canWrite = true, bool canClose = true)
    {
        var files = new Files();
        var log = new Log(canWrite, canClose) { Events = files.Events };
        var sleeps = new List<int>();
        return (new ActionRunner(files, log, Guard, () => Now, sleeps.Add), files, log, sleeps);
    }

    // Requirement: DUP-05
    [Fact]
    public void A_duplicate_is_removed_only_while_the_copy_that_stays_is_still_there()
    {
        const string keep = @"C:\Users\someone\AppData\Local\Temp\keep.iso";
        var plan = Plan(2, RemoveWay.Permanent);
        plan = plan with { Files = [plan.Files[0] with { KeepCopy = keep }, plan.Files[1] with { KeepCopy = keep }] };
        var (runner, files, _, _) = Make();
        Assert.Equal(2, runner.Run(plan).Count(Outcome.Done));
        (runner, files, _, _) = Make();
        files.Missing.Add(keep); // someone removed the copy that stays meanwhile
        var result = runner.Run(plan);
        Assert.All(result.Files, r => Assert.Equal(Outcome.SkippedGuard, r.Outcome));
        Assert.Empty(files.Touched);
    }

    // Requirement: DUP-05
    [Fact]
    public void A_duplicate_stays_when_the_copy_that_stays_was_edited_meanwhile()
    {
        const string keep = @"C:\Users\someone\AppData\Local\Temp\keep.iso";
        var plan = Plan(1, RemoveWay.Permanent);
        plan = plan with { Files = [plan.Files[0] with { KeepCopy = keep }] };
        var (runner, files, _, _) = Make();
        files.Sizes[keep] = plan.Files[0].Size + 1; // no longer the same file
        Assert.Equal(Outcome.SkippedGuard, Assert.Single(runner.Run(plan).Files).Outcome);
        Assert.Empty(files.Touched);
    }

    /// <summary>Review D-05 (inbox 64): the copy that stays was edited to the same size: its bytes differ, so the other
    /// copy is no longer a duplicate and stays.</summary>
    [Fact]
    public void A_duplicate_stays_when_the_copy_that_stays_holds_other_bytes_of_the_same_size()
    {
        const string keep = @"C:\Users\someone\AppData\Local\Temp\keep.iso";
        var plan = Plan(1, RemoveWay.Permanent);
        plan = plan with { Files = [plan.Files[0] with { KeepCopy = keep }] };
        var (runner, files, _, _) = Make();
        files.Sizes[keep] = plan.Files[0].Size;
        files.Differs.Add(keep);
        var result = Assert.Single(runner.Run(plan).Files);
        Assert.Equal(Outcome.SkippedGuard, result.Outcome);
        Assert.Contains("same", Texts.English.ReasonWords(result.Reason!), StringComparison.Ordinal);
        Assert.Empty(files.Touched);
        files.Differs.Clear();
        files.Unreadable.Add(keep); // could not be compared: also stays, with its own reason
        var unread = Assert.Single(runner.Run(plan).Files);
        Assert.Equal(Outcome.SkippedGuard, unread.Outcome);
        Assert.Contains("could not be read", Texts.English.ReasonWords(unread.Reason!), StringComparison.Ordinal);
        Assert.Empty(files.Touched);
    }

    // Requirement: DUP-09
    [Fact]
    public void Leftovers_of_removed_programs_are_never_deleted_permanently()
    {
        var plan = Plan(1, RemoveWay.Permanent);
        plan = plan with { Files = [plan.Files[0] with { PlaceId = Cetox.Core.Cleanup.CleanupCatalog.Leftovers }] };
        var (runner, files, log, _) = Make();
        Assert.Throws<InvalidOperationException>(() => runner.Run(plan));
        Assert.Empty(files.Touched);
        Assert.Empty(log.Lines);
    }

    // Requirement: NEV-02
    [Fact]
    public void A_plan_that_would_remove_the_copy_that_stays_touches_nothing()
    {
        var plan = Plan(2, RemoveWay.Permanent);
        plan = plan with { Files = [plan.Files[0] with { KeepCopy = plan.Files[1].Path }, plan.Files[1]] };
        var (runner, files, log, _) = Make();
        Assert.Throws<InvalidOperationException>(() => runner.Run(plan));
        Assert.Empty(files.Touched);
        Assert.Empty(log.Lines);
    }

    [Fact]
    public void An_unconfirmed_batch_touches_nothing()
    {
        var (runner, files, log, _) = Make();
        Assert.Throws<InvalidOperationException>(() => runner.Run(Plan(3, RemoveWay.Permanent, confirmed: false)));
        Assert.Empty(files.Touched);
        Assert.Empty(log.Lines);
    }

    // Requirement: ACT-01
    [Fact]
    public void The_whole_list_is_logged_before_the_first_file()
    {
        var (runner, files, log, _) = Make();
        var result = runner.Run(Plan(3, RemoveWay.Permanent));
        Assert.Equal("log", files.Events[0]);
        Assert.Equal("log", files.Events[^1]);
        Assert.Equal(3, ActionLogFormat.Parse(log.Lines)[0].Files!.Count);
        Assert.True(result.LogComplete);
        Assert.Equal(3, result.Count(Outcome.Done));
    }

    // Requirement: ACT-01
    [Fact]
    public void No_log_no_action_for_example_on_a_full_disk()
    {
        var (runner, files, _, _) = Make(canWrite: false);
        var result = runner.Run(Plan(3, RemoveWay.Permanent));
        Assert.False(result.Started);
        Assert.Empty(files.Touched);
        Assert.All(result.Files, r => Assert.Equal(Outcome.Stopped, r.Outcome));
    }

    [Fact]
    public void A_closing_line_that_cannot_be_written_is_reported()
    {
        var (runner, _, _, _) = Make(canClose: false);
        var result = runner.Run(Plan(2, RemoveWay.Permanent));
        Assert.True(result.Started);
        Assert.False(result.LogComplete);
    }

    /// <summary>Owner's 0.5.1 test (inbox 26): a file that vanished meanwhile is "already gone", not an error.</summary>
    [Fact]
    public void A_file_gone_meanwhile_is_already_gone_and_a_changed_one_is_changed()
    {
        var (runner, files, _, _) = Make();
        var plan = Plan(3, RemoveWay.Permanent);
        files.Answers[plan.Files[0].Path] = new([new ActResult(ActKind.Gone)]);
        files.Answers[plan.Files[1].Path] = new([new ActResult(ActKind.Gone, "changed since the review")]);
        var result = runner.Run(plan);
        Assert.Equal(Outcome.SkippedGone, result.Files[0].Outcome);
        Assert.Equal(Outcome.SkippedChanged, result.Files[1].Outcome);
        Assert.Equal(Outcome.Done, result.Files[2].Outcome);
        // Gone before the first check: already gone, not "changed".
        var (runner2, files2, _, _) = Make();
        var plan2 = Plan(2, RemoveWay.Permanent);
        files2.GonePaths.Add(plan2.Files[0].Path);
        var result2 = runner2.Run(plan2);
        Assert.Equal(Outcome.SkippedGone, result2.Files[0].Outcome);
        Assert.DoesNotContain(plan2.Files[0].Path, files2.Touched);
    }

    [Fact]
    public void Files_changed_since_the_review_are_left_alone()
    {
        var (runner, files, _, _) = Make();
        var plan = Plan(3, RemoveWay.Permanent);
        files.ChangedPaths.Add(plan.Files[1].Path);
        var result = runner.Run(plan);
        Assert.Equal(Outcome.SkippedChanged, result.Files[1].Outcome);
        Assert.DoesNotContain(plan.Files[1].Path, files.Touched);
    }

    // Requirement: ACT-02
    [Fact]
    public void A_file_in_use_is_retried_twice_then_left_alone()
    {
        var (runner, files, _, sleeps) = Make();
        var plan = Plan(2, RemoveWay.Permanent);
        files.Answers[plan.Files[0].Path] = new([new(ActKind.InUse), new(ActKind.InUse), new(ActKind.InUse)]);
        files.Answers[plan.Files[1].Path] = new([new(ActKind.InUse), new(ActKind.Done)]);
        var result = runner.Run(plan);
        Assert.Equal(Outcome.SkippedInUse, result.Files[0].Outcome);
        Assert.Equal(Outcome.Done, result.Files[1].Outcome); // free on the second try
        Assert.Equal([200, 200], sleeps.ToArray()); // one wait for all of them, twice
    }

    [Fact]
    public void A_thousand_files_in_use_cost_two_short_waits_not_two_thousand()
    {
        var (runner, files, _, sleeps) = Make();
        var plan = Plan(1000, RemoveWay.Permanent);
        foreach (var f in plan.Files) files.Answers[f.Path] = new([new(ActKind.InUse), new(ActKind.InUse), new(ActKind.InUse)]);
        Assert.Equal(1000, runner.Run(plan).Count(Outcome.SkippedInUse));
        Assert.Equal(400, sleeps.Sum());
    }

    [Fact]
    public void A_full_holding_drive_stops_the_rest_untouched()
    {
        var (runner, files, _, _) = Make();
        var plan = Plan(4, RemoveWay.HoldingArea);
        files.Answers[plan.Files[1].Path] = new([new(ActKind.DiskFull, "D: is full")]);
        var result = runner.Run(plan);
        Assert.Equal([Outcome.Done, Outcome.SkippedNoRoom, Outcome.SkippedNoRoom, Outcome.SkippedNoRoom], result.Files.Select(f => f.Outcome).ToArray());
        Assert.Equal(2, files.Touched.Count);
        Assert.StartsWith(@"D:\Cetox Holding\b\", result.Files[0].HeldAt, StringComparison.Ordinal);
    }

    // Requirement: ACT-04
    [Fact]
    public void Stop_leaves_the_rest_alone()
    {
        var (runner, files, _, _) = Make();
        using var stop = new CancellationTokenSource();
        var plan = Plan(5, RemoveWay.RecycleBin);
        var result = runner.Run(plan, stop.Token, new SyncProgress(done => { if (done == 2) stop.Cancel(); }));
        Assert.Equal([Outcome.Done, Outcome.Done, Outcome.Stopped, Outcome.Stopped, Outcome.Stopped], result.Files.Select(f => f.Outcome).ToArray());
        Assert.Equal(2, files.Touched.Count);
    }

    [Fact]
    public void The_guard_stops_a_bad_entry_before_any_file_operation()
    {
        var (runner, files, _, _) = Make();
        var bad = new PlannedFile(@"C:\Users\someone\Documents\thesis.docx", 5, DateTime.UnixEpoch, "user-temp", @"C:\Users\someone\Documents");
        var plan = Plan(1, RemoveWay.Permanent) with { Files = [bad] };
        var result = runner.Run(plan);
        Assert.Equal(Outcome.SkippedGuard, Assert.Single(result.Files).Outcome);
        Assert.Empty(files.Touched);
    }

    [Fact]
    public void Windows_errors_become_failed_results_with_their_reason()
    {
        var (runner, files, _, _) = Make();
        files.Throw = new UnauthorizedAccessException("Access is denied.");
        var result = runner.Run(Plan(2, RemoveWay.Permanent));
        Assert.All(result.Files, r => { Assert.Equal(Outcome.Failed, r.Outcome); Assert.Equal("Access is denied.", r.Reason); });
    }

    [Fact]
    public void An_unexpected_error_stops_the_rest_of_the_batch()
    {
        var (runner, files, log, _) = Make();
        files.Throw = new ObjectDisposedException("handle");
        var result = runner.Run(Plan(3, RemoveWay.HoldingArea));
        Assert.Equal([Outcome.Failed, Outcome.Stopped, Outcome.Stopped], result.Files.Select(f => f.Outcome).ToArray());
        Assert.Single(files.Touched);
        Assert.True(result.LogComplete);
        Assert.Equal(2, log.Lines.Count);
    }

    /// <summary>Property test: with random answers, every planned file ends with exactly one outcome, and nothing that
    /// was not listed is ever touched.</summary>
    // Requirement: REV-02
    [Fact]
    public void Every_file_has_one_outcome_and_nothing_unlisted_is_touched()
    {
        var random = new Random(5);
        for (var round = 0; round < 200; round++)
        {
            var (runner, files, _, _) = Make();
            var plan = Plan(random.Next(0, 30), (RemoveWay)random.Next(0, 3));
            foreach (var f in plan.Files)
            {
                if (random.Next(6) == 0) files.ChangedPaths.Add(f.Path);
                files.Answers[f.Path] = new(Enumerable.Range(0, 3).Select(_ => new ActResult((ActKind)random.Next(0, 5), "x")));
            }
            var result = runner.Run(plan);
            Assert.Equal(plan.Files.Select(f => f.Path).ToArray(), result.Files.Select(r => r.Path).ToArray());
            Assert.True(files.Touched.All(t => plan.Files.Any(f => f.Path == t)), "only listed files are touched");
        }
    }

    private sealed class SyncProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value) => report(value);
    }
}

public sealed class HoldingModelTests
{
    private const string Id = "20261212-100000-ab12";
    private static readonly string Fingerprint = new('A', 64);

    private static HoldingManifest Sound(params HeldEntry[] files) => new(1, Id, "D:", new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero),
        HoldingManifest.Held, files.Length > 0 ? files : [new(@"C:\a\x.tmp", @"D:\Cetox Holding\S-1-5-21-1\" + Id + @"\files\C\a\x.tmp", 10, Fingerprint)]);

    [Fact]
    public void A_manifest_survives_a_round_trip_and_a_broken_one_is_not_trusted()
    {
        var m = Sound();
        var back = HoldingManifest.FromJson(m.ToJson());
        Assert.NotNull(back);
        Assert.Equal(m.BatchId, back!.BatchId);
        Assert.Equal(m.Files.Single(), back.Files.Single());
        Assert.Null(HoldingManifest.FromJson("{\"Version\":1,\"BatchId\":\"b1\""));           // cut short
        Assert.Null(HoldingManifest.FromJson(m.ToJson().Replace("\"Version\": 1", "\"Version\": 9", StringComparison.Ordinal))); // newer Cetox
    }

    /// <summary>Review 0.5, B1 and S1: a crafted or damaged list is refused as a whole and never throws.</summary>
    [Theory]
    [InlineData(@"{""Version"":1,""BatchId"":""20261212-100000-ab12"",""Drive"":""D:"",""State"":""held"",""Files"":[null]}")]
    [InlineData(@"{""Version"":1,""BatchId"":""20261212-100000-ab12"",""Drive"":""D:"",""State"":""held""}")]
    [InlineData(@"{""Version"":1,""BatchId"":""..\\..\\Users\\x"",""Drive"":""D:"",""State"":""held"",""Files"":[]}")]
    [InlineData(@"{""Version"":1,""BatchId"":""20261212-100000-ab12"",""Drive"":""D:\\x"",""State"":""held"",""Files"":[]}")]
    [InlineData(@"{""Version"":1,""BatchId"":""20261212-100000-ab12"",""State"":""held"",""Files"":[]}")]
    [InlineData(@"{""Version"":1,""BatchId"":""20261212-100000-ab12"",""Drive"":""D:"",""State"":""odd"",""Files"":[]}")]
    [InlineData(@"[1,2,3]")]
    [InlineData(@"null")]
    public void A_crafted_or_damaged_list_is_refused(string json) => Assert.Null(HoldingManifest.FromJson(json));

    [Theory]
    [InlineData(@"C:\a\..\Users\v\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup\x.exe")]
    [InlineData(@"\\server\share\x.exe")]
    [InlineData(@"C:\")]
    [InlineData(@"x.exe")]
    [InlineData(@"C:\a\file.txt:stream")]
    [InlineData(@"C:\a\x.tmp ")]
    [InlineData(@"c:\a\x.tmp")]
    public void A_list_with_a_path_that_is_not_plain_is_refused(string original)
    {
        Assert.NotNull(Sound(new HeldEntry(original, @"D:\h", 1, Fingerprint)).Problem());
        Assert.Null(HoldingManifest.FromJson(Sound(new HeldEntry(original, @"D:\h", 1, Fingerprint)).ToJson()));
    }

    [Fact]
    public void A_held_list_has_sound_fingerprints_and_no_file_twice()
    {
        Assert.Null(Sound().Problem());
        Assert.Null(Sound(new HeldEntry(@"C:\a\x.tmp", @"D:\h", 1)).Problem()); // listed, but Restore refuses it
        Assert.NotNull(Sound(new HeldEntry(@"C:\a\x.tmp", @"D:\h", 1, "not-hex")).Problem());
        Assert.NotNull(Sound(new HeldEntry(@"C:\a\x.tmp", @"D:\h", -1, Fingerprint)).Problem());
        Assert.NotNull(Sound(new HeldEntry(@"C:\a\x.tmp", @"D:\h", 1, Fingerprint), new HeldEntry(@"C:\A\X.TMP", @"D:\h2", 1, Fingerprint)).Problem());
        Assert.Null((Sound() with { State = HoldingManifest.Holding, Files = [new(@"C:\a\x.tmp", @"D:\h", 1)] }).Problem()); // before the move: no fingerprint yet
        Assert.Null(HoldingManifest.FromJson(new string(' ', HoldingManifest.MaxBytes + 1)));
    }

    [Fact]
    public void Leftovers_of_a_restore_are_recognised_by_name_only_for_their_file()
    {
        Assert.True(RestoreNames.IsNameFor(@"C:\a\cache.db", @"C:\a\cache.db"));
        Assert.True(RestoreNames.IsNameFor(@"C:\a\cache.db", @"C:\a\cache (restored).db"));
        Assert.True(RestoreNames.IsNameFor(@"C:\a\cache.db", @"C:\a\cache (restored 12).db"));
        Assert.False(RestoreNames.IsNameFor(@"C:\a\cache.db", @"C:\a\cache (restored x).db"));
        Assert.False(RestoreNames.IsNameFor(@"C:\a\cache.db", @"C:\a\cache2.db"));
        Assert.False(RestoreNames.IsNameFor(@"C:\a\cache.db", @"C:\a\other (restored).db"));
    }

    [Fact]
    public void A_restore_or_removal_without_its_closing_line_is_found()
    {
        var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        var restore = ActionLogFormat.Note("restore-started", Id, now, [@"C:\a\x.tmp"]);
        var closed = ActionLogFormat.Reconciled(Id, [], now, "restored");
        Assert.Single(ActionLogFormat.UnfinishedNotes([restore], "restore-started"));
        Assert.Empty(ActionLogFormat.UnfinishedNotes([restore, closed], "restore-started"));
        Assert.Single(ActionLogFormat.UnfinishedNotes([restore, closed, restore], "restore-started")); // a second restore, cut off
        Assert.Empty(ActionLogFormat.UnfinishedNotes([restore], "remove-started"));
    }

    [Fact]
    public void A_taken_name_gets_restored_and_a_number()
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { @"C:\a\cache.db", @"C:\a\cache (restored).db" };
        Assert.Equal(@"C:\a\cache (restored 2).db", RestoreNames.Free(@"C:\a\cache.db", taken.Contains));
        Assert.Equal(@"C:\a\free.db", RestoreNames.Free(@"C:\a\free.db", taken.Contains));
        Assert.Equal(@"C:\a.b\noext (restored)", RestoreNames.Free(@"C:\a.b\noext", _ => _ == @"C:\a.b\noext"));
    }

    [Fact]
    public void Restore_and_remove_notes_do_not_count_as_unfinished_batches()
    {
        var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        string[] lines = [ActionLogFormat.Note("restore-started", "b1", now, [@"C:\a\x.tmp"])];
        Assert.Empty(ActionLogFormat.Unfinished(lines));
    }
}

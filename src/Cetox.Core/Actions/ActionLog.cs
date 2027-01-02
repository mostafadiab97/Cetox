using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cetox.Core.Actions;

/// <summary>Where the action log lives (Windows: %LOCALAPPDATA%\Cetox\actions.log). Append writes one line and makes
/// sure it is on the disk before returning true; false means it could not (the runner then acts on nothing).</summary>
public interface IActionLog
{
    bool Append(string line);
    IReadOnlyList<string> ReadAll();
}

/// <summary>
/// The action log (FR-12, Q37 A): JSON lines, kept only on this PC, never copied into the report or the self-test.
/// Each batch writes "started" with every planned file before the first file is touched, and "finished" with every
/// result after the last one. A "started" without "finished" (crash, power cut) is reconciled at the next start and
/// gets a "reconciled" line.
/// </summary>
public static class ActionLogFormat
{
    public const int Version = 1;

    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public sealed record PlannedLine(string Path, long Size);
    public sealed record ResultLine(string Path, long Size, Outcome Outcome, string? Reason, string? Held);
    /// <param name="Group">For a part of a very large cleaning (HLD-12): the id of the whole.</param>
    /// <param name="Begun">When the restore or removal of the whole began; the same in all its lines.</param>
    public sealed record Line(int V, string Type, string Batch, DateTimeOffset Time, RemoveWay? Way = null, string? Drive = null,
        IReadOnlyList<PlannedLine>? Files = null, IReadOnlyList<ResultLine>? Results = null, string? Note = null,
        IReadOnlyList<string>? CopiedFolders = null, IReadOnlyList<ResultLine>? Folders = null,
        string? Group = null, DateTimeOffset? Begun = null);

    public static string Started(CleanupPlan plan, DateTimeOffset now) => JsonSerializer.Serialize(new Line(Version, "started", plan.Id, now,
        plan.Way, plan.HoldingDrive, plan.Files.Select(f => new PlannedLine(f.Path, f.Size)).ToList(),
        CopiedFolders: plan.Files.Select(f => f.CopyFolder).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList() is { Count: > 0 } c ? c : null, Group: plan.Group), Json);

    /// <summary>
    /// Why files were not done, for the log shown in Cetox (owner's 0.5.0 test, inbox 20): a count per reason in a
    /// fixed order, e.g. "in use by another program 18,600 · changed since the review 100 · Windows refused 9 (Access
    /// is denied. ×9)". For "Windows refused" and "left alone by Cetox" the most frequent reasons are named (two and three). Empty when every file was done.
    /// </summary>
    /// <param name="exists">For lines written before 0.9: a file Windows "could not find" is counted as already gone only
    /// when it really is not there now (a too-long path gives the same message while the file is still there).</param>
    public static string WhyLeft(TextSet t, IEnumerable<ResultLine> results, Func<string, bool>? exists = null)
    {
        var left = results.Where(r => r.Outcome != Outcome.Done)
            .Select(r => r.Outcome == Outcome.Failed && exists is not null && NotFound(r.Reason) && !exists(r.Path) ? r with { Outcome = Outcome.SkippedGone } : r)
            .ToList();
        var parts = new List<string>();
        foreach (var (these, outcome) in Enum.GetValues<Outcome>().Where(o => o != Outcome.Done)
                     .SelectMany(o => left.Where(r => r.Outcome == o).GroupBy(r => (Own(r), Open: r.Outcome == Outcome.Failed && Reasons.MayBeGone(r.Reason))).OrderBy(g => g.Key).Select(g => (g.ToList(), o))))
        {
            var own = Own(these[0]);
            var open = these[0] is { Outcome: Outcome.Failed } first && Reasons.MayBeGone(first.Reason);
            var part = open ? t.LogNotKnown(these.Count) : !own ? t.LogLeft(outcome, these.Count) : outcome == Outcome.Failed ? t.LogLeftByCetox(these.Count) : t.LogLeftKept(these.Count);
            if (outcome == Outcome.Failed)
            {
                var top = these.GroupBy(r => Short(r.Reason, t.LogNoReason)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(own ? 3 : 2)
                    .Select(g => string.Create(Texts.EnglishFormat, $"{g.Key} ×{g.Count():N0}"));
                part += " (" + string.Join("; ", top) + ")";
            }
            parts.Add(part);
        }
        return string.Join(" · ", parts);

        static bool Own(ResultLine r) => new FileResult(r.Path, r.Size, r.Outcome, r.Reason) is { KeptCopy: true } or { ByCetox: true };

        // Windows' messages often name the file ("Access to the path 'C:\…\a.tmp' is denied."): the quoted part is
        // dropped, so the same reason is counted once for all files (short review 0.5.1, 1).
        string Short(string? reason, string none)
        {
            var r = QuotedPart.Replace((reason is null ? none : t.ReasonWords(reason)).ReplaceLineEndings(" "), "'…'").Trim();
            return r.Length <= 80 ? r : r[..77] + "...";
        }
    }

    /// <summary>The log shown inside Cetox (no other program is started, L-01): one line per batch, newest first, at most 200.</summary>
    /// <param name="log">The log's lines.</param>
    public static string Summary(TextSet t, IEnumerable<string> log, Func<string, bool> exists)
    {
        var lines = Together(Each(log).Select(ForShowing).ToList());
        var started = lines.Where(l => l.Type == "started").GroupBy(l => l.Batch, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last(), StringComparer.Ordinal);
        // Notes that tell of something the user should know (review D-06, D-07): a recovery that failed, files left in a
        // holding folder, batches found again, a Recycle Bin that took fewer items, old drivers whose outcome is unknown.
        var closed = lines.Where(l => l.Type == "reconciled").Select(l => l.Batch).ToHashSet(StringComparer.Ordinal);
        var shown = lines.Where(l => l.Type is "finished" or "reconciled" or "startup-off" or "startup-on"
                || ShownNotes.Contains(l.Type) && !(l.Type == OldDrivers.Intention && closed.Contains(l.Batch)))
            .Reverse().Take(200).Select(l =>
        {
            if (ShownNotes.Contains(l.Type))
                return t.NoteLogLine(l.Time, l.Type, (l.Files ?? []).Select(f => f.Path).ToList());
            if (l.Type is "startup-off" or "startup-on") // startup apps turned off or on (FR-14): names only, no paths
            {
                var names = (l.Files ?? []).Select(f => f.Path).ToList();
                return t.StartupLogLine(l.Time, l.Type == "startup-on", names);
            }
            var results = l.Results ?? [];
            var what = l.Type == "finished" ? t.WayName(l.Way ?? RemoveWay.Permanent) : t.ReasonWords(l.Note ?? "");
            if (l.Type == "finished" && started.TryGetValue(l.Batch, out var s) && s.Drive is { } d) what += " " + d;
            var done = results.Count(r => r.Outcome == Outcome.Done);
            var why = WhyLeft(t, results, exists);
            return t.LogLine(l.Time, what, results.Count, string.Create(Texts.EnglishFormat, $"{done:N0} ✓ · {results.Count - done:N0} —") + (why.Length > 0 ? ": " + why : ""));
        }).ToList();
        return shown.Count == 0 ? t.LogEmpty : string.Join(Environment.NewLine, shown);
    }

    /// <summary>What the shown log needs of a line: a cleaning of 300,000 files would otherwise take a gigabyte to show (HLD-12).</summary>
    private static Line ForShowing(Line l) => l.Type switch
    {
        "started" or "restore-started" or "remove-started" => l with { Files = null, CopiedFolders = null },
        "finished" or "reconciled" => l with { Results = l.Results?.Select(r => r.Outcome == Outcome.Done ? DoneLine : r).ToList(), Folders = null },
        _ => l,
    };

    private static readonly ResultLine DoneLine = new("", 0, Outcome.Done, null, null);

    /// <summary>The closing lines of the parts of one cleaning, restore or removal as one line, at the place of the last (HLD-12).</summary>
    private static List<Line> Together(IReadOnlyList<Line> lines)
    {
        static (string, string, string?, DateTimeOffset?)? Key(Line l) => l is { Group: { } g, Type: "finished" or "reconciled" or "found-again" or "forgotten" } ? (g, l.Type, l.Note, l.Begun) : null;
        var all = lines.Where(l => Key(l) is not null).GroupBy(l => Key(l)!.Value).ToDictionary(g => g.Key, g => g.ToList());
        return lines.Where(l => Key(l) is not { } k || ReferenceEquals(all[k][^1], l))
            .Select(l => Key(l) is { } k && all[k].Count > 1 ? l with { Results = all[k].SelectMany(p => p.Results ?? []).ToList(), Files = all[k].SelectMany(p => p.Files ?? []).ToList() } : l).ToList();
    }

    /// <summary>Windows' "not found" messages (error 2 and 3), as stored by Cetox 0.5.</summary>
    private static bool NotFound(string? reason) => reason is not null
        && (reason.Contains("cannot find the path specified", StringComparison.OrdinalIgnoreCase)
            || reason.Contains("cannot find the file specified", StringComparison.OrdinalIgnoreCase));

    private static readonly System.Text.RegularExpressions.Regex QuotedPart = new("'[^']*'", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    public static string Finished(BatchResult result, DateTimeOffset now) => JsonSerializer.Serialize(new Line(Version, "finished", result.BatchId, now,
        result.Way, Results: Results(result.Files),
        Folders: result.Folders is { Count: > 0 } f ? f.Select(r => new ResultLine(r.Path, 0, r.Outcome, r.Reason, null)).ToList() : null, Group: result.Group), Json);

    /// <summary>Without the held place: it is worked out from the batch and the path, and would double a large line (HLD-12).</summary>
    private static List<ResultLine> Results(IReadOnlyList<FileResult> files) => files.Select(r => new ResultLine(r.Path, r.Size, r.Outcome, r.Reason, null)).ToList();

    public static string Reconciled(string batch, IReadOnlyList<FileResult> results, DateTimeOffset now, string note, string? group = null, DateTimeOffset? begun = null) => JsonSerializer.Serialize(
        new Line(Version, "reconciled", batch, now, Results: Results(results), Note: note, Group: group, Begun: begun), Json);

    /// <summary>Notes the in-app log shows (review D-06, D-07); the others are for people reading the file.</summary>
    public static readonly IReadOnlySet<string> ShownNotes = new HashSet<string>(StringComparer.Ordinal)
        { "recovery-failed", "holding-leftovers", "found-again", "forgotten", "recycle-check", OldDrivers.Intention };

    /// <summary>A note line ("restore-started", "remove-started", "found-again", …) listing paths or details.</summary>
    public static string Note(string type, string batch, DateTimeOffset now, IEnumerable<string> paths, string? group = null, DateTimeOffset? begun = null) => JsonSerializer.Serialize(
        new Line(Version, type, batch, now, Files: paths.Select(p => new PlannedLine(p, 0)).ToList(), Group: group, Begun: begun), Json);

    /// <summary>Lines that are not valid JSON (a line cut by a power cut) are skipped, never fatal.</summary>
    public static IReadOnlyList<Line> Parse(IEnumerable<string> lines) => Each(lines).ToList();

    private static IEnumerable<Line> Each(IEnumerable<string> lines)
    {
        foreach (var text in lines)
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            Line? line = null;
            try { line = JsonSerializer.Deserialize<Line>(text, Json); }
            catch (JsonException) { }
            if (line is not null) yield return line;
        }
    }

    /// <summary>"started" lines with neither "finished" nor "reconciled" after them: Cetox stopped mid-batch.</summary>
    public static IReadOnlyList<Line> Unfinished(IEnumerable<string> lines) => Unfinished(Parse(lines));

    /// <summary>Whether the next start needs this log: a cut-off batch, restore or removal is in it.</summary>
    public static bool AnyUnfinished(IEnumerable<string> lines)
    {
        var parsed = Each(lines).Select(l => l with { Files = null, Results = null, Folders = null, CopiedFolders = null }).ToList(); // only which, never what: the log can be large
        return Unfinished(parsed).Count > 0 || UnfinishedNotes(parsed, "restore-started").Count > 0 || UnfinishedNotes(parsed, "remove-started").Count > 0;
    }

    public static IReadOnlyList<Line> Unfinished(IReadOnlyList<Line> parsed)
    {
        var closed = parsed.Where(l => l.Type is "finished" or "reconciled").Select(l => l.Batch).ToHashSet(StringComparer.Ordinal);
        return parsed.Where(l => l.Type == "started" && !closed.Contains(l.Batch)).ToList();
    }

    /// <summary>"restore-started" or "remove-started" lines with no "reconciled" line for that batch after them: Cetox
    /// stopped while restoring or removing held files (review 0.5, finding 4).</summary>
    public static IReadOnlyList<Line> UnfinishedNotes(IEnumerable<string> lines, string type) => UnfinishedNotes(Parse(lines), type);

    public static IReadOnlyList<Line> UnfinishedNotes(IReadOnlyList<Line> parsed, string type)
    {
        var open = new List<Line>();
        var closedLater = new HashSet<string>(StringComparer.Ordinal); // one pass from the end (second review, 4)
        for (var i = parsed.Count - 1; i >= 0; i--)
        {
            var l = parsed[i];
            if (l.Type == "reconciled") closedLater.Add(l.Batch);
            else if (l.Type == type && !closedLater.Contains(l.Batch)) open.Add(l);
        }
        open.Reverse();
        return open;
    }

    /// <summary>
    /// What happened to each file of an unfinished batch, from what is on the disk now: for the holding area, a held copy
    /// means it was held, also when a file with the old name is there again (its program made a new one: both stay,
    /// second review D-07); the original still there means it was not touched; neither means it was removed (deleted, put
    /// in the Recycle Bin, or removed by someone else meanwhile). A place Cetox may not look into (an administrator's
    /// folder) gives "not known", never "removed" (D-11).
    /// </summary>
    /// <param name="exists">Null when Windows does not let Cetox see whether the file is there.</param>
    public static IReadOnlyList<FileResult> Reconcile(Line started, Func<string, bool?> exists, Func<string, string?> heldPathOf)
    {
        var results = new List<FileResult>();
        foreach (var f in started.Files ?? [])
        {
            var there = exists(f.Path);
            if (started.Way == RemoveWay.HoldingArea && heldPathOf(f.Path) is { } held && exists(held) == true)
                results.Add(new FileResult(f.Path, f.Size, Outcome.Done, there == true ? Reasons.HeldNameTaken : null, held));
            else results.Add(there switch
            {
                true => new FileResult(f.Path, f.Size, Outcome.Stopped, Reasons.StoppedBeforeFile),
                false => new FileResult(f.Path, f.Size, Outcome.Done, Reasons.RemovedBeforeStop),
                null => new FileResult(f.Path, f.Size, Outcome.Failed, Reasons.StoppedNotSeen),
            });
        }
        return results;
    }
}

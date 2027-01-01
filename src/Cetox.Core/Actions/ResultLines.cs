namespace Cetox.Core.Actions;

/// <summary>
/// What the result sheet says after a batch, a restore or a removal. In Core since 0.16.0 (review S-02), so its rules are
/// tested without a window.
/// </summary>
public static class ResultLines
{
    /// <summary>The lines of the result sheet, in order: what went, what stayed and why, the copied folders, the space
    /// Windows measured, and what else the user should know.</summary>
    /// <param name="notStarted">Why nothing was started; then nothing else of the batch is said.</param>
    /// <param name="freed">Per drive, how much more is free now than before (asked only when the batch ran).</param>
    public static List<string> Sheet(TextSet t, CleanupPlan plan, BatchResult? result, string? notStarted,
        IEnumerable<(string Drive, long Bytes)> freed, IEnumerable<string> extra)
    {
        var lines = new List<string>();
        if (notStarted is not null) lines.Add(notStarted);
        else if (result is { Started: false }) lines.Add(t.NotStartedLog);
        else if (result is not null)
        {
            var done = result.Count(Outcome.Done);
            var size = SizeFormat.Bytes(result.Bytes(Outcome.Done));
            lines.Add(result.Way switch
            {
                RemoveWay.HoldingArea => t.ResultHeld(done, size, plan.HoldingDrive ?? ""),
                RemoveWay.RecycleBin => t.ResultRecycled(done, size),
                _ => t.ResultDeleted(done, size),
            });
            lines.AddRange(result.LeftLines(t)); // "not where the list says" apart from "changed" (R-05)
            lines.AddRange(CopiedFolders(t, plan, result));
            lines.AddRange(freed.Select(f => t.FreedMeasured(f.Drive, f.Bytes)));
            if (!result.LogComplete) lines.Add(t.LogIncomplete);
        }
        lines.AddRange(extra);
        return lines;
    }

    /// <summary>The heading of the result sheet.</summary>
    /// <param name="brokeOff">An error ended the cleaning on the way: files may have gone before it.</param>
    public static string Heading(TextSet t, BatchResult? result, string? notStarted, bool brokeOff = false) =>
        brokeOff ? t.ResultHeadingStopped
        : notStarted is not null || result is null or { Started: false } ? t.ResultHeadingNothing
        : result.Count(Outcome.Stopped) > 0 ? t.ResultHeadingStopped
        : result.Files.Any(f => f.NotKnown) ? t.ResultHeadingNotKnown
        : result.Files.Count > 0 && result.Count(Outcome.Done) == 0 ? t.ResultHeadingNothing
        : t.ResultHeading;

    /// <summary>Everything planned went, and nothing else is worth a look: the tick on the result.</summary>
    public static bool AllWent(BatchResult? result, string? notStarted, IReadOnlyCollection<string> extra) =>
        notStarted is null && result is { Started: true, LogComplete: true } && extra.Count == 0
        && result.Files.All(f => f.Outcome == Outcome.Done) && (result.Folders ?? []).All(f => f.Outcome == Outcome.Done);

    /// <summary>Per copied folder (inbox 49): how many of its files went, its empty folders, and why anything stayed.</summary>
    public static IEnumerable<string> CopiedFolders(TextSet t, CleanupPlan plan, BatchResult result)
    {
        foreach (var copy in plan.Files.Where(f => f.CopyFolder is not null).GroupBy(f => f.CopyFolder!, StringComparer.OrdinalIgnoreCase))
        {
            var paths = copy.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var mine = result.Files.Where(r => paths.Contains(r.Path)).ToList();
            bool Under(FileResult f) => string.Equals(f.Path, copy.Key, StringComparison.OrdinalIgnoreCase)
                || f.Path.StartsWith(copy.Key + "\\", StringComparison.OrdinalIgnoreCase);
            var folders = (result.Folders ?? []).Where(Under).ToList();
            var why = ActionLogFormat.WhyLeft(t, mine.Select(r => new ActionLogFormat.ResultLine(r.Path, r.Size, r.Outcome, r.Reason, r.HeldAt)));
            yield return t.CopiedFolderResult(copy.Key, mine.Count(r => r.Outcome == Outcome.Done), mine.Count,
                folders.Count(f => f.Outcome == Outcome.Done), folders.Count(f => f.Outcome != Outcome.Done), why);
        }
    }

    /// <summary>"Show which": one line per file and folder with what happened and why, what stayed first.</summary>
    public static List<string> Which(TextSet t, BatchResult result, bool problemsOnly) =>
        result.Files.Select(f => (f, Folder: false)).Concat((result.Folders ?? []).Select(f => (f, Folder: true)))
            .Where(x => !problemsOnly || x.f.Outcome != Outcome.Done)
            .OrderBy(x => x.f.Outcome == Outcome.Done)
            .Select(x => $"{(x.f.Outcome == Outcome.Done ? t.WayName(result.Way) : BatchResult.LeftWord(t, x.f))}   {x.f.Path}"
                + (x.Folder ? "\\   (" + t.EmptyFolder + ")" : "") + (x.f.Reason is { } r ? "   (" + t.ReasonWords(r) + ")" : ""))
            .ToList();

    /// <summary>The result line of a restore or removal; "nothing done" when the log line could not be written first.</summary>
    public static string Said(TextSet t, IReadOnlyList<FileResult> results, Func<int, int, string> text) =>
        results.Count > 0 && results.All(r => r is { Outcome: Outcome.Stopped, Reason: Reasons.Log })
            ? t.NotStartedLog
            : text(results.Count(r => r.Outcome == Outcome.Done), results.Count(r => r.Outcome != Outcome.Done));
}

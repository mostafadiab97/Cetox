namespace Cetox.Core.Actions;

public enum ActKind
{
    Done,
    /// <summary>Open in another program (a sharing violation).</summary>
    InUse,
    /// <summary>Not there any more, or not the same file.</summary>
    Gone,
    /// <summary>The holding drive is full.</summary>
    DiskFull,
    Failed,
    /// <summary>Stop was pressed while a file was being copied; its original is untouched.</summary>
    Stopped,
}

public readonly record struct ActResult(ActKind Kind, string? Reason = null, string? HeldAt = null, string? Sha256 = null);

/// <summary>The file operations the runner needs; Windows implements them with documented APIs (Cetox.Windows),
/// tests with fakes. None of them may touch anything but the one file it is given.</summary>
public interface IFileActions
{
    /// <summary>Still the file the user reviewed: there, same size, same changed time, and no link or junction anywhere
    /// between its place folder and the file.</summary>
    bool Unchanged(PlannedFile file);

    /// <summary>Whether the file is not there any more (then it is "already gone", not "changed").</summary>
    bool Gone(PlannedFile file) => false;

    /// <summary>Whether a file is there (the copy of a duplicate that stays).</summary>
    bool Exists(string path) => true;

    /// <summary>The size of a file now, or null when not known (used for the copy of a duplicate that stays).</summary>
    long? SizeOf(string path) => null;

    /// <summary>Whether two files hold exactly the same bytes now (the copy that stays and the copy about to go; review
    /// D-05, inbox 64): a copy edited since the review, even to the same size, is no longer a duplicate. Null: could not
    /// be compared (unreadable, or stopped). An implementation that does not compare answers null, so the file stays.</summary>
    bool? SameContent(string kept, string other, CancellationToken stop) => null;

    ActResult Delete(PlannedFile file);

    ActResult Recycle(PlannedFile file);

    /// <summary>Copy into the batch's holding folder on <paramref name="drive"/>, check the copy, then delete the
    /// original through the same open handle. Any failure before the delete leaves the original untouched.</summary>
    ActResult Hold(PlannedFile file, string batchId, string drive);

    /// <summary>A copied folder after its files (inbox 49): its folders that are empty now, deepest first, each with the
    /// delete that only works on an empty folder (whatever the batch's way: an empty folder holds nothing to undo; held
    /// batches list them so a restore makes them again). Only folders that held one of <paramref name="planned"/> or
    /// whose twin is in <paramref name="keptFolder"/> (the copy that stays); a folder that holds anything, or that was not
    /// part of the copy, stays. Links are never followed.</summary>
    IReadOnlyList<FileResult> RemoveEmptyFolders(string folder, string keptFolder, IReadOnlySet<string> planned) => [];
}

/// <summary>
/// Runs a confirmed batch (0.5 plan, section 3). For each listed file, in order: Stop pressed → left alone; the safety
/// guard; the "still the same file" check; the chosen way. Files in use are tried again together after the last file,
/// twice with one short wait each (L-03): a program with 1,000 open files costs one wait, not 1,000.
/// Before the first file the log line with the whole list is written; if it cannot be written, nothing is touched
/// (L-04). Every file ends with exactly one outcome, and the closing log line records them all.
/// </summary>
public sealed class ActionRunner(IFileActions files, IActionLog log, SafetyGuard guard, Func<DateTimeOffset>? clock = null, Action<int>? sleep = null)
{
    public const int InUseRetries = 2;
    public const int RetryMilliseconds = 200;

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.Now);
    private readonly Action<int> _sleep = sleep ?? Thread.Sleep;

    /// <summary>Writes the line with the whole list of a plan. False: it could not be written, nothing may be touched (ACT-01).</summary>
    public bool Begin(CleanupPlan plan)
    {
        using (Diagnostics.PartTimes.Time("log")) return log.Append(ActionLogFormat.Started(plan, _clock()));
    }

    /// <param name="begun"><see cref="Begin"/> was called for this plan (a cleaning in several parts writes all lists first).</param>
    /// <param name="broken">An unknown error ended an earlier part of the same cleaning: every file of this one is left alone.</param>
    public BatchResult Run(CleanupPlan plan, CancellationToken stop = default, IProgress<int>? progress = null, bool begun = false, bool broken = false)
    {
        if (!plan.Confirmed) throw new InvalidOperationException("A batch runs only after the user confirmed it on the review sheet.");
        if (plan.Way == RemoveWay.HoldingArea && string.IsNullOrEmpty(plan.HoldingDrive))
            throw new InvalidOperationException("A holding-area batch needs its drive.");
        if (plan.Way == RemoveWay.Permanent && plan.Files.Any(f => f.PlaceId is Cleanup.CleanupCatalog.Leftovers or AdminCatalog.ProgramLeftovers))
            throw new InvalidOperationException("Leftovers of removed programs are never deleted permanently (Q46 A).");
        if (DuplicateRules.RemovesAKeptCopy(plan.Files))
            throw new InvalidOperationException("A plan may never remove a copy that is meant to stay (Q45 A).");
        Diagnostics.Diag.Info("batch", $"{plan.Id}: start, {plan.Way}, {plan.Files.Count:N0} files, {plan.Bytes:N0} bytes, "
            + $"{plan.Files.Select(f => f.PlaceId).Distinct().Count()} places, {plan.Files.Count(f => f.CopyFolder is not null):N0} in copied folders");
        var times = Diagnostics.PartTimes.Start();
        var written = begun || Begin(plan);
        if (!written)
        {
            Diagnostics.Diag.Problem("batch", $"{plan.Id}: not started, the action log could not be written");
            return BatchResult.NotStarted(plan);
        }

        var results = new List<FileResult>(plan.Files.Count);
        var full = false;
        var ended = broken ? Reasons.BatchBroken : null;
        foreach (var f in plan.Files)
        {
            results.Add(ended is null ? Try(f) : new(f.Path, f.Size, Outcome.Stopped, ended));
            if (ended is null) progress?.Report(results.Count);
        }
        for (var round = 0; round < InUseRetries && ended is null && !stop.IsCancellationRequested; round++)
        {
            var open = Enumerable.Range(0, results.Count).Where(i => results[i].Outcome == Outcome.SkippedInUse).ToList();
            if (open.Count == 0) break;
            _sleep(RetryMilliseconds);
            foreach (var i in open)
            {
                if (ended is not null || stop.IsCancellationRequested) break; // these stay "in use"
                results[i] = Try(plan.Files[i]);
            }
        }

        FileResult Try(PlannedFile f)
        {
            try
            {
                return One(plan, f, stop, ref full);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Diagnostics.Diag.Problem("batch", $"{plan.Id}: unexpected error at {Diagnostics.Diag.P(f.Path)}", ex);
                // Something Cetox did not expect: this file is reported, and the rest of the batch is left alone, so an
                // unknown fault can never run on through the list (never fail silently).
                ended = Reasons.BatchBroken;
                return new(f.Path, f.Size, Outcome.Failed, ex.Message);
            }
        }

        var folders = new List<FileResult>();
        if (ended is null)
        {
            var done = results.Where(r => r.Outcome == Outcome.Done).Select(r => r.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var copy in plan.Files.Where(f => f.CopyFolder is not null).GroupBy(f => f.CopyFolder!, StringComparer.OrdinalIgnoreCase))
            {
                if (stop.IsCancellationRequested) break;
                if (!copy.Any(f => done.Contains(f.Path))) continue; // nothing of it went: its folders stay as they are
                if (guard.RefuseFolder(copy.First() with { Path = copy.Key, Size = 0 }) is { } why)
                {
                    folders.Add(new(copy.Key, 0, Outcome.SkippedGuard, why));
                    continue;
                }
                // The copy that stays, from a file's twin; a copied folder without one is never emptied.
                if (copy.FirstOrDefault(f => f.KeepCopy is not null && f.Path.Length > copy.Key.Length && f.KeepCopy.Length > f.Path.Length - copy.Key.Length) is not { } sample)
                {
                    folders.Add(new(copy.Key, 0, Outcome.SkippedGuard, Reasons.NoCopyNamed));
                    continue;
                }
                var kept = sample.KeepCopy![..^(sample.Path.Length - copy.Key.Length)];
                try { folders.AddRange(files.RemoveEmptyFolders(copy.Key, kept, copy.Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase))); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
                {
                    folders.Add(new(copy.Key, 0, Outcome.Failed, ex.Message)); // never fail silently
                }
            }
        }
        var result = new BatchResult(plan.Id, plan.Way, results, Started: true, LogComplete: false, folders, plan.Group) { Broken = ended is not null };
        using (Diagnostics.PartTimes.Time("log")) result = result with { LogComplete = log.Append(ActionLogFormat.Finished(result, _clock())) };
        Diagnostics.Diag.Info("batch", $"{plan.Id}: {times.Finish()}");
        // What happened, in the diagnostic log: counts per outcome, the first files left with their reason, the folders.
        Diagnostics.Diag.Info("batch", $"{plan.Id}: finished; " + string.Join(", ", Enum.GetValues<Outcome>()
            .Where(o => result.Count(o) > 0).Select(o => $"{o} {result.Count(o):N0}")) + (result.LogComplete ? "" : "; closing log line not written"));
        // Files left because of Stop are one line with their number, not a line each (inbox 104).
        if (result.Count(Outcome.Stopped) is > 0 and var stoppedFiles && ended is null) Diagnostics.Diag.Info("batch", $"{plan.Id}: Stop: {stoppedFiles:N0} files left where they are");
        foreach (var f in results.Where(r => r.Outcome is not (Outcome.Done or Outcome.Stopped)).Take(200))
            Diagnostics.Diag.Problem("batch", $"{plan.Id}: {f.Outcome} {Diagnostics.Diag.P(f.Path)}" + (f.Reason is { } why ? ": " + why : ""));
        foreach (var f in folders)
            Diagnostics.Diag.Info("batch", $"{plan.Id}: folder {f.Outcome} {Diagnostics.Diag.P(f.Path)}" + (f.Reason is { } why ? ": " + why : ""));
        if (ended is not null) Diagnostics.Diag.Problem("batch", $"{plan.Id}: {ended}");
        return result;
    }

    private FileResult One(CleanupPlan plan, PlannedFile f, CancellationToken stop, ref bool full)
    {
        if (stop.IsCancellationRequested) return new(f.Path, f.Size, Outcome.Stopped);
        if (full) return new(f.Path, f.Size, Outcome.SkippedNoRoom, Reasons.HoldingFull);
        if (guard.Refuse(f) is { } why) return new(f.Path, f.Size, Outcome.SkippedGuard, why);
        if (f.KeepCopy is { } keep && !files.Exists(keep)) // checked again just before acting: one copy always stays
            return new(f.Path, f.Size, Outcome.SkippedGuard, Reasons.KeeperGone);
        if (f.KeepCopy is { } kept && files.SizeOf(kept) is { } keptSize && keptSize != f.Size) // edited since the review (review 0.9, 10)
            return new(f.Path, f.Size, Outcome.SkippedGuard, Reasons.KeeperChanged);
        if (f.KeepCopy is { } same) // same size, other bytes: no longer a duplicate (D-05)
        {
            bool? equal;
            using (Diagnostics.PartTimes.Time("compare with the copy that stays")) equal = files.SameContent(same, f.Path, stop);
            if (stop.IsCancellationRequested) return new(f.Path, f.Size, Outcome.Stopped);
            if (equal is null) return new(f.Path, f.Size, Outcome.SkippedGuard, Reasons.KeeperUnread);
            if (equal == false) return new(f.Path, f.Size, Outcome.SkippedGuard, Reasons.KeeperDiffers);
        }
        ActResult r;
        try
        {
            bool unchanged;
            using (Diagnostics.PartTimes.Time("check")) unchanged = files.Unchanged(f);
            if (!unchanged) return new(f.Path, f.Size, files.Gone(f) ? Outcome.SkippedGone : Outcome.SkippedChanged);
            r = plan.Way switch
            {
                RemoveWay.Permanent => files.Delete(f),
                RemoveWay.RecycleBin => files.Recycle(f),
                _ => files.Hold(f, plan.Id, plan.HoldingDrive!),
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            r = new ActResult(ActKind.Failed, ex.Message); // never fail silently: the reason goes on the result card
        }
        switch (r.Kind)
        {
            case ActKind.Done: return new(f.Path, f.Size, Outcome.Done, null, r.HeldAt, r.Sha256);
            // Gone without a reason: not found any more (already gone); with one: changed since the review.
            case ActKind.Gone: return new(f.Path, f.Size, r.Reason is null ? Outcome.SkippedGone : Outcome.SkippedChanged, r.Reason);
            case ActKind.DiskFull:
                full = true;
                return new(f.Path, f.Size, Outcome.SkippedNoRoom, r.Reason ?? Reasons.HoldingFull);
            case ActKind.Failed: return new(f.Path, f.Size, Outcome.Failed, r.Reason);
            case ActKind.Stopped: return new(f.Path, f.Size, Outcome.Stopped, r.Reason);
            default: return new(f.Path, f.Size, Outcome.SkippedInUse, r.Reason);
        }
    }
}

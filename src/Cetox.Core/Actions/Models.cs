namespace Cetox.Core.Actions;

/// <summary>How a batch is removed (FR-11, P-001): the user picks one per batch; one is pre-selected (D-040, D-044).</summary>
public enum RemoveWay
{
    /// <summary>Moved to Cetox's holding area on another fixed drive: restorable for the kept days, space on C: freed now.</summary>
    HoldingArea,
    /// <summary>Windows' Recycle Bin: restorable from Windows; space comes free when the bin is emptied.</summary>
    RecycleBin,
    /// <summary>Deleted at once. Never pre-selected.</summary>
    Permanent,
}

/// <summary>One file of a batch, exactly as the user saw it in the review list.</summary>
/// <param name="Path">Full Windows path.</param>
/// <param name="Size">Bytes at review time.</param>
/// <param name="ChangedUtc">Last write time (UTC) at review time.</param>
/// <param name="PlaceId">The catalog place it belongs to.</param>
/// <param name="Root">The place's folder: the file must lie strictly inside it.</param>
/// <param name="UserChose">The user ticked this very file (their own files, FR-15): the guard then lets it be taken from
/// their personal folders, never from system or Cetox folders.</param>
/// <param name="KeepCopy">For a duplicate: the copy that stays (Q45 A). The file is touched only while that copy is
/// still there, and a plan may never remove a copy that is meant to stay.</param>
/// <param name="CopyFolder">For a file of a copied folder the user chose as a whole (inbox 49): that folder. After the
/// batch, its folders left empty are removed too, and only folders that are empty then.</param>
public sealed record PlannedFile(string Path, long Size, DateTime ChangedUtc, string PlaceId, string Root, bool UserChose = false, string? KeepCopy = null,
    string? CopyFolder = null);

/// <summary>
/// A batch: the files the user saw listed and the way chosen. Nothing outside <see cref="Files"/> is ever touched.
/// <see cref="Confirmed"/> is set only by the review sheet's action button; the runner refuses anything else.
/// </summary>
/// <param name="KeepDays">Days the holding area keeps this batch at least (leftovers of uninstalled apps: 30, Q46 A).</param>
/// <param name="Group">For a part of a very large cleaning: the id of the whole (<see cref="HoldingParts"/>).</param>
public sealed record CleanupPlan(string Id, RemoveWay Way, string? HoldingDrive, IReadOnlyList<PlannedFile> Files,
    DateTimeOffset Made, bool Confirmed = false, int? KeepDays = null, string? Group = null)
{
    public long Bytes => Files.Sum(f => f.Size);

    /// <summary>A short id: date and time plus four random hex digits, safe as a folder name.</summary>
    public static string NewId(DateTimeOffset now) =>
        now.UtcDateTime.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-" +
        Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(2)).ToLowerInvariant();
}

/// <summary>What happened to one file. Every planned file ends with exactly one (never fail silently).</summary>
public enum Outcome
{
    /// <summary>Removed in the chosen way (held, in the Recycle Bin or deleted).</summary>
    Done,
    /// <summary>Different from the review (size, time, now a link): left alone.</summary>
    SkippedChanged,
    /// <summary>Open in another program after two short retries: left alone, never forced (L-03).</summary>
    SkippedInUse,
    /// <summary>Refused by the safety guard: a bug in Cetox if it ever happens; left alone and reported.</summary>
    SkippedGuard,
    /// <summary>The holding drive became full: this and the rest of the batch left alone (L-04).</summary>
    SkippedNoRoom,
    /// <summary>The user pressed Stop before this file: left alone.</summary>
    Stopped,
    /// <summary>Windows refused for another reason (given): left alone as far as Cetox can tell.</summary>
    Failed,
    /// <summary>The file was not there any more when Cetox reached it (its own program removed it): nothing to do, not an
    /// error (owner's 0.5.1 test, inbox 26).</summary>
    SkippedGone,
}

/// <param name="Sha256">For a file moved to the holding area: the SHA-256 (hex) of the copy Cetox checked, kept in Cetox's
/// own list so that a restore puts back exactly that content (review 0.5, B1).</param>
public sealed record FileResult(string Path, long Size, Outcome Outcome, string? Reason = null, string? HeldAt = null, string? Sha256 = null)
{
    /// <summary>The reason given when the file Windows opened is not at the listed place (a link, a network folder or a
    /// substituted drive). Kept as "changed since the review" in the log, so an older Cetox still reads it; shown with
    /// its own words (review R-05).</summary>
    public const string ElsewhereReason = Reasons.Elsewhere;

    /// <summary>The same reason as Cetox 0.15 and older wrote it to the log: a sentence, not a key.</summary>
    private const string OldElsewhereReason = "its real place is not the listed one (a link, a network folder or a substituted drive)";

    /// <summary>A copy left alone because the copy that stays is gone, changed or unreadable: an ordinary thing, unlike a real
    /// refusal of the safety check, although the log keeps one word for both (an older Cetox reads it; inbox 158).</summary>
    public bool KeptCopy => Outcome == Outcome.SkippedGuard && Reason is Reasons.KeeperGone or Reasons.KeeperChanged or Reasons.KeeperUnread or Reasons.KeeperDiffers;

    /// <summary>Cetox itself left it alone and says why; Windows refused nothing (inbox 160).</summary>
    public bool ByCetox => Outcome == Outcome.Failed && Reasons.IsKey(Reason) && !NotKnown && Reasons.Split(Reason!).Key != Reasons.BinCode;

    /// <summary>It may be gone, or nobody can say: its own line, never "left alone" (NEV-06).</summary>
    public bool NotKnown => Outcome == Outcome.Failed && Reasons.MayBeGone(Reason);

    public bool Elsewhere => Outcome == Outcome.SkippedChanged && Reason is ElsewhereReason or OldElsewhereReason;
}

/// <summary>The result of a batch. <see cref="LogComplete"/> is false when the closing log line could not be written
/// (the user is told; the opening line with the full list was written before the first file).</summary>
/// <param name="Folders">Folders of copied folders that were empty after the batch and removed (Done), or that Cetox
/// could not remove (with the reason). Never a folder that still held anything.</param>
public sealed record BatchResult(string BatchId, RemoveWay Way, IReadOnlyList<FileResult> Files, bool Started, bool LogComplete,
    IReadOnlyList<FileResult>? Folders = null, string? Group = null)
{
    /// <summary>An unknown error ended the batch: nothing else may run after it.</summary>
    public bool Broken { get; init; }

    public int Count(Outcome o) => Files.Count(f => f.Outcome == o);

    /// <summary>One line per reason something was left alone; "not where the list says" apart from "changed" (R-05).</summary>
    public IEnumerable<string> LeftLines(TextSet t)
    {
        foreach (var o in Enum.GetValues<Outcome>().Where(o => o != Outcome.Done))
        {
            var n = Files.Count(f => f.Outcome == o && !f.Elsewhere && !f.KeptCopy && !f.ByCetox && !f.NotKnown);
            if (n > 0) yield return t.ResultLeft(o, n);
        }
        if (Files.Count(f => f.KeptCopy) is var kept and > 0) yield return t.ResultLeftKept(kept);
        if (Files.Where(f => f.ByCetox).ToList() is { Count: > 0 } own)
            yield return t.ResultLeftByCetox(own.Count, Why(own));
        if (Files.Where(f => f.NotKnown).ToList() is { Count: > 0 } open) yield return t.ResultNotKnown(open.Count, Why(open));
        if (Files.Count(f => f.Elsewhere) is var away and > 0) yield return t.ResultLeftElsewhere(away);

        string Why(List<FileResult> files) => string.Join("; ", files.GroupBy(f => f.Reason!, StringComparer.Ordinal).OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal).Take(3).Select(g => t.ReasonWords(g.Key)));
    }

    /// <summary>The short word for one file's result, for "Show which".</summary>
    public static string LeftWord(TextSet t, FileResult f) =>
        (f.Elsewhere ? t.ResultLeftElsewhere(1) : f.KeptCopy ? t.ResultLeftKept(1) : f.ByCetox ? t.ResultLeftByCetox(1, "") : f.NotKnown ? t.ResultNotKnown(1, "") : t.ResultLeft(f.Outcome, 1)).Split(':')[0];
    public long Bytes(Outcome o) => Files.Where(f => f.Outcome == o).Sum(f => f.Size);

    /// <summary>Nothing was done because the opening log line could not be written (for example a full disk).</summary>
    public static BatchResult NotStarted(CleanupPlan plan) =>
        new(plan.Id, plan.Way, plan.Files.Select(f => new FileResult(f.Path, f.Size, Outcome.Stopped, Reasons.Log)).ToList(), Started: false, LogComplete: false);
}

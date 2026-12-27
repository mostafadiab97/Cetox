using Cetox.Core.Reports;
using Cetox.Core.Startup;
using Cetox.Core.Status;

namespace Cetox.Core.Overview;

public enum FindingLevel { Info, Attention, Problem }

public enum FindingTarget { Space, Startup, Running, Status, Cleanup }

/// <summary>One card in "Worth a look" (D-028): a fact as the title, one plain sentence why it matters, and the page
/// that shows more. <see cref="Argument"/> is the folder to scan for a <see cref="FindingTarget.Space"/> card.
/// <see cref="SecondAction"/>: a second button that scans <see cref="Argument"/> on Space (the low-space card, whose
/// first button leads to cleaning, review F-05).</summary>
public sealed record Finding(FindingLevel Level, string Title, string Detail, FindingTarget Target, string Action, string? Argument,
    string? SecondAction = null);

/// <summary>Decides what the Overview points out. Facts only, most important first, never a score (product rule).</summary>
public static class Findings
{
    public const int MostShown = 3;

    /// <summary>From this many enabled startup programs on, the Overview mentions them (a typical new PC has 3 to 5).</summary>
    public const int StartupNoticeFrom = 6;

    public static IReadOnlyList<Finding> Build(TextSet t, IReadOnlyList<DriveFacts> drives, IReadOnlyList<StartupItem>? startup,
        IReadOnlyList<StatusCheck>? status = null, IReadOnlyList<Cetox.Core.Cleanup.CleanupItem>? cleanup = null,
        int warnPercent = Cetox.Core.Watch.SpaceWarning.DefaultPercent, Cetox.Core.Watch.SpaceHistory? history = null, DateTimeOffset? now = null,
        IReadOnlyList<Cetox.Core.Actions.HeldBatch>? expiredHeld = null, int heldDays = Cetox.Core.Actions.HoldingExpiry.DefaultDays)
    {
        var list = new List<Finding>();
        // Held batches past their days (Q36 A): pointed out first, removed only after one click on Clean up.
        if (expiredHeld is { Count: > 0 })
            list.Add(new Finding(FindingLevel.Attention, t.FindingHeldTitle(expiredHeld.Count),
                t.FindingHeldDetail(SizeFormat.Bytes(expiredHeld.Sum(b => b.Bytes)), heldDays), FindingTarget.Cleanup, t.ReviewAction, null));
        if (history is not null)
        {
            // Early warning (FR-02): free space falling fast, before the drive is below the warning level.
            foreach (var d in drives.Where(d => !Cetox.Core.Watch.SpaceWarning.IsBelow(d, warnPercent)))
                if (history.Dropped(d.Name, now ?? DateTimeOffset.Now) is { } lost && lost >= Cetox.Core.Watch.SpaceHistory.DropWarn)
                    list.Add(new Finding(FindingLevel.Attention, t.FindingDropTitle(d.Name, SizeFormat.Bytes(lost)), t.FindingDropDetail,
                        FindingTarget.Space, t.ScanDrive(d.Name), d.Name + "\\"));
        }
        if (cleanup is not null && Cetox.Core.Cleanup.CleanupSummary.ByRisk(cleanup)[Cetox.Core.Cleanup.CleanupRisk.Safe] is var safe
            && safe >= Cetox.Core.Cleanup.CleanupSummary.WorthMentioning)
            list.Add(new Finding(FindingLevel.Info, t.FindingCleanupTitle(SizeFormat.Bytes(safe)), t.FindingCleanupDetail, FindingTarget.Cleanup, t.ReviewAction, null));
        if (status is not null)
        {
            // One card for the whole Windows status page, led by its most serious line.
            var (attention, problems) = StatusPageModel.Count(status);
            var worst = status.Where(c => c.State is CheckState.Problem).Concat(status.Where(c => c.State is CheckState.Attention)).FirstOrDefault();
            if (worst is not null)
                list.Add(new Finding(problems > 0 ? FindingLevel.Problem : FindingLevel.Attention, t.FindingStatusTitle(problems, attention),
                    $"{worst.Title}: {worst.Summary}", FindingTarget.Status, t.OpenAction, null));
        }
        foreach (var d in drives.Where(d => Cetox.Core.Watch.SpaceWarning.IsBelow(d, warnPercent)).OrderBy(d => d.PercentFree))
        {
            list.Add(new Finding(FindingLevel.Attention,
                t.FindingLowSpaceTitle(d.Name, SizeFormat.Bytes(d.FreeBytes!.Value), SizeFormat.Bytes(d.TotalBytes!.Value), d.PercentFree!.Value),
                t.FindingLowSpaceDetail(warnPercent), FindingTarget.Cleanup, t.SeeWhatCanBeCleaned, d.Name + "\\", t.ScanDrive(d.Name)));
        }
        var enabled = startup?.Count(s => s.Enabled) ?? 0;
        if (enabled >= StartupNoticeFrom)
            list.Add(new Finding(FindingLevel.Info, t.FindingStartupTitle(enabled), t.FindingStartupDetail, FindingTarget.Startup, t.ReviewAction, null));
        // Within a level, a full drive first: it is what makes the PC heavy now. And the card that leads to freeing space
        // is never the one that is cut: without another way there, it takes the last place (second review F-25).
        var ordered = list.OrderByDescending(f => f.Level).ThenByDescending(f => f.SecondAction is not null).ToList();
        var shown = ordered.Take(MostShown).ToList();
        if (ordered.Skip(MostShown).FirstOrDefault(f => f.Target == FindingTarget.Cleanup && f.Argument is null) is { } clean
            && !shown.Any(f => f.Target == FindingTarget.Cleanup) && shown[^1].Level != FindingLevel.Problem) shown[^1] = clean;
        return shown;
    }
}

/// <summary>What the Overview's card says when no finding is listed (inbox 64, U-01): a green "nothing to look at"
/// only after the Windows status was read; while it is read, a neutral line; when it failed, that it failed.</summary>
public enum NothingState { Hidden, Reading, NotRead, Partly, Fine }

public static class NothingCard
{
    /// <param name="someUnknown">The status was read, but at least one check could not be (devices, event logs …):
    /// then not green either (helper review 0.13 b, 9).</param>
    public static NothingState Of(int findings, bool statusRead, bool statusFailed, bool someUnknown = false) =>
        findings > 0 ? NothingState.Hidden : statusFailed ? NothingState.NotRead : !statusRead ? NothingState.Reading
        : someUnknown ? NothingState.Partly : NothingState.Fine;
}

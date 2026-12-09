using Cetox.Core.Reports;
using Cetox.Core.Startup;

namespace Cetox.Core.Overview;

public enum FindingLevel { Info, Attention, Problem }

public enum FindingTarget { Space, Startup, Running, Status }

/// <summary>One card in "Worth a look" (D-028): a fact as the title, one plain sentence why it matters, and the page
/// that shows more. <see cref="Argument"/> is the folder to scan for a <see cref="FindingTarget.Space"/> card.</summary>
public sealed record Finding(FindingLevel Level, string Title, string Detail, FindingTarget Target, string Action, string? Argument);

/// <summary>Decides what the Overview points out. Facts only, most important first, never a score (product rule).</summary>
public static class Findings
{
    public const int MostShown = 3;

    /// <summary>From this many enabled startup programs on, the Overview mentions them (a typical new PC has 3 to 5).</summary>
    public const int StartupNoticeFrom = 6;

    public static IReadOnlyList<Finding> Build(TextSet t, IReadOnlyList<DriveFacts> drives, IReadOnlyList<StartupItem>? startup)
    {
        var list = new List<Finding>();
        foreach (var d in drives.Where(HealthReport.IsLow).OrderBy(d => d.PercentFree))
        {
            list.Add(new Finding(FindingLevel.Attention,
                t.FindingLowSpaceTitle(d.Name, SizeFormat.Bytes(d.FreeBytes!.Value), SizeFormat.Bytes(d.TotalBytes!.Value), d.PercentFree!.Value),
                t.FindingLowSpaceDetail, FindingTarget.Space, t.ScanDrive(d.Name), d.Name + "\\"));
        }
        var enabled = startup?.Count(s => s.Enabled) ?? 0;
        if (enabled >= StartupNoticeFrom)
            list.Add(new Finding(FindingLevel.Info, t.FindingStartupTitle(enabled), t.FindingStartupDetail, FindingTarget.Startup, t.ReviewAction, null));
        return list.OrderByDescending(f => f.Level).Take(MostShown).ToList();
    }
}

using System.Globalization;
using System.Text;
using Cetox.Core.Processes;
using Cetox.Core.Space;
using Cetox.Core.Startup;

namespace Cetox.Core.Reports;

/// <summary>Everything a report can hold; parts not measured yet are null and are left out.</summary>
public sealed record ReportInput(
    string AppVersion,
    DateTimeOffset Time,
    WindowsFacts Windows,
    IReadOnlyList<DriveFacts> Drives,
    SpaceScanResult? Scan,
    IReadOnlyList<StartupItem>? Startup,
    IReadOnlyList<AppUsage>? Running,
    string? UserProfile,
    bool HideFileNames = false,
    IReadOnlyList<Cetox.Core.Status.StatusCheck>? Status = null);

/// <summary>
/// The text behind "Copy report". Built only from what it is given: no PC name or user name, and the user's own folder
/// appears as %USERPROFILE% (P-002), because it is pasted into chats and tickets.
/// </summary>
public static class HealthReport
{
    public const double LowSpacePercent = 10.0;

    public static string Build(TextSet t, ReportInput input)
    {
        var sb = new StringBuilder();
        sb.AppendLine(t.ReportTitle);
        sb.AppendLine($"{t.ReportVersion}: {input.AppVersion}");
        sb.AppendLine($"{t.ReportTime}: {input.Time.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture)}");
        sb.AppendLine();

        // For a ticket: what needs attention comes first, so IT sees it without reading everything (FR-22).
        var flagged = input.Drives.Where(IsLow).Select(d => $"  [{t.StateAttention}] {d.Name} {DriveLine(t, d)}")
            .Concat((input.Status ?? []).Where(c => c.State is Cetox.Core.Status.CheckState.Problem or Cetox.Core.Status.CheckState.Attention)
                .OrderBy(c => c.State == Cetox.Core.Status.CheckState.Problem ? 0 : 1)
                .Select(c => StatusLine(t, c)))
            .ToList();
        sb.AppendLine(t.ReportSummaryHeading);
        if (flagged.Count == 0) sb.AppendLine($"  {t.ReportNothingFlagged}");
        foreach (var line in flagged) sb.AppendLine(line);
        sb.AppendLine();

        var w = input.Windows;
        sb.AppendLine(t.WindowsHeading);
        sb.AppendLine($"  {t.EditionLabel}: {WindowsNaming.FriendlyName(w.ProductName, w.Build) ?? t.Unknown}");
        sb.AppendLine($"  {t.VersionLabel}: {w.DisplayVersion ?? t.Unknown}");
        sb.AppendLine($"  {t.BuildLabel}: {WindowsNaming.FullBuild(w.Build, w.UpdateRevision) ?? t.Unknown}");
        sb.AppendLine();

        sb.AppendLine(t.DrivesHeading);
        foreach (var d in input.Drives)
        {
            sb.Append($"  {d.Name} {DriveLine(t, d)}");
            if (IsLow(d)) sb.Append($"  ! {t.LowSpaceWarning}");
            sb.AppendLine();
        }
        sb.AppendLine();

        if (input.Status is { Count: > 0 } status)
        {
            // Every check with its state in words; lines that name the company keep only the state (P-002).
            sb.AppendLine(t.StatusHeading);
            foreach (var c in status)
                sb.AppendLine(StatusLine(t, c));
            sb.AppendLine();
        }

        if (input.Scan is { } scan)
        {
            var root = scan.Root;
            sb.AppendLine($"{t.ReportScanOf(PathPrivacy.Mask(root.FullPath, input.UserProfile))}: {SizeFormat.Bytes(root.Size)}");
            sb.AppendLine($"  {t.ScanDone(root.FileCount, root.FolderCount, scan.Elapsed.TotalSeconds)}");
            if (scan.Cancelled) sb.AppendLine($"  {t.ScanStopped}");
            if (scan.UnreadableFolders > 0) sb.AppendLine($"  {t.UnreadableNote(scan.UnreadableFolders)}");
            if (root.CloudOnlySize > 0) sb.AppendLine($"  {t.CloudOnlyNote(SizeFormat.Bytes(root.CloudOnlySize))}");
            sb.AppendLine($"  {t.ReportTopFolders}:");
            foreach (var n in root.Children.Take(10))
                sb.AppendLine($"    {SizeFormat.Bytes(n.Size),10}  {PathPrivacy.Mask(n.FullPath, input.UserProfile)}");
            sb.AppendLine($"  {t.BiggestFilesHeading}:");
            foreach (var f in scan.BiggestFiles.Take(10))
                sb.AppendLine($"    {SizeFormat.Bytes(f.Size),10}  {PathPrivacy.Mask(Path.Join(f.FolderPath, input.HideFileNames ? PathPrivacy.HiddenName(t, f.Name) : f.Name), input.UserProfile)}");
        }
        else
        {
            sb.AppendLine(t.ReportNoScan);
        }
        sb.AppendLine();

        if (input.Startup is { } startup)
        {
            sb.AppendLine($"{t.NavStartup}: {t.StartupSummary(startup.Count(s => s.Enabled), startup.Count)}");
            foreach (var s in startup.OrderByDescending(s => s.Enabled).ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            {
                var scope = s.Scope == StartupScope.ThisUser ? t.ScopeThisUser : t.ScopeAllUsers;
                var state = s.Enabled ? t.StateOn : t.StateOff;
                var missing = s.FileExists ? "" : $" ({t.FileMissing})";
                sb.AppendLine($"  [{state}] {s.Name} — {s.Publisher ?? t.Unknown} — {scope}{missing}");
            }
            sb.AppendLine();
        }

        if (input.Running is { } running)
        {
            sb.AppendLine(t.RunningHeading);
            foreach (var a in running.Take(10))
            {
                var cpu = a.CpuUnknown ? t.Unknown : a.CpuPercent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
                sb.AppendLine($"  {SizeFormat.Bytes(a.PrivateBytes),10}  {cpu,7}  {a.Name} ×{a.ProcessCount}");
            }
        }
        return sb.ToString();
    }

    /// <summary>One status line of the report: state, check, summary and the note for IT; private lines keep only the
    /// state (they name the company).</summary>
    public static string StatusLine(TextSet t, Cetox.Core.Status.StatusCheck c) =>
        c.Private ? $"  [{StateWord(t, c.State)}] {c.Title}"
        : $"  [{StateWord(t, c.State)}] {c.Title}: {c.Summary}" + (c.ReportNote is null ? "" : $" ({c.ReportNote})");

    public static string StateWord(TextSet t, Cetox.Core.Status.CheckState s) => s switch
    {
        Cetox.Core.Status.CheckState.Fine => t.StateFine,
        Cetox.Core.Status.CheckState.Attention => t.StateAttention,
        Cetox.Core.Status.CheckState.Problem => t.StateProblem,
        _ => t.StateUnknown,
    };

    public static bool IsLow(DriveFacts d) => d.PercentFree is { } p && p < LowSpacePercent;

    public static string DriveLine(TextSet t, DriveFacts d) =>
        d.Error is not null || d.TotalBytes is null || d.FreeBytes is null || d.PercentFree is null
            ? t.DriveUnreadable
            : t.FreeOfTotal(SizeFormat.Bytes(d.FreeBytes.Value), SizeFormat.Bytes(d.TotalBytes.Value), d.PercentFree.Value);
}

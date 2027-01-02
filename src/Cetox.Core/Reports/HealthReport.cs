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
    IReadOnlyList<Cetox.Core.Status.StatusCheck>? Status = null,
    IReadOnlyList<Cetox.Core.Cleanup.CleanupItem>? Cleanup = null,
    bool CleanupStopped = false,
    MemoryFacts? Memory = null,
    string? PcName = null,
    IReadOnlyList<Cetox.Core.Hardware.Advice>? Advice = null,
    bool DuplicatesLeftOut = false,
    IReadOnlyList<StartupSource>? StartupUnread = null,
    string? UserName = null,
    string? MachineName = null)
{
    /// <summary>A startup entry's name without the account and the PC: programs name their scheduled tasks after both
    /// ("Updater-PC-alex", "…-S-1-5-21-…"), and the report never shows them (NEV-07, REP-02).</summary>
    public string StartupName(TextSet t, StartupItem item) => Diagnostics.DiagnosticMask.Mask(t, item.Name, UserProfile, UserName, MachineName);
}

/// <summary>Physical memory: installed and still available (review F-10).</summary>
public sealed record MemoryFacts(long Total, long Available)
{
    public long Used => Math.Max(0, Total - Available);
}

/// <summary>
/// The text behind "Copy report". Built only from what it is given: no PC name or user name, and the user's own folder
/// appears as %USERPROFILE% (P-002), because it is pasted into chats and tickets.
/// </summary>
public static class HealthReport
{
    public const double LowSpacePercent = 10.0;

    /// <summary>The report as text. Same sections and facts as the PDF (<see cref="ReportOutline"/>, review F-10),
    /// including the action log when it is given.</summary>
    public static string Build(TextSet t, ReportInput input, IReadOnlyList<string>? log = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine(t.ReportTitle);
        sb.AppendLine(Texts.EnglishFormat, $"{t.ReportVersion}: {input.AppVersion}");
        sb.AppendLine(Texts.EnglishFormat, $"{t.ReportTime}: {input.Time.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture)}");
        if (PcNameLine(t, input) is { } pc) sb.AppendLine(pc); // only when the user ticked it (Q60 A)
        sb.AppendLine();

        // For a ticket: what needs attention comes first, so IT sees it without reading everything (FR-22).
        var flagged = input.Drives.Where(IsLow).Select(d => $"  [{t.StateAttention}] {d.Name} {DriveLine(t, d)}")
            .Concat((input.Status ?? []).Where(c => c.State is Cetox.Core.Status.CheckState.Problem or Cetox.Core.Status.CheckState.Attention)
                .OrderBy(c => c.State == Cetox.Core.Status.CheckState.Problem ? 0 : 1)
                .Select(c => StatusLine(t, c)))
            .ToList();
        sb.AppendLine(t.ReportSummaryHeading);
        if (flagged.Count == 0) sb.AppendLine(Texts.EnglishFormat, $"  {t.ReportNothingFlagged}");
        foreach (var line in flagged) sb.AppendLine(line);
        sb.AppendLine();

        var w = input.Windows;
        sb.AppendLine(t.WindowsHeading);
        sb.AppendLine(Texts.EnglishFormat, $"  {t.EditionLabel}: {WindowsNaming.FriendlyName(w.ProductName, w.Build) ?? t.Unknown}");
        sb.AppendLine(Texts.EnglishFormat, $"  {t.VersionLabel}: {w.DisplayVersion ?? t.Unknown}");
        sb.AppendLine(Texts.EnglishFormat, $"  {t.BuildLabel}: {WindowsNaming.FullBuild(w.Build, w.UpdateRevision) ?? t.Unknown}");
        sb.AppendLine(Texts.EnglishFormat, $"  {MemoryLine(t, input.Memory)}");
        sb.AppendLine();

        sb.AppendLine(t.DrivesHeading);
        foreach (var d in input.Drives)
        {
            sb.Append(Texts.EnglishFormat, $"  {d.Name} {DriveLine(t, d)}");
            if (IsLow(d)) sb.Append(Texts.EnglishFormat, $"  ! {t.LowSpaceWarning}");
            sb.AppendLine();
        }
        sb.AppendLine();

        if (input.Advice is { Count: > 0 } advice)
        {
            sb.AppendLine(t.AdviceHeading);
            foreach (var a in advice) sb.AppendLine(Texts.EnglishFormat, $"  [{t.AdviceWord(a.Kind)}] {Labelled(a.Title, a.Text)}");
            sb.AppendLine();
        }

        // A look stopped before the first place reported gives an empty list: the heading and the "stopped" line still
        // show, so the report never leaves the section out without a word (review 0.4, finding 5).
        if (input.Cleanup is { } cleanup)
        {
            // Sizes per place; for "your files" the biggest entries, with the user folder masked and names hidden on request.
            sb.AppendLine(t.CleanupReportHeading);
            if (input.CleanupStopped) sb.AppendLine(t.CleanupReportStopped);
            if (input.DuplicatesLeftOut) sb.AppendLine(Texts.EnglishFormat, $"  {t.DuplicatesNotLookedAt}");
            foreach (var item in cleanup.Where(i => !i.IsEmpty || i.Linked > 0 || i.FoldersNotRead > 0).OrderBy(i => i.Location.Risk).ThenByDescending(i => i.Bytes))
            {
                var name = t.CleanupPlaces.TryGetValue(item.Location.Id, out var words) ? words.Name : item.Location.Id;
                var size = item.NotReadable ? t.SizeNotReadable : $"{SizeFormat.Bytes(item.Bytes)} ({t.FileCountText(item.Files)}){(item.LimitReached ? "; " + t.DuplicateLimitShort : "")}";
                sb.AppendLine(Texts.EnglishFormat, $"  [{t.RiskWord(item.Location.Risk)}] {name}: {size}");
                if (item.Linked > 0) sb.AppendLine(Texts.EnglishFormat, $"      {t.LinkedPlace(item.Linked)}");
                if (item.FoldersNotRead > 0) sb.AppendLine(Texts.EnglishFormat, $"      {t.FoldersNotRead(item.FoldersNotRead)}");
                if (item.Location.Group != Cetox.Core.Cleanup.CleanupGroup.YourFiles) continue;
                foreach (var e in item.Entries.Where(e => e.Size is not null).Take(5))
                {
                    var amount = e.Copies is { } c ? t.CopiesLine(c, SizeFormat.Bytes(e.Size!.Value)) : SizeFormat.Bytes(e.Size!.Value);
                    sb.AppendLine(Texts.EnglishFormat, $"      {amount,12}  {PathPrivacy.Shown(t, e.Path, input.UserProfile, input.HideFileNames, folder: PathPrivacy.ListsFolders(item.Location))}");
                }
            }
            sb.AppendLine();
        }
        else
        {
            // Results live only while Cetox is open; say so instead of leaving the section out without a word.
            sb.AppendLine(t.CleanupReportNotLooked);
            sb.AppendLine();
        }

        if (input.Status is { Count: > 0 } status)
        {
            // Every check with its state in words; lines that name the company keep only the state (P-002).
            sb.AppendLine(t.StatusHeading);
            foreach (var c in status)
                sb.AppendLine(StatusLine(t, c));
            sb.AppendLine();
        }
        else if (input.Status is null) // an empty reading (the Example PC) has nothing to say
        {
            sb.AppendLine(t.StatusHeading);
            sb.AppendLine(Texts.EnglishFormat, $"  {t.ReportStatusNotChecked}");
            sb.AppendLine();
        }

        if (input.Scan is { } scan)
        {
            var root = scan.Root;
            sb.AppendLine(Texts.EnglishFormat, $"{t.ReportScanOf(PathPrivacy.Shown(t, root.FullPath, input.UserProfile, input.HideFileNames, folder: true))}: {SizeFormat.Bytes(root.Size)}");
            sb.AppendLine(Texts.EnglishFormat, $"  {t.ScanDone(root.FileCount, root.FolderCount, scan.Elapsed.TotalSeconds)}");
            if (scan.Cancelled) sb.AppendLine(Texts.EnglishFormat, $"  {t.ScanStopped}");
            if (scan.UnreadableFolders > 0) sb.AppendLine(Texts.EnglishFormat, $"  {t.UnreadableNote(scan.UnreadableFolders)}");
            if (scan.OddNames > 0) sb.AppendLine(Texts.EnglishFormat, $"  {t.OddNamesNote(scan.OddNames)}");
            if (root.CloudOnlySize > 0) sb.AppendLine(Texts.EnglishFormat, $"  {t.CloudOnlyNote(SizeFormat.Bytes(root.CloudOnlySize))}");
            sb.AppendLine(Texts.EnglishFormat, $"  {t.ReportTopFolders}:");
            // A stopped scan has not reached some folders: leave those 0-byte rows out (owner, 0.2.0 report).
            foreach (var n in root.Children.Where(c => c.Size > 0 || !scan.Root.Incomplete).Take(10))
                sb.AppendLine(Texts.EnglishFormat, $"    {SizeFormat.Bytes(n.Size),10}  {PathPrivacy.Shown(t, n.FullPath, input.UserProfile, input.HideFileNames, folder: true)}");
            sb.AppendLine(Texts.EnglishFormat, $"  {t.BiggestFilesHeading}:");
            foreach (var f in scan.BiggestFiles.Take(10))
                sb.AppendLine(Texts.EnglishFormat, $"    {SizeFormat.Bytes(f.Size),10}  {PathPrivacy.Shown(t, Path.Join(f.FolderPath, f.Name), input.UserProfile, input.HideFileNames)}");
        }
        else
        {
            sb.AppendLine(t.ReportNoScan);
        }
        sb.AppendLine();

        if (input.Startup is { } startup)
        {
            sb.AppendLine(Texts.EnglishFormat, $"{t.NavStartup}: {t.StartupSummary(startup.Count(s => s.Enabled), startup.Count)}");
            foreach (var s in startup.OrderByDescending(s => s.Enabled).ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            {
                var scope = s.Scope == StartupScope.ThisUser ? t.ScopeThisUser : t.ScopeAllUsers;
                var state = !s.StateKnown ? t.StateUnknown : s.Enabled ? t.StateOn : t.StateOff;
                var missing = s.FileExists ? "" : $" ({t.FileMissing})";
                sb.AppendLine(Texts.EnglishFormat, $"  [{state}] {input.StartupName(t, s)} — {s.Publisher ?? t.StartupKind(s.Source) ?? t.Unknown} — {scope}{missing}");
            }
            if (input.StartupUnread is { Count: > 0 } unread) sb.AppendLine(Texts.EnglishFormat, $"  {t.StartupUnread(unread)}");
            sb.AppendLine();
        }

        if (input.Running is { } running)
        {
            sb.AppendLine(t.RunningHeading);
            foreach (var a in running.Take(10))
            {
                var cpu = a.CpuUnknown ? t.Unknown : a.CpuPercent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
                sb.AppendLine(Texts.EnglishFormat, $"  {SizeFormat.Bytes(a.PrivateBytes),10}  {a.Name} ×{a.ProcessCount} · {t.ReportCpu} {cpu}"); // as in the PDF
            }
            sb.AppendLine();
        }

        if (log is not null)
        {
            // The action log, as in the PDF (review F-10): the user folder masked wherever it appears.
            sb.AppendLine(t.ReportLogHeading);
            foreach (var line in log.Count == 0 ? [t.LogEmpty] : log.Take(100))
                sb.AppendLine(Texts.EnglishFormat, $"  {MaskAnywhere(line, input.UserProfile)}");
        }
        return sb.ToString();
    }

    /// <summary>
    /// The action log as the reports show it (helper review 0.13, 1): hidden the way "Copy diagnostic log" hides it —
    /// every path shortened, file names, other accounts, the account number (SID), the work OneDrive's company name,
    /// e-mail addresses, the user name and the PC name — because the report may be pasted where anyone can read it.
    /// </summary>
    public static string[] MaskLog(TextSet t, string log, string? userProfile, string? userName, string? machineName) =>
        Diagnostics.DiagnosticMask.Mask(t, log, userProfile, userName, machineName)
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>A log line holds paths inside a sentence: the user folder is masked wherever it appears.</summary>
    public static string MaskAnywhere(string line, string? userProfile) => string.IsNullOrEmpty(userProfile) ? line
        : line.Replace(userProfile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);

    /// <summary>Q60 A: the PC's name, only when the user ticked "Include the PC name" (off by default).</summary>
    public static string? PcNameLine(TextSet t, ReportInput input) => input.PcName is { Length: > 0 } pc ? $"{t.ReportPcName}: {pc}" : null;

    public static string MemoryLine(TextSet t, MemoryFacts? m) =>
        m is { Total: > 0 } ? t.ReportMemory(SizeFormat.Bytes(m.Used), SizeFormat.Bytes(m.Total)) : t.ReportMemoryUnknown;

    /// <summary>One status line of the report: state, check, summary and the note for IT; private lines keep only the
    /// state (they name the company).</summary>
    public static string StatusLine(TextSet t, Cetox.Core.Status.StatusCheck c) =>
        c.Private ? $"  [{StateWord(t, c.State)}] {c.Title}"
        : $"  [{StateWord(t, c.State)}] {Labelled(c.Title, c.Summary)}" + (c.ReportNote is null ? "" : $" ({c.ReportNote})");

    /// <summary>"label: text"; a label that ends with a drive ("on D:") has its colon already (inbox 124).</summary>
    public static string Labelled(string label, string text) => label.EndsWith(':') ? $"{label} {text}" : $"{label}: {text}";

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

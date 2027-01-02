using System.Globalization;
using Cetox.Core.Hardware;
using Cetox.Core.Status;
using Cetox.Core.Startup;

namespace Cetox.Core.Reports;

/// <summary>One line of a report card; <see cref="State"/> gives it the status colour, icon and word.</summary>
public sealed record ReportLine(string Text, CheckState? State = null, string? Figure = null);

/// <summary>A card: a small heading (optional) and its lines.</summary>
public sealed record ReportCard(string? Title, IReadOnlyList<ReportLine> Lines);

/// <summary>One area of the report (Windows status, drives, …), a chapter of the PDF with its own entry in the contents.</summary>
public sealed record ReportSection(string Id, string Title, IReadOnlyList<ReportCard> Cards);

/// <summary>The whole report as structure, for the PDF (inbox 42); the text report stays for tickets.</summary>
public sealed record ReportDocument(string Title, string Version, string Time, ReportCard Summary, IReadOnlyList<ReportSection> Sections)
{
    /// <summary>Every piece of text in the document (privacy tests read this).</summary>
    public IEnumerable<string> AllText() =>
        new[] { Title, Version, Time }.Concat(Summary.Lines.SelectMany(l => new[] { l.Text, l.Figure }))
            .Concat(Sections.SelectMany(s => s.Cards.SelectMany(c => c.Lines.SelectMany(l => new[] { l.Text, l.Figure }).Prepend(c.Title)).Prepend(s.Title)))
            .OfType<string>();

    /// <summary>Whether a name in the report has signs the PDF's font lacks or cannot join (Chinese, Thai, Arabic, emoji, …):
    /// they come out as empty boxes or in the wrong order, so the PDF says so (review R-15). The text report holds them all.</summary>
    public bool HasSignsThePdfCannotShow() => AllText().SelectMany(s => s.EnumerateRunes()).Any(r => !InPdf(r.Value));

    /// <summary>Latin, Greek and Cyrillic, the signs of ordinary text, and ✓, which the PDF writes as "+".</summary>
    private static bool InPdf(int sign) => sign is < 0x0530 or (>= 0x1E00 and < 0x2400) or 0x2713;
}

/// <summary>
/// The report as sections and cards, built from the same input and with the same privacy as the text report: the user's
/// own folder appears as %USERPROFILE%, never a PC or user name, and "hide file and folder names" hides those too.
/// </summary>
public static class ReportOutline
{
    public static ReportDocument Build(TextSet t, ReportInput input, IReadOnlyList<string>? log = null)
    {
        string Folder(string path) => PathPrivacy.Shown(t, path, input.UserProfile, input.HideFileNames, folder: true);
        // A log line holds paths inside a sentence: the user folder is masked wherever it appears.
        string MaskAnywhere(string line) => HealthReport.MaskAnywhere(line, input.UserProfile);
        string File(string folder, string name) => PathPrivacy.Shown(t, Path.Join(folder, name), input.UserProfile, input.HideFileNames);

        var flagged = input.Drives.Where(HealthReport.IsLow).Select(d => new ReportLine($"{d.Name} {HealthReport.DriveLine(t, d)}", CheckState.Attention))
            .Concat((input.Status ?? []).Where(c => c.State is CheckState.Problem or CheckState.Attention)
                .OrderBy(c => c.State == CheckState.Problem ? 0 : 1).Select(c => StatusLine(t, c)))
            .ToList();
        if (flagged.Count == 0) flagged.Add(new ReportLine(t.ReportNothingFlagged, CheckState.Fine));
        var summary = new ReportCard(t.ReportSummaryHeading, flagged);

        var sections = new List<ReportSection>();
        var w = input.Windows;
        var windowsCard = new ReportCard(t.WindowsHeading,
        [
            .. HealthReport.PcNameLine(t, input) is { } pc ? [new ReportLine(pc)] : Array.Empty<ReportLine>(),
            new ReportLine($"{t.EditionLabel}: {WindowsNaming.FriendlyName(w.ProductName, w.Build) ?? t.Unknown}"),
            new ReportLine($"{t.VersionLabel}: {w.DisplayVersion ?? t.Unknown}"),
            new ReportLine($"{t.BuildLabel}: {WindowsNaming.FullBuild(w.Build, w.UpdateRevision) ?? t.Unknown}"),
            new ReportLine(HealthReport.MemoryLine(t, input.Memory)),
        ]);
        var status = input.Status is { Count: > 0 } checks
            ? checks.GroupBy(c => c.Area).Select(g => new ReportCard(t.ReportAreaName(g.Key.ToString()), g.Select(c => StatusLine(t, c)).ToList())).ToList()
            : input.Status is null ? [new ReportCard(null, [new ReportLine(t.ReportStatusNotChecked)])] : [];
        sections.Add(new ReportSection("windows", t.StatusHeading, [windowsCard, .. status]));

        sections.Add(new ReportSection("drives", t.DrivesHeading, input.Drives.Select(d => new ReportCard(d.Name,
            [new ReportLine(HealthReport.DriveLine(t, d), HealthReport.IsLow(d) ? CheckState.Attention : d.Error is null ? CheckState.Fine : CheckState.Unknown)])).ToList()));
        if (input.Advice is { Count: > 0 } advice)
            sections.Add(new ReportSection("advice", t.AdviceHeading, [new ReportCard(null, advice.Select(a => new ReportLine(HealthReport.Labelled(a.Title, a.Text), HardwareAdvisor.State(a.Kind))).ToList())]));

        if (input.Scan is { } scan)
        {
            var root = scan.Root;
            var lines = new List<ReportLine> { new(t.ScanDone(root.FileCount, root.FolderCount, scan.Elapsed.TotalSeconds)) };
            if (scan.Cancelled) lines.Add(new ReportLine(t.ScanStopped, CheckState.Attention));
            if (scan.UnreadableFolders > 0) lines.Add(new ReportLine(t.UnreadableNote(scan.UnreadableFolders)));
            if (scan.OddNames > 0) lines.Add(new ReportLine(t.OddNamesNote(scan.OddNames)));
            if (root.CloudOnlySize > 0) lines.Add(new ReportLine(t.CloudOnlyNote(SizeFormat.Bytes(root.CloudOnlySize))));
            sections.Add(new ReportSection("space", t.ReportScanOf(Folder(root.FullPath)),
            [
                new ReportCard(null, lines),
                new ReportCard(t.ReportTopFolders, root.Children.Where(c => c.Size > 0 || !root.Incomplete).Take(10)
                    .Select(n => new ReportLine(Folder(n.FullPath), Figure: SizeFormat.Bytes(n.Size))).ToList()),
                new ReportCard(t.BiggestFilesHeading, scan.BiggestFiles.Take(10)
                    .Select(f => new ReportLine(File(f.FolderPath, f.Name), Figure: SizeFormat.Bytes(f.Size))).ToList()),
            ]));
        }
        else sections.Add(new ReportSection("space", t.NavSpace, [new ReportCard(null, [new ReportLine(t.ReportNoScan)])]));

        if (input.Cleanup is { } cleanup)
        {
            var cards = new List<ReportCard>();
            if (input.CleanupStopped) cards.Add(new ReportCard(null, [new ReportLine(t.CleanupReportStopped, CheckState.Attention)]));
            if (input.DuplicatesLeftOut) cards.Add(new ReportCard(null, [new ReportLine(t.DuplicatesNotLookedAt)]));
            foreach (var item in cleanup.Where(i => !i.IsEmpty || i.Linked > 0 || i.FoldersNotRead > 0).OrderBy(i => i.Location.Risk).ThenByDescending(i => i.Bytes))
            {
                var name = t.CleanupPlaces.TryGetValue(item.Location.Id, out var words) ? words.Name : item.Location.Id;
                var lines = new List<ReportLine>
                {
                    new($"{t.RiskWord(item.Location.Risk)} · {(item.NotReadable ? t.SizeNotReadable : t.FileCountText(item.Files))}{(item.LimitReached ? " · " + t.DuplicateLimitShort : "")}",
                        item.Location.Risk == Cleanup.CleanupRisk.Safe ? CheckState.Fine : CheckState.Attention,
                        item.NotReadable ? null : SizeFormat.Bytes(item.Bytes)),
                };
                if (item.Linked > 0) lines.Add(new(t.LinkedPlace(item.Linked)));
                if (item.FoldersNotRead > 0) lines.Add(new(t.FoldersNotRead(item.FoldersNotRead)));
                if (item.Location.Group == Cleanup.CleanupGroup.YourFiles)
                    lines.AddRange(item.Entries.Where(e => e.Size is not null).Take(5).Select(e => new ReportLine(
                        PathPrivacy.Shown(t, e.Path, input.UserProfile, input.HideFileNames, folder: PathPrivacy.ListsFolders(item.Location)),
                        Figure: e.Copies is { } c ? t.CopiesLine(c, SizeFormat.Bytes(e.Size!.Value)) : SizeFormat.Bytes(e.Size!.Value))));
                cards.Add(new ReportCard(name, lines));
            }
            if (cards.Count == 0) cards.Add(new ReportCard(null, [new ReportLine(t.NothingToLookAt)]));
            sections.Add(new ReportSection("cleanup", t.CleanupReportHeading, cards));
        }
        else sections.Add(new ReportSection("cleanup", t.NavCleanup, [new ReportCard(null, [new ReportLine(t.CleanupReportNotLooked)])]));

        if (input.Startup is { } startup)
            sections.Add(new ReportSection("startup", t.NavStartup,
            [
                new ReportCard(t.StartupSummary(startup.Count(s => s.Enabled), startup.Count), [.. startup
                    .OrderByDescending(s => s.Enabled).ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(s => new ReportLine($"{input.StartupName(t, s)} — {s.Publisher ?? t.StartupKind(s.Source) ?? t.Unknown} — {(s.Scope == StartupScope.ThisUser ? t.ScopeThisUser : t.ScopeAllUsers)}"
                        + (s.FileExists ? "" : $" ({t.FileMissing})"), s.StateKnown ? null : CheckState.Unknown, // on or off is no warning (review F-16)
                        !s.StateKnown ? t.StateUnknown : s.Enabled ? t.StateOn : t.StateOff)),
                    .. input.StartupUnread is { Count: > 0 } unread ? [new ReportLine(t.StartupUnread(unread), CheckState.Unknown)] : Array.Empty<ReportLine>()]),
            ]));

        if (input.Running is { } running)
            sections.Add(new ReportSection("running", t.RunningHeading,
            [
                new ReportCard(null, running.Take(10).Select(a => new ReportLine($"{a.Name} ×{a.ProcessCount} · " + t.ReportCpu + " "
                    + (a.CpuUnknown ? t.Unknown : a.CpuPercent.ToString("0.0", CultureInfo.InvariantCulture) + "%"), Figure: SizeFormat.Bytes(a.PrivateBytes))).ToList()),
            ]));

        if (log is not null)
            sections.Add(new ReportSection("log", t.ReportLogHeading,
                [new ReportCard(null, (log.Count == 0 ? [t.LogEmpty] : log.Take(100)).Select(l => new ReportLine(MaskAnywhere(l))).ToList())]));

        return new ReportDocument(t.ReportTitle, $"{t.ReportVersion}: {input.AppVersion}",
            $"{t.ReportTime}: {input.Time.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture)}", summary, sections);
    }

    private static ReportLine StatusLine(TextSet t, StatusCheck c) =>
        new(c.Private ? c.Title : HealthReport.Labelled(c.Title, c.Summary) + (c.ReportNote is null ? "" : $" ({c.ReportNote})"), c.State, HealthReport.StateWord(t, c.State));
}

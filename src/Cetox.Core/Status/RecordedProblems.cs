using System.Text.RegularExpressions;

namespace Cetox.Core.Status;

public enum ProblemKind { BlueScreen, UnexpectedShutdown, DiskError, DiskWarning, UpdateFailed, TpmError, SignInError, AppCrash, AppHang }

/// <summary>One entry read from a Windows event log. <see cref="Detail"/> is the useful part of its data: the program
/// that crashed, the update that failed, or the message text (an error code is taken from it). <see cref="Code"/> is an
/// error code read from the entry's own data (failed updates carry it there, not in the text).</summary>
public sealed record RecordedEvent(DateTimeOffset Time, string Log, string Provider, int Id, bool IsError, string? Detail, string? Code = null);

/// <summary>Problems of one kind (and, for crashes, one program) in the period looked at.</summary>
public sealed record ProblemGroup(ProblemKind Kind, string? Subject, int Count, DateTimeOffset Last, string? ErrorCode);

/// <summary>Which Windows log entries mean a problem a user should hear about, in plain words (FR-05). The list is short
/// on purpose: entries that every healthy PC also has are left out, so what is shown is worth reading.</summary>
public static partial class RecordedProblems
{
    /// <summary>How far back Cetox looks.</summary>
    public static readonly TimeSpan Period = TimeSpan.FromDays(14);

    public const string AadLog = "Microsoft-Windows-AAD/Operational";

    /// <summary>The logs and the providers Cetox reads; the Windows reader builds its query from this.</summary>
    public static readonly IReadOnlyList<(string Log, string Provider, int[] Ids)> Sources =
    [
        ("System", "Microsoft-Windows-Kernel-Power", [41]),
        ("System", "Microsoft-Windows-WER-SystemErrorReporting", [1001]),
        ("System", "disk", [7, 51, 153]),
        ("System", "Ntfs", [55]),
        ("System", "Microsoft-Windows-Ntfs", [55]),
        ("System", "Microsoft-Windows-WindowsUpdateClient", [20]),
        ("System", "Microsoft-Windows-TPM-WMI", []),
        ("System", "TPM", []),
        ("Application", "Application Error", [1000]),
        ("Application", "Application Hang", [1002]),
        (AadLog, "Microsoft-Windows-AAD", []),
    ];

    public static ProblemKind? Classify(RecordedEvent e) => (e.Provider, e.Id) switch
    {
        ("Microsoft-Windows-Kernel-Power", 41) => ProblemKind.UnexpectedShutdown,
        ("Microsoft-Windows-WER-SystemErrorReporting", 1001) => ProblemKind.BlueScreen,
        ("disk", 7) or ("Ntfs" or "Microsoft-Windows-Ntfs", 55) => ProblemKind.DiskError,
        // 51 and 153 also appear when a USB stick is pulled out or a read is retried: worth a look, not a problem.
        ("disk", 51 or 153) => ProblemKind.DiskWarning,
        ("Microsoft-Windows-WindowsUpdateClient", 20) => ProblemKind.UpdateFailed,
        ("Microsoft-Windows-TPM-WMI" or "TPM", _) when e.IsError => ProblemKind.TpmError,
        // Work-account (Entra) logs have routine errors on healthy PCs; only crypto/TPM key errors (0x8009xxxx, like
        // the owner's 0x80090027) stop sign-in to work apps.
        ("Microsoft-Windows-AAD", _) when e.IsError && IsKeyError(e) => ProblemKind.SignInError,
        ("Application Error", 1000) => ProblemKind.AppCrash,
        ("Application Hang", 1002) => ProblemKind.AppHang,
        _ => null,
    };

    /// <summary>Most serious first; crashes and hangs grouped per program.</summary>
    public static IReadOnlyList<ProblemGroup> Group(IEnumerable<RecordedEvent> events, DateTimeOffset now) =>
        events.Where(e => now - e.Time <= Period)
            .Select(e => (Event: e, Kind: Classify(e)))
            .Where(x => x.Kind is not null)
            .GroupBy(x => (x.Kind!.Value, Subject: x.Kind is ProblemKind.AppCrash or ProblemKind.AppHang or ProblemKind.UpdateFailed ? x.Event.Detail : null))
            .Select(g => new ProblemGroup(g.Key.Value, g.Key.Subject, g.Count(), g.Max(x => x.Event.Time),
                g.Select(x => x.Event.Code ?? ErrorCode(x.Event.Detail)).FirstOrDefault(c => c is not null)))
            .OrderBy(g => g.Kind).ThenByDescending(g => g.Count)
            .ToList();

    /// <summary>How serious a group is on the status page.</summary>
    public static CheckState Severity(ProblemGroup g) => g.Kind switch
    {
        ProblemKind.BlueScreen or ProblemKind.DiskError => CheckState.Problem,
        ProblemKind.AppCrash or ProblemKind.AppHang when g.Count < 3 => CheckState.Fine,
        _ => CheckState.Attention,
    };

    /// <summary>The first error code such as 0x80090027 in a message, or null.</summary>
    public static string? ErrorCode(string? text) =>
        text is null ? null : HexCode().Match(text) is { Success: true } m ? m.Value.ToLowerInvariant() : null;

    private static bool IsKeyError(RecordedEvent e) =>
        (e.Code ?? ErrorCode(e.Detail))?.StartsWith("0x8009", StringComparison.Ordinal) == true
        || (e.Detail?.Contains("TPM", StringComparison.OrdinalIgnoreCase) ?? false);

    [GeneratedRegex(@"0x[0-9A-Fa-f]{8}(?![0-9A-Fa-f])")]
    private static partial Regex HexCode();

    public static StatusCheck ToCheck(TextSet t, ProblemGroup g) =>
        new(CheckArea.Problems, t.ProblemTitle(g.Kind, g.Subject, g.Count), Severity(g), t.ProblemExplain(g.Kind),
            t.ProblemDetail(g.Last, g.ErrorCode, t.ProblemAdvice(g.Kind)), ReportNote: t.ProblemReportNote(g.Last, g.ErrorCode));
}

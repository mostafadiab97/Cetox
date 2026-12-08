namespace Cetox.Core;

/// <summary>
/// Every word the user sees, in one place per language (engineering rule; Arabic follows in 0.10).
/// Read <see cref="Current"/> when drawing a screen; never copy a text into a static field elsewhere,
/// so that a language switch can replace the whole set at once.
/// </summary>
public sealed record TextSet
{
    public required string AppTitle { get; init; }
    public required string SmokeHeading { get; init; }
    public required string SmokeIntro { get; init; }
    public required string WindowsHeading { get; init; }
    public required string EditionLabel { get; init; }
    public required string VersionLabel { get; init; }
    public required string BuildLabel { get; init; }
    public required string DrivesHeading { get; init; }
    public required string DriveUnreadable { get; init; }
    public required string Unknown { get; init; }
    public required string CopyResults { get; init; }
    public required string CopiedNotice { get; init; }
    public required string ClipboardBusy { get; init; }
    public required string Close { get; init; }
    public required string ReportHeading { get; init; }
    public required string ReportVersion { get; init; }
    public required string ReportTime { get; init; }

    /// <summary>"12.3 GB free of 476.9 GB (2.6%)".</summary>
    public required Func<string, string, double, string> FreeOfTotal { get; init; }
}

public static class Texts
{
    public static readonly TextSet English = new()
    {
        AppTitle = "Cetox",
        SmokeHeading = "Cetox smoke test",
        SmokeIntro = "This test only reads. It changes nothing on this PC and sends nothing anywhere.",
        WindowsHeading = "Windows",
        EditionLabel = "Edition",
        VersionLabel = "Version",
        BuildLabel = "Build",
        DrivesHeading = "Drives",
        DriveUnreadable = "could not be read",
        Unknown = "unknown",
        CopyResults = "Copy results",
        CopiedNotice = "Copied. Paste it into the chat.",
        ClipboardBusy = "Another program is using the clipboard. Press Copy results again.",
        Close = "Close",
        ReportHeading = "Cetox smoke test results",
        ReportVersion = "Cetox version",
        ReportTime = "Time",
        FreeOfTotal = (free, total, percent) => $"{free} free of {total} ({percent:0.0}%)",
    };

    public static TextSet Current { get; set; } = English;
}

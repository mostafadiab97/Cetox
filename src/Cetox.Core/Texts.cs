namespace Cetox.Core;

/// <summary>
/// Every word the user sees, in one place per language (engineering rule; Arabic follows in 0.10, and `required`
/// makes the compiler insist that every language has every text). Read <see cref="Texts.Current"/> when drawing a
/// screen; never copy a text into a static field elsewhere, so a language switch can replace the whole set at once.
/// </summary>
public sealed record TextSet
{
    // App and navigation
    public required string AppTitle { get; init; }
    public required string NavOverview { get; init; }
    public required string NavSpace { get; init; }
    public required string NavStartup { get; init; }
    public required string NavRunning { get; init; }
    public required string NavStatus { get; init; }
    public required string NavReport { get; init; }
    public required string StatusHeading { get; init; }
    public required string StatusIntro { get; init; }
    public required string NavAbout { get; init; }
    public required string LooksOnly { get; init; }

    // Overview
    public required string OverviewHeading { get; init; }
    public required string WindowsHeading { get; init; }
    public required string EditionLabel { get; init; }
    public required string VersionLabel { get; init; }
    public required string BuildLabel { get; init; }
    public required string DrivesHeading { get; init; }
    public required string DriveUnreadable { get; init; }
    public required string Unknown { get; init; }
    public required Func<string, string, double, string> FreeOfTotal { get; init; }
    public required string LowSpaceWarning { get; init; }
    public required Func<string, string> ScanDrive { get; init; }
    public required Func<string, string, string, double, string> FindingLowSpaceTitle { get; init; }
    public required string FindingLowSpaceDetail { get; init; }
    public required Func<int, string> FindingStartupTitle { get; init; }
    public required string FindingStartupDetail { get; init; }
    public required string ReviewAction { get; init; }
    public required string NothingToLookAt { get; init; }
    public required Func<int, string> WorthALook { get; init; }
    public required string AtAGlance { get; init; }
    public required Func<DateTimeOffset, string> LookedAt { get; init; }
    public required string LookAgain { get; init; }
    public required string TileMemory { get; init; }
    public required Func<string, string> OfTotal { get; init; }
    public required string TileHeaviest { get; init; }
    public required Func<string, string, string> HeaviestDetail { get; init; }
    public required string TileStartup { get; init; }
    public required Func<int, string> StartupOnOff { get; init; }
    public required string TileWindows { get; init; }
    public required Func<string, string, string> DriveFreeOf { get; init; }

    // Space
    public required string SpaceHeading { get; init; }
    public required string SpaceIntro { get; init; }
    public required string ChooseFolder { get; init; }
    public required string Scan { get; init; }
    public required string Stop { get; init; }
    public required Func<long, string, string> ScanRunning { get; init; }
    public required Func<long, long, double, string> ScanDone { get; init; }
    public required string ScanStopped { get; init; }
    public required Func<string, string> ScanFailed { get; init; }
    public required Func<string, string> OpenFolderFailed { get; init; }
    public required Func<string, string> MeasureFailed { get; init; }
    public required Func<string, string> UnexpectedError { get; init; }
    public required Func<long, string> UnreadableNote { get; init; }
    public required Func<string, string> CloudOnlyNote { get; init; }
    public required string HardlinkNote { get; init; }
    public required string ColumnFolder { get; init; }
    public required string ColumnSize { get; init; }
    public required string ColumnShare { get; init; }
    public required string ColumnFile { get; init; }
    public required string ColumnModified { get; init; }
    public required string BiggestFilesHeading { get; init; }
    public required string TileScanned { get; init; }
    public required string TileFiles { get; init; }
    public required string TileTook { get; init; }
    public required string TileUnreadable { get; init; }
    public required Func<double, string> Seconds { get; init; }
    public required Func<long, string> FolderCount { get; init; }
    public required string FolderTreeHeading { get; init; }
    public required string OwnFiles { get; init; }
    public required string LinkNotFollowed { get; init; }
    public required string NotComplete { get; init; }
    public required string OpenFolder { get; init; }

    // Startup
    public required string StartupHeading { get; init; }
    public required string StartupIntro { get; init; }
    public required string ColumnName { get; init; }
    public required string ColumnPublisher { get; init; }
    public required string ColumnStartsFor { get; init; }
    public required string ColumnState { get; init; }
    public required string ColumnProgram { get; init; }
    public required string ScopeThisUser { get; init; }
    public required string ScopeAllUsers { get; init; }
    public required string StateOn { get; init; }
    public required string StateOff { get; init; }
    public required string FileMissing { get; init; }
    public required string StartupNotListedYet { get; init; }
    public required Func<int, int, string> StartupSummary { get; init; }

    // Running apps
    public required string RunningHeading { get; init; }
    public required string RunningIntro { get; init; }
    public required string Refresh { get; init; }
    public required string Measuring { get; init; }
    public required string ColumnApp { get; init; }
    public required string ColumnProcesses { get; init; }
    public required string ColumnMemory { get; init; }
    public required string ColumnProcessor { get; init; }

    // Report and self-test
    public required string ReportHeading { get; init; }
    public required string ReportIntro { get; init; }
    public required string CopyReport { get; init; }
    public required string CopiedNotice { get; init; }
    public required string ClipboardBusy { get; init; }
    public required string SelfTestHeading { get; init; }
    public required string RunSelfTest { get; init; }
    public required string CopySelfTest { get; init; }
    public required string HideFileNames { get; init; }
    public required Func<string, string> HiddenFileName { get; init; }
    public required string HiddenFileNameNoType { get; init; }
    public required string CopyResults { get; init; }
    public required string Passed { get; init; }
    public required string Failed { get; init; }
    public required string ReportTitle { get; init; }
    public required string ReportVersion { get; init; }
    public required string ReportTime { get; init; }
    public required string ReportNoScan { get; init; }
    public required Func<string, string> ReportScanOf { get; init; }
    public required string ReportTopFolders { get; init; }
    public required string SelfTestTitle { get; init; }

    // About and updates
    public required string AboutHeading { get; init; }
    public required string AboutText { get; init; }
    public required Func<string, string> VersionLine { get; init; }
    public required string UpdatesHeading { get; init; }
    public required string CheckForUpdates { get; init; }
    public required string AutoCheck { get; init; }
    public required string Checking { get; init; }
    public required string UpToDate { get; init; }
    public required Func<string, string> UpdateAvailable { get; init; }
    public required string UpdateNow { get; init; }
    public required string Later { get; init; }
    public required Func<string, string> UpdateFailed { get; init; }
    public required string NotInstalled { get; init; }
    public required string NoUpdateSource { get; init; }
    public required string FirstRunQuestion { get; init; }
    public required string Yes { get; init; }
    public required string No { get; init; }
    public required string SettingsNotSaved { get; init; }
}

public static class Texts
{
    public static readonly TextSet English = new()
    {
        AppTitle = "Cetox PC",
        NavOverview = "Overview",
        NavSpace = "Space",
        NavStartup = "Startup apps",
        NavRunning = "Running apps",
        NavStatus = "Windows status",
        NavReport = "Report",
        StatusHeading = "Windows status",
        StatusIntro = "Security, updates, disk health and the problems Windows recorded.",
        NavAbout = "About",
        LooksOnly = "Cetox only looks. It changes nothing on this PC and sends nothing anywhere.",

        OverviewHeading = "This PC",
        WindowsHeading = "Windows",
        EditionLabel = "Edition",
        VersionLabel = "Version",
        BuildLabel = "Build",
        DrivesHeading = "Drives",
        DriveUnreadable = "could not be read",
        Unknown = "unknown",
        FreeOfTotal = (free, total, percent) => $"{free} free of {total} ({percent:0.0}%)",
        LowSpaceWarning = "Less than 10% free. Windows can slow down or misbehave when its drive is this full.",
        ScanDrive = drive => $"See what fills {drive}",
        FindingLowSpaceTitle = (drive, free, total, pct) => $"{drive} has {free} free of {total} ({pct:0.0}%)",
        FindingLowSpaceDetail = "Below 10% free, Windows updates can fail and the PC can slow down.",
        FindingStartupTitle = n => $"{n} programs start when you sign in",
        FindingStartupDetail = "Each one adds a little to the sign-in time. You can review them now; turning them off comes later.",
        ReviewAction = "Review",
        NothingToLookAt = "Nothing to look at right now.",
        WorthALook = n => $"Worth a look · {n}",
        AtAGlance = "At a glance",
        LookedAt = time => $"Looked at {time:HH:mm} · Cetox changed nothing",
        LookAgain = "Look again",
        TileMemory = "Memory in use",
        OfTotal = total => $"of {total}",
        TileHeaviest = "Heaviest app now",
        HeaviestDetail = (memory, cpu) => $"{memory} · {cpu} processor",
        TileStartup = "Startup apps",
        StartupOnOff = off => $"on · {off} off",
        TileWindows = "Windows",
        DriveFreeOf = (free, total) => $"{free} free of {total}",

        SpaceHeading = "Where did the space go?",
        SpaceIntro = "Pick a drive or a folder. Cetox lists folders and adds up their sizes. It opens no file.",
        ChooseFolder = "Choose a folder…",
        Scan = "Scan",
        Stop = "Stop",
        ScanRunning = (files, size) => $"Scanning… {files:N0} files, {size} so far",
        ScanDone = (files, folders, seconds) => $"Done: {files:N0} files in {folders:N0} folders, {seconds:0.0} seconds.",
        ScanStopped = "Stopped. The sizes shown cover only what was scanned.",
        ScanFailed = reason => $"The scan stopped with an error: {reason}",
        OpenFolderFailed = reason => $"The folder could not be opened: {reason}",
        MeasureFailed = reason => $"Measuring failed: {reason}. Press Refresh to try again.",
        UnexpectedError = reason => $"Something went wrong: {reason}\n\nCetox changed nothing. Please copy this message into your bug report.",
        UnreadableNote = count => $"{count:N0} folders could not be read (often system folders that need admin rights). Their size is not included.",
        CloudOnlyNote = size => $"{size} of cloud files appear here but take no space on this drive (online-only).",
        HardlinkNote = "A file with several names (hard links, common in the Windows folder) may be counted more than once.",
        ColumnFolder = "Folder",
        ColumnSize = "Size",
        ColumnShare = "Share",
        ColumnFile = "File",
        ColumnModified = "Last changed",
        TileScanned = "Scanned",
        TileFiles = "Files",
        TileTook = "Took",
        TileUnreadable = "Not readable",
        Seconds = s => $"{s:0} s",
        FolderCount = n => n == 1 ? "1 folder" : $"{n:N0} folders",
        BiggestFilesHeading = "Biggest files",
        FolderTreeHeading = "Folders, biggest first",
        OwnFiles = "(files directly in this folder)",
        LinkNotFollowed = "link to another place, not followed",
        NotComplete = "not complete",
        OpenFolder = "Open folder",

        StartupHeading = "Programs that start when you sign in",
        StartupIntro = "Read-only in this version. Turning programs off, with undo, comes in version 0.6.",
        ColumnName = "Name",
        ColumnPublisher = "Publisher",
        ColumnStartsFor = "Starts for",
        ColumnState = "State",
        ColumnProgram = "Program",
        ScopeThisUser = "You",
        ScopeAllUsers = "Everyone",
        StateOn = "On",
        StateOff = "Off",
        FileMissing = "program file not found",
        StartupNotListedYet = "Not listed yet: Store apps and scheduled tasks that start at sign-in.",
        StartupSummary = (on, total) => $"{on} of {total} start automatically.",

        RunningHeading = "Programs using the most memory and processor now",
        RunningIntro = "Memory is the program's own (private) memory. Processor is its share of the whole PC over one second.",
        Refresh = "Refresh",
        Measuring = "Measuring for one second…",
        ColumnApp = "Program",
        ColumnProcesses = "Processes",
        ColumnMemory = "Memory",
        ColumnProcessor = "Processor",

        ReportHeading = "Report",
        ReportIntro = "A summary to paste into a chat or a ticket. Your user folder is shown as %USERPROFILE%.",
        CopyReport = "Copy report",
        CopiedNotice = "Copied. Paste it where you need it.",
        ClipboardBusy = "Another program is using the clipboard. Press the button again.",
        SelfTestHeading = "Self-test",
        RunSelfTest = "Run self-test",
        CopySelfTest = "Copy self-test results",
        HideFileNames = "Hide file names (show only the kind of file)",
        HiddenFileName = ext => $"({ext} file)",
        HiddenFileNameNoType = "(file)",
        CopyResults = "Copy results",
        Passed = "passed",
        Failed = "failed",
        ReportTitle = "Cetox PC report",
        ReportVersion = "Cetox version",
        ReportTime = "Time",
        ReportNoScan = "No space scan yet.",
        ReportScanOf = path => $"Space scan of {path}",
        ReportTopFolders = "Biggest folders",
        SelfTestTitle = "Cetox self-test",

        AboutHeading = "About Cetox PC",
        AboutText = "An honest PC health tool: it finds what makes a PC heavy or broken, explains it in plain words, and changes nothing without your approval.",
        VersionLine = v => $"Version {v}",
        UpdatesHeading = "Updates",
        CheckForUpdates = "Check for updates",
        AutoCheck = "Check for updates when Cetox starts",
        Checking = "Checking…",
        UpToDate = "Cetox is up to date.",
        UpdateAvailable = v => $"Version {v} is available.",
        UpdateNow = "Update and restart",
        Later = "Later",
        UpdateFailed = reason => $"Could not check for updates: {reason}",
        NotInstalled = "Updates work in the installed version (Cetox-win-Setup.exe from the release page).",
        NoUpdateSource = "This build has no update source.",
        FirstRunQuestion = "Should Cetox check for new versions when it starts? It contacts GitHub only for that, and asks before updating.",
        Yes = "Yes",
        No = "No",
        SettingsNotSaved = "Your choice could not be saved (the settings file cannot be written). Cetox will ask again next time.",
    };

    public static TextSet Current { get; set; } = English;
}

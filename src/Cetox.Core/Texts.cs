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
    // Windows status (0.2)
    public required string CouldNotRead { get; init; }
    public required string StateFine { get; init; }
    public required string StateAttention { get; init; }
    public required string StateProblem { get; init; }
    public required string StateUnknown { get; init; }
    public required string AreaSecurity { get; init; }
    public required string AreaUpdates { get; init; }
    public required string AreaHardware { get; init; }
    public required string AreaSignIn { get; init; }
    public required string AreaProblems { get; init; }
    public required string AreaNetwork { get; init; }
    public required string StatusReading { get; init; }
    public required Func<int, int, string> StatusCounts { get; init; }
    public required string NoProblemsRecorded { get; init; }
    public required string CheckTpm { get; init; }
    public required Func<string, string> TpmPresent { get; init; }
    public required string TpmMissing { get; init; }
    public required string CheckSecureBoot { get; init; }
    public required string SecureBootOn { get; init; }
    public required string SecureBootOff { get; init; }
    public required string CheckBitLocker { get; init; }
    public required string BitLockerOn { get; init; }
    public required string BitLockerOff { get; init; }
    public required string CheckAntivirus { get; init; }
    public required Func<string, string> AntivirusOn { get; init; }
    public required string AntivirusOff { get; init; }
    public required Func<string, string> AntivirusOutOfDate { get; init; }
    public required string CheckFirewall { get; init; }
    public required string FirewallOn { get; init; }
    public required string FirewallOff { get; init; }
    public required string CheckSupport { get; init; }
    public required Func<DateOnly, string> SupportUntil { get; init; }
    public required Func<DateOnly, string> SupportEndsSoon { get; init; }
    public required Func<DateOnly, string> SupportEnded { get; init; }
    public required Func<string, string> SupportUnknown { get; init; }
    public required string CheckLastUpdate { get; init; }
    public required Func<DateTimeOffset, int, string> LastUpdate { get; init; }
    public required string CheckRestart { get; init; }
    public required string RestartPending { get; init; }
    public required string NoRestartPending { get; init; }
    public required string CheckUptime { get; init; }
    public required Func<int, int, string> Uptime { get; init; }
    public required string CheckDisks { get; init; }
    public required Func<string, string> CheckDisk { get; init; }
    public required string DiskHealthy { get; init; }
    public required string DiskWarning { get; init; }
    public required string DiskUnhealthy { get; init; }
    public required string CheckBattery { get; init; }
    public required Func<double, string> BatteryHolds { get; init; }
    public required string CheckDevices { get; init; }
    public required string DevicesFine { get; init; }
    public required Func<int, string> DevicesWithProblems { get; init; }
    public required Func<string, int, string> DeviceProblemLine { get; init; }
    public required string CheckJoin { get; init; }
    public required Func<string, string> JoinedDomain { get; init; }
    public required Func<string, string> JoinedEntra { get; init; }
    public required Func<string, string> RegisteredEntra { get; init; }
    public required string NotJoined { get; init; }
    public required Func<Cetox.Core.Status.ProblemKind, string?, int, string> ProblemTitle { get; init; }
    public required Func<Cetox.Core.Status.ProblemKind, string> ProblemExplain { get; init; }
    public required Func<Cetox.Core.Status.ProblemKind, string> ProblemAdvice { get; init; }
    public required Func<DateTimeOffset, string?, string, string> ProblemDetail { get; init; }
    public required string ShowDetails { get; init; }
    public required Func<int, int, string> FindingStatusTitle { get; init; }
    public required string OpenAction { get; init; }
    public required string ReportSummaryHeading { get; init; }
    public required Func<DateTimeOffset, string?, string> ProblemReportNote { get; init; }
    public required Func<Cetox.Core.Status.AdapterKind, string> AdapterName { get; init; }
    public required Func<Cetox.Core.Status.InternetFailure, string> FailureReason { get; init; }
    public required string ReportNothingFlagged { get; init; }
    public required string NetworkIntro { get; init; }
    public required string CheckNetworkButton { get; init; }
    public required string NetworkChecking { get; init; }
    public required string CheckAdapter { get; init; }
    public required Func<string, string> AdapterUp { get; init; }
    public required string NoAdapter { get; init; }
    public required string CheckVpn { get; init; }
    public required Func<string, string> VpnOn { get; init; }
    public required string VpnOff { get; init; }
    public required string CheckProxy { get; init; }
    public required string ProxyOn { get; init; }
    public required string ProxyOff { get; init; }
    public required string CheckDns { get; init; }
    public required Func<int, string> DnsFine { get; init; }
    public required Func<int, string> DnsSlow { get; init; }
    public required string DnsFailed { get; init; }
    public required string CheckInternet { get; init; }
    public required string InternetFine { get; init; }
    public required Func<string, string> InternetFailed { get; init; }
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
        CouldNotRead = "Cetox could not read this without admin rights or on this PC.",
        StateFine = "Fine",
        StateAttention = "Worth a look",
        StateProblem = "Problem",
        StateUnknown = "Not known",
        AreaSecurity = "Security",
        AreaUpdates = "Updates",
        AreaHardware = "Disks, battery and devices",
        AreaSignIn = "Sign-in",
        AreaProblems = "Problems Windows recorded (last 14 days)",
        AreaNetwork = "Network",
        StatusReading = "Reading Windows status…",
        StatusCounts = (attention, problems) => (problems, attention) switch { (0, 0) => "Everything Cetox checked looks fine.", (0, 1) => "1 thing worth a look, no problems.", (0, _) => $"{attention} things worth a look, no problems.", (1, _) => $"1 problem, {attention} worth a look.", _ => $"{problems} problems, {attention} worth a look." },
        NoProblemsRecorded = "Windows recorded none of the problems Cetox looks for.",
        CheckTpm = "Security chip (TPM)",
        TpmPresent = v => $"Present, version {v}. Windows 11 and BitLocker need it.",
        TpmMissing = "Not found. Windows 11 security features and BitLocker need it; ask IT.",
        CheckSecureBoot = "Secure Boot",
        SecureBootOn = "On: only signed start-up software can run.",
        SecureBootOff = "Off: the PC starts any start-up software. Usually turned on in the firmware settings; ask IT.",
        CheckBitLocker = "Drive encryption (BitLocker) on C:",
        BitLockerOn = "On: if the PC is lost, the data on C: cannot be read.",
        BitLockerOff = "Off: anyone holding the drive can read C:. Many companies require it on laptops.",
        CheckAntivirus = "Antivirus",
        AntivirusOn = names => $"On: {names}.",
        AntivirusOff = "No antivirus is on. Windows Security can be turned back on in Settings.",
        AntivirusOutOfDate = name => $"{name} is on but its definitions are out of date.",
        CheckFirewall = "Firewall",
        FirewallOn = "On for every network type.",
        FirewallOff = "Off for at least one network type.",
        CheckSupport = "Windows version support",
        SupportUntil = end => $"Microsoft sends updates for this version until {end:d MMM yyyy}.",
        SupportEndsSoon = end => $"Updates for this version end on {end:d MMM yyyy}. Plan the upgrade to a newer version.",
        SupportEnded = end => $"Microsoft stopped updating this version on {end:d MMM yyyy}. It gets no security fixes; upgrade it.",
        SupportUnknown = v => $"Cetox does not know the end date of version {v} yet.",
        CheckLastUpdate = "Last update installed",
        LastUpdate = (when, days) => days <= 1 ? $"{when:d MMM yyyy}, today or yesterday." : $"{when:d MMM yyyy}, {days} days ago.",
        CheckRestart = "Restart waiting",
        RestartPending = "Windows waits for a restart to finish installing updates.",
        NoRestartPending = "No restart is waiting.",
        CheckUptime = "Time since the last restart",
        Uptime = (days, hours) => days == 0 ? $"{hours} hours." : $"{days} days, {hours} hours. A restart every few days lets updates finish and clears memory.",
        CheckDisks = "Disks",
        CheckDisk = name => $"Disk: {name}",
        DiskHealthy = "Healthy, as the disk itself reports.",
        DiskWarning = "The disk reports a warning. Back up your files and tell IT.",
        DiskUnhealthy = "The disk reports that it is failing. Back up your files now and tell IT.",
        CheckBattery = "Battery",
        BatteryHolds = share => $"Holds {share:P0} of its original charge.",
        CheckDevices = "Devices",
        DevicesFine = "No device reports a problem.",
        DevicesWithProblems = n => n == 1 ? "1 device reports a problem." : $"{n} devices report a problem.",
        DeviceProblemLine = (name, code) => $"{name} (Device Manager code {code})",
        CheckJoin = "How this PC signs in",
        JoinedDomain = d => $"Joined to the company network {d}.",
        JoinedEntra = d => $"Joined to Microsoft Entra ID ({d}).",
        RegisteredEntra = d => $"A work account is registered ({d}).",
        NotJoined = "Not joined to a company network (home or workgroup PC).",
        ProblemTitle = (kind, subject, count) => kind switch
        {
            Cetox.Core.Status.ProblemKind.BlueScreen => $"Blue screen (stop error) {Times(count)}",
            Cetox.Core.Status.ProblemKind.UnexpectedShutdown => $"Turned off without shutting down {Times(count)}",
            Cetox.Core.Status.ProblemKind.DiskError => $"Disk errors {Times(count)}",
            Cetox.Core.Status.ProblemKind.DiskWarning => $"Disk read retries {Times(count)}",
            Cetox.Core.Status.ProblemKind.UpdateFailed => $"An update failed to install {Times(count)}" + (subject is null ? "" : $": {subject}"),
            Cetox.Core.Status.ProblemKind.TpmError => $"Security chip (TPM) errors {Times(count)}",
            Cetox.Core.Status.ProblemKind.SignInError => $"Work account sign-in errors {Times(count)}",
            Cetox.Core.Status.ProblemKind.AppCrash => $"{subject ?? "A program"} crashed {Times(count)}",
            _ => $"{subject ?? "A program"} stopped responding {Times(count)}",
        },
        ProblemExplain = kind => kind switch
        {
            Cetox.Core.Status.ProblemKind.BlueScreen => "Windows stopped with an error and restarted.",
            Cetox.Core.Status.ProblemKind.UnexpectedShutdown => "The PC lost power, froze or was held off with the power button.",
            Cetox.Core.Status.ProblemKind.DiskError => "Windows had trouble reading or writing a disk.",
            Cetox.Core.Status.ProblemKind.DiskWarning => "Windows had to retry reading a disk. This also happens when a USB stick is pulled out.",
            Cetox.Core.Status.ProblemKind.UpdateFailed => "Windows Update tried and failed.",
            Cetox.Core.Status.ProblemKind.TpmError => "The chip that protects sign-in keys reported errors. Sign-in to work apps can fail.",
            Cetox.Core.Status.ProblemKind.SignInError => "Getting a sign-in token for the work account failed.",
            Cetox.Core.Status.ProblemKind.AppCrash => "The program closed with an error.",
            _ => "The program froze and was closed.",
        },
        ProblemAdvice = kind => kind switch
        {
            Cetox.Core.Status.ProblemKind.BlueScreen => "If it happens again, copy the report to IT.",
            Cetox.Core.Status.ProblemKind.UnexpectedShutdown => "If you did not turn it off yourself, tell IT.",
            Cetox.Core.Status.ProblemKind.DiskError => "Back up your files and tell IT.",
            Cetox.Core.Status.ProblemKind.DiskWarning => "If you did not pull out a USB drive, back up your files and keep an eye on it.",
            Cetox.Core.Status.ProblemKind.UpdateFailed => "Restart and run Windows Update again; if it fails again, tell IT.",
            Cetox.Core.Status.ProblemKind.TpmError or Cetox.Core.Status.ProblemKind.SignInError => "Copy the report to IT; the error code helps them.",
            _ => "Update the program; if it keeps happening, tell IT.",
        },
        ProblemDetail = (last, code, advice) => $"Last on {last:d MMM, HH:mm}." + (code is null ? "" : $" Error code {code}.") + " " + advice,
        ShowDetails = "Details",
        FindingStatusTitle = (problems, attention) => problems switch
        {
            0 => attention == 1 ? "Windows status: 1 thing worth a look" : $"Windows status: {attention} things worth a look",
            1 => attention == 0 ? "Windows status: 1 problem" : $"Windows status: 1 problem, {attention} worth a look",
            _ => attention == 0 ? $"Windows status: {problems} problems" : $"Windows status: {problems} problems, {attention} worth a look",
        },
        OpenAction = "Open",
        ReportSummaryHeading = "Summary (worth a look and problems first)",
        ProblemReportNote = (last, code) => $"last {last:yyyy-MM-dd HH:mm}" + (code is null ? "" : $", error code {code}"),
        AdapterName = kind => kind switch
        {
            Cetox.Core.Status.AdapterKind.WiFi => "Wi-Fi",
            Cetox.Core.Status.AdapterKind.Ethernet => "a network cable (Ethernet)",
            Cetox.Core.Status.AdapterKind.Mobile => "mobile broadband",
            _ => "another kind of connection",
        },
        FailureReason = reason => reason switch
        {
            Cetox.Core.Status.InternetFailure.NoAnswer => "no answer within 8 seconds.",
            Cetox.Core.Status.InternetFailure.CannotConnect => "the connection was refused or the name was not found.",
            Cetox.Core.Status.InternetFailure.FilteredOrLoginPage => "a login page or a filter answered instead (hotel or guest Wi-Fi?).",
            _ => "the request failed.",
        },
        ReportNothingFlagged = "Nothing flagged by the checks that ran.",
        NetworkIntro = "Only when you press the button: Cetox then asks Microsoft's test page (the one Windows itself uses) whether the internet can be reached.",
        CheckNetworkButton = "Check network",
        NetworkChecking = "Checking the network…",
        CheckAdapter = "Connection",
        AdapterUp = name => $"Connected through {name}.",
        NoAdapter = "No network connection is up.",
        CheckVpn = "VPN",
        VpnOn = name => $"Connected: {name}.",
        VpnOff = "No VPN is connected.",
        CheckProxy = "Proxy",
        ProxyOn = "Web traffic goes through a proxy (usual on company networks).",
        ProxyOff = "No proxy is set.",
        CheckDns = "Name lookup (DNS)",
        DnsFine = ms => $"Works ({ms} ms).",
        DnsSlow = ms => $"Works but slowly ({ms} ms); web pages start slowly.",
        DnsFailed = "Names cannot be looked up, so web addresses do not open.",
        CheckInternet = "Internet",
        InternetFine = "Reachable.",
        InternetFailed = reason => $"Not reachable: {reason}",
    };

    private static string Times(int count) => count == 1 ? "once" : $"{count} times";

    public static TextSet Current { get; set; } = English;
}

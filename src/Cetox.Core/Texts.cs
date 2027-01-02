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
    public required string NavWindows { get; init; }
    public required string SwitchesHeading { get; init; }
    public required string WindowsIntro { get; init; }
    public required Func<Cetox.Core.Tweaks.SwitchId, (string Name, string Explain, string Cost)> Switch { get; init; }
    public required string SwitchLocked { get; init; }
    public required string SwitchUnknown { get; init; }
    public required string SwitchOn { get; init; }
    public required string SwitchOff { get; init; }
    public required string SwitchPerApp { get; init; }
    public required string SwitchTurnOff { get; init; }
    public required string SwitchTurnOn { get; init; }
    public required Func<bool, string> SwitchChanged { get; init; }
    public required Func<string, string> SwitchNotChanged { get; init; }
    public required string OpenPowerSettings { get; init; }
    public required string OpenAppsSettings { get; init; }
    public required string PowerOpened { get; init; }
    public required string AppsOpened { get; init; }
    public required string PowerSaver { get; init; }
    public required string PowerBetterBattery { get; init; }
    public required string PowerBalanced { get; init; }
    public required string PowerBest { get; init; }
    public required string PowerGame { get; init; }
    public required string PowerMixedReality { get; init; }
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
    public required Func<int, string> FindingLowSpaceDetail { get; init; }
    public required Func<int, string> FindingStartupTitle { get; init; }
    public required string FindingStartupDetail { get; init; }
    public required string ReviewAction { get; init; }
    public required string StillReadingStatus { get; init; }
    public required string StatusNotRead { get; init; }
    public required string StatusPartlyRead { get; init; }
    public required string WorthALookPlain { get; init; }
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
    public required string OpenFolderGone { get; init; }
    public required Func<string, string> MeasureFailed { get; init; }
    /// <summary>Windows status could not be read (its button says "Look again", review F-07).</summary>
    public required Func<string, string> StatusReadFailed { get; init; }
    /// <summary>Review F-09: one short help text per page, behind "Help for this page".</summary>
    public required string HelpButton { get; init; }
    public required string HelpClose { get; init; }
    public required Func<string, string> HelpFor { get; init; }

    /// <summary>WND-11: said in the help of a page whose button F5 presses.</summary>
    public required Func<string, string> HelpAgainKey { get; init; }
    public required Func<string, string> UnexpectedError { get; init; }
    public required Func<long, string> UnreadableNote { get; init; }
    /// <summary>Folders with a name Windows itself cannot handle, on Space and in the report (ACT-08).</summary>
    public required Func<long, string> OddNamesNote { get; init; }
    public required Func<string, string> CloudOnlyNote { get; init; }
    public required string HardlinkNote { get; init; }
    public required string ColumnFolder { get; init; }
    public required string ColumnSize { get; init; }
    public required string ColumnShare { get; init; }
    public required string ColumnFile { get; init; }
    public required string ColumnModified { get; init; }
    public required string BiggestFilesHeading { get; init; }
    /// <summary>The two views of the folders on Space (MAP-01, MAP-02).</summary>
    public required string SpaceView { get; init; }
    public required string SpaceViewList { get; init; }
    public required string SpaceViewMap { get; init; }
    public required string MapUp { get; init; }
    public required string MapHint { get; init; }
    public required string MapEmpty { get; init; }
    /// <summary>All folders too small for an area of their own.</summary>
    public required Func<int, string> MapSmallFolders { get; init; }
    /// <summary>The Space page's one line after a scan (review U-02: the four tiles folded into it).</summary>
    public required Func<string, long, long, double, string> ScanDoneSize { get; init; }
    public required string FolderTreeHeading { get; init; }
    public required string OwnFiles { get; init; }
    public required string LinkNotFollowed { get; init; }
    public required string NotComplete { get; init; }
    public required string OpenFolder { get; init; }
    public required Func<string, string> OpenFolderNamed { get; init; }

    // Startup
    public required string StartupHeading { get; init; }
    public required string StartupIntro { get; init; }
    public required Func<int, string> StartupTurnOff { get; init; }
    public required Func<int, string> StartupTurnOn { get; init; }
    public required Func<bool, int, string> StartupChanged { get; init; }
    public required Func<string, string, string> StartupNotChanged { get; init; }
    public required string StartupUndo { get; init; }
    public required string AppClose { get; init; }
    public required Func<string, string> AppCloseName { get; init; }
    public required Func<string, int, int, string> AppClosed { get; init; }
    public required string AppStartAgain { get; init; }
    public required Func<string, string> AppCloseNotLogged { get; init; }
    public required Func<string, string?, string> AppStarted { get; init; }
    public required string ColumnAction { get; init; }
    public required string StartupAllUsersAsk { get; init; }
    public required Func<string, string> StartupTickName { get; init; }
    public required string ColumnChoose { get; init; }
    public required Func<DateTimeOffset, bool, IReadOnlyList<string>, string> StartupLogLine { get; init; }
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
    /// <summary>Under the list: what Windows' own page is for, and what is not listed (APP-03).</summary>
    public required string StartupListNote { get; init; }

    /// <summary>APP-04: one plain line about a startup app Cetox knows.</summary>
    public required Func<Cetox.Core.Startup.StartupHelp, string> StartupHelp { get; init; }

    /// <summary>The kinds of file in Windows' "Save as" box.</summary>
    public required string PdfFiles { get; init; }
    public required string TextFiles { get; init; }
    public required string StartupOpenWindows { get; init; }
    public required string StartupOpenFailed { get; init; }
    /// <summary>In place of a tick box, for what only Windows' own page can switch.</summary>
    public required string StartupInWindows { get; init; }
    public required string StartupReading { get; init; }
    /// <summary>What an entry is, for the Program column and the reports; null for ordinary programs.</summary>
    public required Func<Cetox.Core.Startup.StartupSource, string?> StartupKind { get; init; }
    /// <summary>A source that could not be read is said, never shown as "none" (NEV-06).</summary>
    public required Func<IReadOnlyList<Cetox.Core.Startup.StartupSource>, string> StartupUnread { get; init; }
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
    public required string Licences { get; init; }
    public required string LicencesMissing { get; init; }
    public required Func<string, string> HiddenFileName { get; init; }
    public required string HiddenFileNameNoType { get; init; }
    public required string CopyResults { get; init; }
    public required Func<DateTimeOffset, string> CrashNotice { get; init; }
    public required string CrashCopy { get; init; }
    public required string CrashCopied { get; init; }
    public required string CrashDismiss { get; init; }
    public required Func<Cetox.Core.Actions.Outcome, int, string> LogLeft { get; init; }
    public required string LogNoReason { get; init; }
    /// <summary>The words of a <see cref="Cetox.Core.Actions.Reasons"/> key; anything else is given back as it is.</summary>
    public required Func<string, string> ReasonWords { get; init; }

    // Error codes (COD) and hardware advice (HWA)
    public required string ErrorCodeHeading { get; init; }
    public required string ErrorCodeIntro { get; init; }
    public required string ErrorCodeLabel { get; init; }
    public required string ErrorCodeButton { get; init; }
    public required Func<Cetox.Core.Errors.ErrorAnswer, string> ErrorCodeSaid { get; init; }
    public required string AdviceHeading { get; init; }
    public required string AdviceIntro { get; init; }
    public required string AdviceMemoryTitle { get; init; }
    public required string AdviceMemoryNotRead { get; init; }
    public required Func<int, int, string> AdviceNotEnoughMeasured { get; init; }
    public required string AdviceMoreMemoryTitle { get; init; }
    public required Func<int, int, string, string> AdviceMoreMemory { get; init; }
    public required string AdviceMemoryEnoughTitle { get; init; }
    public required Func<int, int, string, string> AdviceMemoryEnough { get; init; }
    public required Func<string, string> AdviceDriveTitle { get; init; }
    public required string AdviceDrivesTitle { get; init; }
    public required string AdviceDrivesNotRead { get; init; }
    public required Func<string, string> AdviceReplaceTitle { get; init; }
    public required string AdviceReplace { get; init; }
    public required Func<string, string> AdviceFasterTitle { get; init; }
    public required string AdviceFaster { get; init; }
    public required Func<string, string> AdviceFullTitle { get; init; }
    public required Func<double, string> AdviceFull { get; init; }
    public required Func<string, string> AdviceDriveFineTitle { get; init; }
    public required Func<string, double, string> AdviceDriveFine { get; init; }
    public required string AdviceHealthWord { get; init; }
    public required string AdviceFreeWord { get; init; }
    public required string AdviceTypeWord { get; init; }
    public required Func<string, string> AdviceDriveNotRead { get; init; }
    public required Func<Cetox.Core.Hardware.AdviceKind, string> AdviceWord { get; init; }
    /// <summary>The codes Cetox knows, in Windows' long form; only ones whose meaning is certain (COD-03).</summary>
    public required IReadOnlyDictionary<uint, ErrorCodeText> ErrorCodeWords { get; init; }

    public required string LogReading { get; init; }

    /// <summary>A place's name, or its id when it has none.</summary>
    public string PlaceName(string id) => CleanupPlaces.TryGetValue(id, out var words) ? words.Name : id;

    public required string CopyLog { get; init; }
    public required string LogCopied { get; init; }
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
    /// <summary>The owner's tagline under the name on the About banner (a pun on the C: drive and the name).</summary>
    public required string AboutTagline { get; init; }
    /// <summary>The look switch at the bottom of the menu: the group's name and its three choices (P-001).</summary>
    public required string LookGroup { get; init; }
    public required string LookSystem { get; init; }
    public required string LookLight { get; init; }
    public required string LookDark { get; init; }
    public required Func<string, string> VersionLine { get; init; }
    public required string UpdatesHeading { get; init; }
    public required string CheckForUpdates { get; init; }
    public required string AutoCheck { get; init; }
    public required string Checking { get; init; }
    public required string UpToDate { get; init; }
    public required Func<string, string> UpdateAvailable { get; init; }
    public required string UpdateNow { get; init; }
    public required string WhatsNew { get; init; }
    public required string UpdateBusy { get; init; }
    public required string ReportOnGitHub { get; init; }
    public required string IntroTitle { get; init; }
    public required string IntroSteps { get; init; }
    public required string StartHereTitle { get; init; }
    public required string StartHereDetail { get; init; }
    public required string StartHereAction { get; init; }
    public required Func<string, string> LookFailed { get; init; }
    public required Func<string, string> ReviewFailed { get; init; }
    public required Func<string, string> OpenWayFailed { get; init; }
    public required Func<string, string> ListSaveFailed { get; init; }
    public required Func<string, string> CleaningFailed { get; init; }
    public required Func<string, string> PdfSaveFailed { get; init; }
    public required Func<string, string> NetworkCheckFailed { get; init; }
    public required Func<string, string> OverviewFactFailed { get; init; }
    public required Func<string, string> UpdateDownloadFailed { get; init; }
    public required string TryAgain { get; init; }
    public required string CopyNoteForIt { get; init; }
    public required string SeeWhatCanBeCleaned { get; init; }
    public required string SpaceToCleanup { get; init; }
    public required string OpenCleanup { get; init; }
    public required string NoteForItCopied { get; init; }
    public required string GitHubPublic { get; init; }
    public required string GitHubOpened { get; init; }
    public required string NoProjectLink { get; init; }
    public required string Website { get; init; }
    public required string ReleaseNotes { get; init; }
    public required string UpdateInProgress { get; init; }
    public required string NotStartedHoldingList { get; init; }
    public required Func<string, bool, string> WhyListNoRoom { get; init; }
    public required string InCopiedFolder { get; init; }
    public required string ReserveUsed { get; init; }
    public required Func<string, int, string> UpdateDownloading { get; init; }
    public required string HideWhatsNew { get; init; }
    public required Func<string, string> UpdateNotesHeading { get; init; }
    public required string UpdateNoNotes { get; init; }
    public required Func<string, string, string> UpdateOlder { get; init; }
    public required string UpdateInstallOlder { get; init; }
    public required string UpdateOlderNotConfirmed { get; init; }
    public required string UpdateNothingOffered { get; init; }
    public required string Later { get; init; }
    public required Func<string, string> UpdateFailed { get; init; }
    public required Func<Cetox.Core.Updates.UpdateProblem, string> UpdateProblem { get; init; }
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
    public required string CheckRecordedProblems { get; init; }
    public required string CheckTpm { get; init; }
    public required Func<string, string> TpmPresent { get; init; }
    public required string TpmMissing { get; init; }
    public required string CheckSecureBoot { get; init; }
    public required string SecureBootOn { get; init; }
    public required string SecureBootOff { get; init; }
    public required Func<string, string> CheckBitLocker { get; init; }
    public required Func<string, string> BitLockerOn { get; init; }
    public required Func<string, string> BitLockerOff { get; init; }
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
    public required string UptimeAdvice { get; init; }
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
    // What could be cleaned (0.3)
    public required string NavCleanup { get; init; }
    public required string CleanupHeading { get; init; }
    public required string CategoriesName { get; init; }
    public required Func<int, bool, string> CategoryTicked { get; init; }
    public required Func<Cetox.Core.Cleanup.CleanupRisk, string, string, string> CategoryName { get; init; }
    public required string CategoryNothing { get; init; }
    public required string CategoryNotLookedShort { get; init; }
    public required string CategoryNotLooked { get; init; }
    public required string CategoryLooking { get; init; }
    public required string CategoryLookingShort { get; init; }
    public required Func<string, string> RestoreHint { get; init; }
    public required string CategoryEmpty { get; init; }
    public required string PlaceDetails { get; init; }
    public required Func<string, bool, string> PlaceDetailsName { get; init; }
    public required string TickedHeading { get; init; }
    public required string ReviewFirst { get; init; }
    public required string PlacesBack { get; init; }
    public required string LogHeading { get; init; }
    public required string HeldFilesButton { get; init; }
    public required Func<int, string> HeldMore { get; init; }
    public required Func<int, string> DaysLeft { get; init; }
    public required string KeepThisCopyHint { get; init; }
    public required string CleanupLook { get; init; }
    public required Func<string, string> CleanupLooking { get; init; }
    public required string CleanupStopped { get; init; }
    public required string CleanupReportStopped { get; init; }
    public required string DuplicatesNotLookedAt { get; init; }
    public required Func<DateTimeOffset, string> CleanupDone { get; init; }
    public required string CleanupNothingFound { get; init; }
    public required Func<Cetox.Core.Cleanup.CleanupRisk, string> RiskWord { get; init; }
    public required Func<Cetox.Core.Cleanup.CleanupRisk, string> RiskTile { get; init; }
    public required Func<Cetox.Core.Cleanup.CleanupGroup, string> CleanupGroupName { get; init; }
    public required IReadOnlyDictionary<string, CleanupText> CleanupPlaces { get; init; }
    public required string SizeNotReadable { get; init; }
    public required Func<int, string> FileCountText { get; init; }
    public required Func<int, string, string> CopiesLine { get; init; }
    public required Func<DateTime, string> ChangedOn { get; init; }
    public required Func<string, string> FindingCleanupTitle { get; init; }
    public required string FindingCleanupDetail { get; init; }
    public required string CleanupReportHeading { get; init; }

    // Safe cleaning (0.5): tick, review, way, progress, result, holding area, log
    /// <summary>Why a place has no tick box (review F-01), by <see cref="Cleanup.CleanupWays.WhyNot"/>.</summary>
    public required Func<string, string> NoTickWhy { get; init; }
    public required string ShowFiles { get; init; }
    public required Func<string, string> FilesOfBatch { get; init; }
    public required string AdminLogNotClosed { get; init; }
    public required Func<string, string> WhyEncryptedSource { get; init; }
    public required Func<string, string> HoldingNotEncrypted { get; init; }
    /// <summary>D-068 (Q63 A): the same for temporary files and caches; the holding area stays selected.</summary>
    public required Func<string, string> HoldingTempNotEncrypted { get; init; }
    public required string RecycleKeepsThem { get; init; }
    public required string LogStays { get; init; }
    /// <summary>The holding area's line while nothing is ticked (inbox 77).</summary>
    public required Func<string, int, string> WayHoldingEmpty { get; init; }
    public required string HideFiles { get; init; }
    public required string RestoreSelected { get; init; }
    public required Func<string, string> ChooseHeldFile { get; init; }
    public required Func<int, string, string> HoldingUnreachable { get; init; }
    public required Func<int, string, string> HoldingFolderGone { get; init; }
    public required string ForgetBatches { get; init; }
    public required Func<int, int, string> BatchesForgotten { get; init; }
    public required Func<int, string> HoldingFoundAgain { get; init; }
    public required Func<string, string> RecoveryFailedNote { get; init; }
    public required string ListNotSaved { get; init; }
    public required string ExpiredListHeading { get; init; }
    /// <summary>A note in the in-app log (review D-06, D-07): time, note type, its details.</summary>
    public required Func<DateTimeOffset, string, IReadOnlyList<string>, string> NoteLogLine { get; init; }
    public required Func<Cleanup.WindowsWay, string> WindowsWayButton { get; init; }
    public required Func<Cleanup.WindowsWay, string, string> WindowsWayName { get; init; }
    public required Func<string, string> TickPlace { get; init; }
    public required string TickAllSafe { get; init; }
    public required string ReviewButton { get; init; }
    public required Func<int, string, string> TickedSummary { get; init; }
    public required string NothingTicked { get; init; }
    public required string ExamplePcLabel { get; init; }
    public required string LeftoversNeedAdminAccount { get; init; }
    public required Func<string, string> ReportAreaName { get; init; }
    public required string ReportStatusNotChecked { get; init; }
    /// <summary>Review F-10: installed memory and how much is in use, in both reports.</summary>
    public required Func<string, string, string> ReportMemory { get; init; }
    public required string ReportMemoryUnknown { get; init; }
    public required string ReportCpu { get; init; }
    /// <summary>Q60 A: the tick box on Report (off by default) and the line it adds.</summary>
    public required string IncludePcName { get; init; }
    public required string ReportPcName { get; init; }
    /// <summary>Shown on Report while it reads the startup list, the running apps and the Windows status (F-10).</summary>
    public required string ReportCollecting { get; init; }
    public required string ReportLogHeading { get; init; }
    public required string ReportContents { get; init; }
    public required string ReportPageWord { get; init; }
    public required string ReportOfWord { get; init; }

    /// <summary>Review R-15: said on the PDF's cover when it holds such a name.</summary>
    public required string PdfMissingSigns { get; init; }
    public required string SavePdf { get; init; }
    public required Func<string, string> PdfSaved { get; init; }
    public required Func<string, string> UntickName { get; init; }
    public required string ReviewHeading { get; init; }
    public required string ReviewListing { get; init; }
    public required Func<int, string, int, string> ReviewSummary { get; init; }
    public required string ReviewNothing { get; init; }
    public required Func<string, string> ReviewChoose { get; init; }
    public required string KeepThisCopy { get; init; }
    public required Func<string, string> KeepThisCopyName { get; init; }
    public required string CopyStays { get; init; }
    public required Func<string, string> NothingFoundIn { get; init; }
    public required string PlaceNotReadable { get; init; }
    /// <summary>Review P-02: the duplicate search stopped at its reading limit.</summary>
    public required string DuplicateLimit { get; init; }
    public required string DuplicateLimitShort { get; init; }
    public required Func<int, string> FoldersInUse { get; init; }
    public required Func<int, string> FoldersNotRead { get; init; }
    public required Func<int, string> NamesLeftOut { get; init; }
    public required Func<DateTimeOffset, string> CleanupDoneAfter { get; init; }
    public required string WayRecycleRule { get; init; }
    public required string WayRecycleOff { get; init; }
    public required string AdminSelectWay { get; init; }
    public required string ResultName { get; init; }
    public required string ProgressName { get; init; }

    /// <summary>Review D-17: folders of the place that are really somewhere else.</summary>
    public required Func<int, string> LinkedPlace { get; init; }
    public required string Stopping { get; init; }
    public required string StoppingNote { get; init; }
    public required Func<int, string> ShowFilesOf { get; init; }
    public required string HideFilesOf { get; init; }
    public required Func<string, bool, string> FoldName { get; init; }
    public required Func<int, int, string> TickedInside { get; init; }
    public required string CopyProtected { get; init; }
    public required Func<string, string> CopyNotRemovable { get; init; }
    public required Func<int, string, string> DuplicateGroupLine { get; init; }

    // DUP-10: from which size (in MB) single duplicates are listed.
    public required string DuplicateSizeLabel { get; init; }
    public required Func<int, string> DuplicateSizeChoice { get; init; }

    /// <summary>What the Duplicate files place looks for, with the chosen size.</summary>
    public required Func<int, string> DuplicatesAbout { get; init; }
    public required Func<int, string> NoDuplicatesFrom { get; init; }
    public required Func<int, string> DuplicatesOtherSize { get; init; }
    public required Func<IReadOnlyList<string>, string> JoinLetters { get; init; }
    public required Func<int, int, string, string> CopiedFolderLine { get; init; }
    public required string DiagnosticsHeading { get; init; }
    public required string DiagnosticsNote { get; init; }
    public required string CopyDiagnostics { get; init; }
    public required string DiagnosticsEmpty { get; init; }
    public required Func<string, string> DiagnosticsCopyTitle { get; init; }
    public required Func<int, string> DiagnosticsCopied { get; init; }
    public required Func<int, string> FolderFiles { get; init; }
    public required string CopyIsMainFolder { get; init; }
    public required string EmptyFolder { get; init; }
    public required Func<string, int, int, int, int, string, string> CopiedFolderResult { get; init; }
    public required string YourFilesNote { get; init; }
    /// <summary>Said only when the review lists "Duplicate files" (DUP-11).</summary>
    public required string DuplicatesNote { get; init; }
    /// <summary>The warning that no copy stays; the names of the files (DUP-11).</summary>
    public required Func<string, string> NoCopyStays { get; init; }
    /// <summary>The same while Cetox still compares them.</summary>
    public required Func<string, string> NoCopyMayStay { get; init; }
    public required Func<int, string> AndMoreFiles { get; init; }
    /// <summary>Ticked files of the same size that could not be compared (DUP-11, NEV-06).</summary>
    public required Func<string, string> NoCopyNotCompared { get; init; }
    public required string LeftoversNoPermanent { get; init; }
    public required string ReviewTickSome { get; init; }
    public required string AdminSeparate { get; init; }
    public required string AdminListing { get; init; }
    public required string AdminDeclined { get; init; }
    public required Func<string, string> AdminBlocked { get; init; }
    public required Func<string, string> AdminFailed { get; init; }
    public required string AdminWayWhy { get; init; }
    public required string AdminLeftoversWhy { get; init; }
    public required string AdminLeftoversNoRoom { get; init; }
    public required string DriversWhy { get; init; }
    public required Func<int, string> ActDrivers { get; init; }
    public required string DriversRestart { get; init; }
    public required Func<string, string, string, string, string, string> DriverLine { get; init; }
    public required Func<string, string> ActAdminRecycle { get; init; }
    public required Func<string, string> ActAdmin { get; init; }
    public required string AdminWaiting { get; init; }
    public required string AdminWorking { get; init; }
    public required string AdminListExpired { get; init; }
    public required Func<int, string> AdminNamesLeftOut { get; init; }
    /// <summary>Startup apps for everyone: the prompt changes a switch, it deletes nothing (inbox 67).</summary>
    public required string AdminWaitingSwitch { get; init; }
    public required string AdminReportIntro { get; init; }
    public required string AdminReportTitle { get; init; }
    public required string AdminReportHow { get; init; }
    public required string AdminReportOlder { get; init; }
    public required string ReportCopied { get; init; }
    public required string OpenStorageSettings { get; init; }
    public required string OpenStorageName { get; init; }
    public required string KeptCopyTicked { get; init; }
    public required string KeptCopyTickedShort { get; init; }
    public required string SaveList { get; init; }
    public required Func<string, string> ListSaved { get; init; }
    public required string WayHeading { get; init; }
    /// <summary>Holding area on a drive; the drives that get space now (empty: none, the files are on that drive already).</summary>
    public required Func<string, string, int, string> WayHolding { get; init; }
    public required string WayHoldingNone { get; init; }
    public required string WayRecycle { get; init; }
    public required string WayRecycleNone { get; init; }
    public required string WayPermanent { get; init; }
    public required string WhyNoOtherDrive { get; init; }
    public required Func<string, string> WhyOtherDrivesFull { get; init; }
    public required string WhyNothingFits { get; init; }
    public required string RememberWay { get; init; }
    public required string HoldingDriveLabel { get; init; }
    public required Func<string, string> AppOpenNote { get; init; }
    public required Func<string, string, string> ActHolding { get; init; }
    public required Func<string, string> ActRecycle { get; init; }
    public required Func<string, string> ActPermanent { get; init; }
    public required string ActChoose { get; init; }
    public required string Back { get; init; }
    public required Func<int, int, string> Working { get; init; }
    public required string ResultHeading { get; init; }
    public required Func<int, string, string, string> ResultHeld { get; init; }
    public required Func<int, string, string> ResultRecycled { get; init; }
    public required Func<int, string, string> ResultDeleted { get; init; }
    public required Func<Cetox.Core.Actions.Outcome, int, string> ResultLeft { get; init; }
    public required Func<int, string> ResultLeftElsewhere { get; init; }

    /// <summary>Files of a duplicate left alone because the copy that stays is gone, changed or could not be read.</summary>
    public required Func<int, string> ResultLeftKept { get; init; }

    /// <summary>Left alone by Cetox itself for a named reason, not refused by Windows; the reasons.</summary>
    public required Func<int, string, string> ResultLeftByCetox { get; init; }
    public required Func<int, string, string> ResultNotKnown { get; init; }
    public required Func<int, string> LogNotKnown { get; init; }
    public required string ResultHeadingNotKnown { get; init; }
    public required Func<int, string> FoldersNotReadAdmin { get; init; }
    public required Func<int, string> DownloadsLeftAlone { get; init; }
    public required Func<int, string> LogLeftKept { get; init; }
    public required Func<int, string> LogLeftByCetox { get; init; }
    public required string ResultHeadingStopped { get; init; }
    public required string ResultHeadingNothing { get; init; }
    public required Func<string?, string> DeviceNoName { get; init; }
    public required string AntivirusNoName { get; init; }
    public required string DiskNoName { get; init; }
    /// <summary>Review R-05: the user's folders on a network or substituted drive are not looked at.</summary>
    public required Func<string, string> NotLookedAtAway { get; init; }
    public required Func<string, long, string> FreedMeasured { get; init; }
    public required string ShowWhich { get; init; }
    public required string HideWhich { get; init; }
    public required string RestoreBatch { get; init; }
    public required string LogIncomplete { get; init; }
    public required string NotStartedLog { get; init; }
    public required Func<string, string> HoldingListNotSaved { get; init; }
    public required string UndoNotFound { get; init; }
    public required string OtherWindowWorking { get; init; }
    public required string CloseWhileWorking { get; init; }
    public required Func<int, string> RecycleMaybePermanent { get; init; }
    public required Func<string, string> NotStartedHolding { get; init; }
    public required string HoldingHeading { get; init; }
    public required string HoldingEmpty { get; init; }
    public required Func<DateTimeOffset, string, int, string, string> HoldingBatchLine { get; init; }
    public required string Restore { get; init; }
    public required string RemoveNow { get; init; }
    public required Func<int, string, string> RemoveConfirm { get; init; }
    public required string RemoveYes { get; init; }
    public required string Keep { get; init; }
    public required string RestoreConflictLabel { get; init; }
    public required string RestoreKeepBoth { get; init; }
    public required string RestoreSkip { get; init; }
    public required Func<int, int, string> RestoredResult { get; init; }
    public required Func<int, int, string> RemovedResult { get; init; }
    public required Func<int, string, int, string> ExpiredCard { get; init; }
    public required string RemoveExpired { get; init; }
    public required string ShowLog { get; init; }
    public required string HideLog { get; init; }
    public required string LogEmpty { get; init; }
    public required Func<Cetox.Core.Actions.RemoveWay, string> WayName { get; init; }
    public required Func<DateTimeOffset, string, int, string, string> LogLine { get; init; }
    /// <summary>Work that was broken off: kind, when it began, done, left alone, not known, still held (inbox 152).</summary>
    public required Func<Cetox.Core.Actions.BrokenOffKind, DateTimeOffset, int, int, int, int, string> BrokenOffLine { get; init; }
    public required string StartNoticeClean { get; init; }
    public required string StartNoticeClose { get; init; }
    public required string SettingsPutAside { get; init; }
    public required string HoldingDaysLabel { get; init; }
    public required Func<int, string> HoldingDaysChoice { get; init; }
    public required Func<int, string> FindingHeldTitle { get; init; }
    public required Func<string, int, string> FindingHeldDetail { get; init; }
    // Space history and warnings (0.4)
    public required Func<string, string, string> FindingDropTitle { get; init; }
    public required string FindingDropDetail { get; init; }
    public required Func<string, string> HistoryHeading { get; init; }
    public required string HistoryEmpty { get; init; }
    public required Func<string, string> HistoryToday { get; init; }
    public required string CleanupReportNotLooked { get; init; }
    public required Func<DateOnly, string, string> HistoryBar { get; init; }
    public required Func<DateTimeOffset, string> GrewHeading { get; init; }
    public required string GrewNothing { get; init; }
    /// <summary>The "What grew" box after the first scan of a folder, when there is nothing to compare yet.</summary>
    public required string GrewFirstHeading { get; init; }
    public required string GrewFirstScan { get; init; }
    public required Func<string, string, string> GrewLine { get; init; }
    /// <summary>As <see cref="GrewLine"/>, when the size before is not known exactly (SPC-03).</summary>
    public required Func<string, string, string> GrewAtLeast { get; init; }
    public required string WarningsHeading { get; init; }
    public required string WarnLevelLabel { get; init; }
    public required Func<int, string> WarnLevelChoice { get; init; }
    public required string CheckAtSignIn { get; init; }
    public required string CheckAtSignInNote { get; init; }
    /// <summary>Q61 A: why Cetox opened at sign-in, and "Remind me in 7 days".</summary>
    public required Func<string, string, string, string> SignInOpened { get; init; }
    public required string RemindLater { get; init; }
    public required Func<DateTimeOffset, string> RemindLaterDone { get; init; }
    public required string WatchStartupName { get; init; }
    public required string IfRemoved { get; init; }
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

/// <summary>The words for one cleanable place: its name, what it is, and what removing it would cost.</summary>
public sealed record CleanupText(string Name, string Explain, string Loss);

public static class Texts
{
    /// <summary>
    /// The one format for numbers and dates in English sentences, whatever the PC's region (review R-04): a Hijri or
    /// Buddhist date, or "18.600 files (1.5 GB)", inside an English sentence looks broken and makes a pasted log
    /// ambiguous. Each English text with a number or date goes through <see cref="E"/>. A translated language gets
    /// its own format with its own words.
    /// </summary>
    public static readonly System.Globalization.CultureInfo EnglishFormat = System.Globalization.CultureInfo.GetCultureInfo("en-GB");

    private static string E(FormattableString text) => text.ToString(EnglishFormat);

    /// <summary>The words of a reason key; anything else (a message of Windows, a sentence of an older log) as it is.</summary>
    private static string EnglishReason(string reason)
    {
        var (key, value) = Cetox.Core.Actions.Reasons.Split(reason);
        return key switch
        {
            Cetox.Core.Actions.Reasons.Log => "Cetox could not write its action log first",
            Cetox.Core.Actions.Reasons.NotPlainPath => "not a full, plain Windows path",
            Cetox.Core.Actions.Reasons.PlaceNotPlain => "place folder is not a full, plain Windows path",
            Cetox.Core.Actions.Reasons.PlaceIsDrive => "place folder is a drive root",
            Cetox.Core.Actions.Reasons.PlaceTooGeneral => "place folder is too general",
            Cetox.Core.Actions.Reasons.OutsidePlace => "file is not inside its place",
            Cetox.Core.Actions.Reasons.ProtectedFolder => "file is in a protected folder",
            Cetox.Core.Actions.Reasons.PlaceHoldsProtected => "place contains a protected folder",
            Cetox.Core.Actions.Reasons.PersonalFolder => "file is in your personal folders and was not chosen by you",
            Cetox.Core.Actions.Reasons.PlaceHoldsPersonal => "place contains your personal folders",
            Cetox.Core.Actions.Reasons.MainFolder => "folder is or holds one of your main folders",
            Cetox.Core.Actions.Reasons.NotAdminPlace => "not a place of the administrator list",
            Cetox.Core.Actions.Reasons.NotWindowsPlace => "not a Windows place's file",
            Cetox.Core.Actions.Reasons.OutsideAdminPlace => "not inside a place of the administrator list",
            Cetox.Core.Actions.Reasons.TooRecent => "changed too recently for this place",
            Cetox.Core.Actions.Reasons.PlanUnread => "the plan could not be read",
            Cetox.Core.Actions.Reasons.PlanNotConfirmed => "the plan was not confirmed",
            Cetox.Core.Actions.Reasons.PlanEmpty => "the plan is empty",
            Cetox.Core.Actions.Reasons.PlanNotListed => "a file is not on the list made for this review",
            Cetox.Core.Actions.Reasons.PlanTwice => "a file is in the plan twice",
            Cetox.Core.Actions.Reasons.PlanWrongFields => "a file with fields that do not belong in this plan",
            Cetox.Core.Actions.Reasons.LeftoversOnlyBin => "program leftovers only go to the Recycle Bin",
            Cetox.Core.Actions.Reasons.NotLeftover => "not inside a leftover folder found on this PC",
            Cetox.Core.Actions.Reasons.FolderNowInUse => "a program started using one of these folders since the list was made; press Review again",
            Cetox.Core.Actions.Reasons.PlanChanged => "the plan was changed after your approval",
            Cetox.Core.Actions.Reasons.LeftoversOtherBin => "program leftovers go to the Recycle Bin of the account that moves them; an administrator can clean them while signed in",
            Cetox.Core.Actions.Reasons.BinTooSmall => "the Recycle Bin is too small for these files",
            Cetox.Core.Actions.Reasons.NotStartupEntry => "an entry is not on this PC's list of startup apps for everyone",
            Cetox.Core.Actions.Reasons.HelperNotStarted => "the administrator helper did not start",
            Cetox.Core.Actions.Reasons.HelperNotStartedByWindows => "Windows did not start the administrator helper",
            Cetox.Core.Actions.Reasons.HelperStopped => "the administrator helper stopped",
            Cetox.Core.Actions.Reasons.HelperSilent => "the administrator helper did not answer",
            Cetox.Core.Actions.Reasons.HelperIdle => "the administrator helper did nothing",
            Cetox.Core.Actions.Reasons.HelperStranger => "another program answered instead of the administrator helper",
            Cetox.Core.Actions.Reasons.HelperNoRights => "the helper did not get administrator rights",
            Cetox.Core.Actions.Reasons.HelperBadCommand => "the helper's command line was refused",
            Cetox.Core.Actions.Reasons.HelperStoppedUnknown => "the administrator helper stopped; not known whether removed",
            Cetox.Core.Actions.Reasons.NoAnswerFor => "the administrator helper did not say what happened to it",
            Cetox.Core.Actions.Reasons.ListUnread => "the list could not be read",
            Cetox.Core.Actions.Reasons.ResultUnread => "the result could not be read",
            Cetox.Core.Actions.Reasons.NoProgramFile => "Cetox's own program file was not found",
            Cetox.Core.Actions.Reasons.RunsFromTemp => "Cetox runs from the temporary folder; it never asks for administrator rights from there",
            Cetox.Core.Actions.Reasons.NotDriverName => "not a driver package name",
            Cetox.Core.Actions.Reasons.BatchBroken => "Cetox stopped the batch after an unexpected error",
            Cetox.Core.Actions.Reasons.NoCopyNamed => "no copy that stays is named",
            Cetox.Core.Actions.Reasons.HoldingFull => "the holding drive is full",
            Cetox.Core.Actions.Reasons.KeeperGone => "the copy that stays is not there any more",
            Cetox.Core.Actions.Reasons.KeeperChanged => "the copy that stays has changed since the review",
            Cetox.Core.Actions.Reasons.KeeperUnread => "the copy that stays could not be read to compare it (it may be only online now)",
            Cetox.Core.Actions.Reasons.KeeperDiffers => "the copy that stays no longer holds the same as this one",
            Cetox.Core.Actions.Reasons.HeldNameTaken => "held; a file with the same name is there again",
            Cetox.Core.Actions.Reasons.StoppedBeforeFile => "Cetox stopped before this file",
            Cetox.Core.Actions.Reasons.RemovedBeforeStop => "removed before Cetox stopped",
            Cetox.Core.Actions.Reasons.StoppedNotSeen => "Cetox stopped, and Windows does not let it see whether this file is still there",
            Cetox.Core.Actions.Reasons.PathTooLong => "its path is too long for the Recycle Bin (260 characters or more)",
            Cetox.Core.Actions.Reasons.TargetElsewhere => "the target folder is not where it should be, so nothing was copied there",
            Cetox.Core.Actions.Reasons.CopyLength => "the copy has a different length",
            Cetox.Core.Actions.Reasons.HeldNotOurs => "the held copy is not the file Cetox put there, so it was not put back",
            Cetox.Core.Actions.Reasons.CopyDiffers => "the copy differs from the original",
            Cetox.Core.Actions.Reasons.StopWhileCopying => "Stop was pressed while this file was being copied",
            Cetox.Core.Actions.Reasons.Changed => "changed since the review",
            Cetox.Core.Actions.Reasons.HardLinks => "it has other names on the disk (hard links), so removing it would free nothing",
            Cetox.Core.Actions.Reasons.OnlineOnly => "it is only online now, so removing it here would first download it and then remove it from your cloud",
            Cetox.Core.Actions.Reasons.Elsewhere => "its real place is not the listed one (a link, a network folder or a substituted drive)",
            Cetox.Core.Actions.Reasons.BinLost => "it is gone from its folder, but Cetox did not find it in the Recycle Bin: Windows may have deleted it permanently",
            Cetox.Core.Actions.Reasons.BinWouldDelete => "not moved: Windows would have deleted it permanently",
            Cetox.Core.Actions.Reasons.BatchNotFound => "Cetox could not find this batch in its holding area",
            Cetox.Core.Actions.Reasons.NewerFile => "a newer file has that name",
            Cetox.Core.Actions.Reasons.NoFingerprint => "Cetox has no fingerprint of this copy, so it does not put it back",
            Cetox.Core.Actions.Reasons.HeldMissing => "the held copy is missing",
            Cetox.Core.Actions.Reasons.StopBeforeBatch => "Stop was pressed before this batch",
            Cetox.Core.Actions.Reasons.RemovedFromHolding => "removed from the holding area",
            Cetox.Core.Actions.Reasons.GoneFromHolding => "was already gone from the holding area",
            Cetox.Core.Actions.Reasons.HeldChanged => "the held copy changed since Cetox put it there; left alone",
            Cetox.Core.Actions.Reasons.NotMoved => "not moved",
            Cetox.Core.Actions.Reasons.NotInHolding => "not in the holding area",
            Cetox.Core.Actions.Reasons.RestoredBeforeStop => "restored before Cetox stopped",
            Cetox.Core.Actions.Reasons.NoteBatch => "Cetox stopped during this batch; worked out from the disk",
            Cetox.Core.Actions.Reasons.NoteListSetRight => "the holding list was set right at start",
            Cetox.Core.Actions.Reasons.NoteRestore => "Cetox stopped during a restore; worked out from the disk",
            Cetox.Core.Actions.Reasons.NoteRemoval => "Cetox stopped during a removal; worked out from the disk",
            Cetox.Core.Actions.Reasons.RestoredAs => $"restored as {value}",
            Cetox.Core.Actions.Reasons.CopyKeptAs => $"Cetox stopped while copying it; what was copied is kept as {value}",
            Cetox.Core.Actions.Reasons.DriveFull => $"{value} is full",
            Cetox.Core.Actions.Reasons.BinCode => $"Windows could not move it to the Recycle Bin (code {value})",
            Cetox.Core.Actions.Reasons.NotOldDriver => $"{value} is not an old driver on this PC",
            Cetox.Core.Actions.Reasons.DevicesUnread => $"Windows' list of devices could not be read (code {value}), so no driver is called unused.",
            Cetox.Core.Actions.Reasons.NoteRestored => "restored",
            Cetox.Core.Actions.Reasons.NoteHelperStopped => "the administrator step stopped; not known what was removed",
            _ => reason,
        };
    }

    public static readonly TextSet English = new()
    {
        AppTitle = "Cetox PC",
        NavOverview = "Overview",
        NavSpace = "Space",
        NavStartup = "Startup apps",
        NavRunning = "Running apps",
        NavWindows = "Windows settings",
        SwitchesHeading = "Windows settings",
        WindowsIntro = "Four Windows settings that can make the PC feel slower. Cetox changes one only when you click, and Undo puts it back. You can also change them in Windows' own Settings.",
        Switch = id => id switch
        {
            Cetox.Core.Tweaks.SwitchId.Animations => ("Animation effects", "Windows animates windows and menus when they open and close.", "Off: windows appear at once and the PC feels quicker; it looks less smooth."),
            Cetox.Core.Tweaks.SwitchId.Tips => ("Tips and suggestions", "Windows shows tips and suggestions while you use it, which runs in the background.", "Off: no more tips; nothing else changes."),
            Cetox.Core.Tweaks.SwitchId.PowerMode => ("Power mode", "How Windows balances speed against power use (Settings → System → Power).", "\"Best performance\" when plugged in is quicker; it uses more power and the fan may run more. Windows lets only its own Settings change this."),
            _ => ("Apps working in the background", "Apps from the Microsoft Store may keep working when you are not using them.", "Set per app in Settings → Apps → Installed apps → (app) → Advanced options → Background apps permissions. Windows lets only its own Settings change this."),
        },
        SwitchLocked = "Set by your organization",
        SwitchUnknown = "Not known",
        SwitchOn = "On",
        SwitchOff = "Off",
        SwitchPerApp = "Set per app",
        SwitchTurnOff = "Turn off",
        SwitchTurnOn = "Turn on",
        SwitchChanged = on => on ? "Turned on. Undo puts it back." : "Turned off. Undo puts it back.",
        SwitchNotChanged = why => why switch
        {
            "log" => "Not changed, because Cetox could not write its action log first. Is the disk full?",
            "locked" => "Not changed: your organization sets this.",
            _ => E($"Not changed ({why})."),
        },
        OpenPowerSettings = "Open Windows' power settings",
        OpenAppsSettings = "Open Windows' installed apps",
        PowerOpened = "Windows' power settings are open: choose a power mode there.",
        AppsOpened = "Windows' installed apps are open: choose an app, then ⋯ → Advanced options.",
        PowerSaver = "Battery saver",
        PowerBetterBattery = "Best power efficiency",
        PowerBalanced = "Balanced",
        PowerBest = "Best performance",
        PowerGame = "Game mode",
        PowerMixedReality = "Mixed reality",
        NavStatus = "Windows status",
        NavReport = "Report",
        StatusHeading = "Windows status",
        StatusIntro = "Security, updates, disk health and the problems Windows recorded.",
        NavAbout = "About",
        LooksOnly = "Cetox changes nothing without your approval and sends nothing about you or your PC anywhere. It goes online only for the two things you allow: checking for updates, and the internet check on Windows status.",

        OverviewHeading = "This PC",
        WindowsHeading = "Windows",
        EditionLabel = "Edition",
        VersionLabel = "Version",
        BuildLabel = "Build",
        DrivesHeading = "Drives",
        DriveUnreadable = "could not be read",
        Unknown = "unknown",
        FreeOfTotal = (free, total, percent) => E($"{free} free of {total} ({percent:0.0}%)"),
        LowSpaceWarning = "Less than 10% free. Windows can slow down or misbehave when its drive is this full.",
        ScanDrive = drive => E($"See what fills {drive}"),
        FindingLowSpaceTitle = (drive, free, total, pct) => E($"{drive} has {free} free of {total} ({pct:0.0}%)"),
        FindingLowSpaceDetail = level => level <= 10 ? E($"Below {level}% free, Windows updates can fail and the PC can slow down.") : E($"Below your warning level of {level}% free."),
        FindingStartupTitle = n => n == 1 ? "1 program starts when you sign in" : E($"{n} programs start when you sign in"),
        FindingStartupDetail = "Each one adds a little to the sign-in time. Turn off the ones you don't need on Startup apps; you can turn them on again there.",
        ReviewAction = "Review",
        NothingToLookAt = "Nothing to look at right now.",
        StillReadingStatus = "Still reading the Windows status…",
        StatusPartlyRead = "Nothing worth a look was found, but part of the Windows status could not be read. Windows status shows which part.",
        StatusNotRead = "Could not read the Windows status, so Cetox cannot say that all is well. Windows status shows what failed.",
        WorthALookPlain = "Worth a look",
        WorthALook = n => E($"Worth a look · {n}"),
        AtAGlance = "At a glance",
        LookedAt = time => E($"Looked at {time:HH:mm} · Cetox changed nothing"),
        LookAgain = "Look again",
        TileMemory = "Memory in use",
        OfTotal = total => E($"of {total}"),
        TileHeaviest = "Heaviest app now",
        HeaviestDetail = (memory, cpu) => E($"{memory} · {cpu} processor"),
        TileStartup = "Startup apps",
        StartupOnOff = off => E($"on · {off} off"),
        TileWindows = "Windows",
        DriveFreeOf = (free, total) => E($"{free} free of {total}"),

        SpaceHeading = "Where did the space go?",
        SpaceIntro = "Pick a drive or a folder. Cetox lists folders and adds up their sizes. It opens no file.",
        ChooseFolder = "Choose a folder…",
        Scan = "Scan",
        Stop = "Stop",
        ScanRunning = (files, size) => E($"Scanning… {Files(files)}, {size} so far"),
        ScanDone = (files, folders, seconds) => E($"Done: {Files(files)} in {Many(folders, "folder")}, {seconds:0.0} seconds."),
        ScanStopped = "Stopped. The sizes shown cover only what was scanned.",
        ScanFailed = reason => E($"The scan stopped with an error: {reason}"),
        OpenFolderGone = "This folder is not there any more. Scan again to see what is there now.",
        OpenFolderFailed = reason => E($"The folder could not be opened: {reason}"),
        MeasureFailed = reason => E($"Measuring failed: {reason}. Press Refresh to try again."),
        StatusReadFailed = reason => $"Could not read Windows status: {reason}. Press Look again to try again.",
        HelpButton = "Help for this page",
        HelpClose = "Close",
        HelpAgainKey = button => $"The F5 key does the same as \"{button}\".",
        HelpFor = page => page switch
        {
            "Overview" => "A short look at this PC: memory, the heaviest app, startup apps, Windows and your drives. Cards under \"Worth a look\" say what may need you and open the page about it. Looking changes nothing.",
            "Space" => "Pick a drive or folder and press Scan: Cetox adds up folder sizes, biggest first, and lists the biggest files. It opens no file and removes nothing. To free space, Open Clean up.",
            "Cleanup" => "Look measures the places that usually fill a PC. The four cards are categories: open one to see its places. The lists in Your files may overlap. Tick places and press Review: you see every file before anything happens, and you decide what happens to those files: keep them in the holding area (on one of your drives, for some days, so you can bring them back; after that Cetox asks before they go for good), send them to the Recycle Bin, or delete them for good. A place without a tick box says why, and where Windows can do it.",
            "Startup" => "Programs that start when you sign in. Tick some and turn them off or on at startup with Windows' own switch; nothing is deleted. Undo puts the last change back. It takes effect the next time you sign in.",
            "Running" => "Programs using the most memory and processor right now. A program with a window can be asked to close, as if you closed it yourself; Cetox never ends a program by force.",
            "Windows" => "Windows settings that make a PC feel heavy, each with what it does. Changes use Windows' own documented switches, and each can be set back the same way.",
            "Status" => "How Windows is doing: security, updates, disks, sign-in and recorded problems, each with one plain sentence. Reading it changes nothing. The network check runs only when you press its button.",
            "Report" => "A report to send to whoever helps you with your PC: text to copy or a PDF. Your user folder is shown as %USERPROFILE%, never your user name or PC name; tick Hide file names to hide those too.",
            "About" => "The version, updates (only after you agree), the diagnostic log and where to report a problem. Anything posted on GitHub is public, so check a copied log before you paste it there.",
            _ => "",
        },
        UnexpectedError = reason => E($"Something went wrong: {reason}\n\nIf Cetox was cleaning, Clean up → Show log says what was done. About → Copy diagnostic log copies the details to send to whoever helps you, or About → Report on GitHub opens a public page for a report."),
        OddNamesNote = count => E($"Not included: {Many(count, "folder")} {(count == 1 ? "whose name ends" : "whose names end")} with a dot or a space. Windows itself cannot handle such names."),
        UnreadableNote = count => E($"{Many(count, "folder")} could not be read (often system folders that need administrator rights). {(count == 1 ? "Its" : "Their")} size is not included."),
        CloudOnlyNote = size => E($"{size} of cloud files appear here but take no space on this drive (online-only)."),
        HardlinkNote = "A file with several names (hard links, common in the Windows folder) may be counted more than once.",
        ColumnFolder = "Folder",
        ColumnSize = "Size",
        ColumnShare = "Share",
        ColumnFile = "File",
        ColumnModified = "Last changed",
        ScanDoneSize = (size, files, folders, seconds) => E($"Done: {size} in {Files(files)} and {Many(folders, "folder")}, {seconds:0.0} seconds."),
        BiggestFilesHeading = "Biggest files",
        SpaceView = "View",
        SpaceViewList = "List",
        SpaceViewMap = "Map",
        MapUp = "Up",
        MapHint = "The bigger the area, the bigger the folder. Click a folder to open it, or use the arrow keys, Enter and Backspace.",
        MapEmpty = "Nothing here takes any space.",
        MapSmallFolders = n => n == 1 ? "1 small folder" : E($"{n:N0} smaller folders"),
        FolderTreeHeading = "Folders, biggest first",
        OwnFiles = "(files directly in this folder)",
        LinkNotFollowed = "link to another place, not followed",
        NotComplete = "not complete",
        OpenFolder = "Open folder",
        OpenFolderNamed = path =>
        {
            var name = path.TrimEnd('\\', '/').Split('\\', '/')[^1];
            if (name.Length == 0 || name.EndsWith(':')) name = path; // a drive: "D:\"
            return "Open " + (name.Length <= 36 ? name : name[..(char.IsHighSurrogate(name[34]) ? 34 : 35)].TrimEnd() + "…"); // no sign is cut in half
        },

        StartupHeading = "Programs that start when you sign in",
        StartupIntro = "Programs that start when you sign in. Tick programs and turn them off or on at startup. This uses Windows' own switch, so you can also undo it in Windows. It takes effect the next time you sign in; nothing is deleted.",
        ColumnName = "Name",
        ColumnPublisher = "Publisher",
        ColumnStartsFor = "Starts for",
        ColumnState = "State",
        ColumnProgram = "Program",
        ScopeThisUser = "You",
        ScopeAllUsers = "Everyone",
        StartupTurnOff = n => n == 0 ? "Turn off at startup" : E($"Turn off at startup ({n:N0})"),
        StartupTurnOn = n => n == 0 ? "Turn on at startup" : E($"Turn on at startup ({n:N0})"),
        StartupChanged = (on, n) => on ? E($"Turned on at startup: {n:N0}. They start again the next time you sign in.") : E($"Turned off at startup: {n:N0}. They no longer start the next time you sign in; programs open now stay open."),
        StartupNotChanged = (name, why) => why switch
        {
            "admin" => E($"{name}: starts for everyone, so changing it needs administrator rights, which this account does not have. Ask your IT department."),
            "declined" => E($"{name}: not changed, because you said no at Windows' prompt."),
            "unusual" => E($"{name}: Windows keeps an unusual value for it, so Cetox leaves it alone. Change it in Settings → Apps → Startup."),
            "task-admin" => E($"{name}: not changed, because Windows asks for administrator rights for this scheduled task. An administrator can change it in Windows' Task Scheduler."),
            "windows-only" => E($"{name}: only Windows' own settings can turn it off or on."),
            "gone" => E($"{name}: not there any more, so there was nothing to turn off or on. The list is up to date again."),
            "log" => E($"{name}: not changed, because Cetox could not write its action log first. Is the disk full?"),
            _ => E($"{name}: not changed ({EnglishReason(why)})."),
        },
        StartupUndo = "Undo",
        AppClose = "Close",
        AppCloseName = app => E($"Close {app}"),
        AppClosed = (app, asked, open) => asked == 0
            ? E($"{app} has no window Cetox can ask to close. Quit it from its icon near the clock, or turn it off on Startup apps. Cetox never ends a program by force.")
            : open == 0 ? E($"{app} closed.")
            : E($"{app} was asked to close and is still open: it may be asking you to save, or have more windows. Cetox never ends a program by force."),
        AppStartAgain = "Start again",
        AppCloseNotLogged = app => E($"{app} was not asked to close: Cetox could not write its action log first. Is the disk full?"),
        AppStarted = (app, error) => error switch
        {
            null => E($"{app} started again. A document that was open in it is not opened again."),
            "log" => E($"{app} was not started: Cetox could not write its action log first."),
            "not-allowed" => E($"{app} was not started: Cetox only starts the app's own program file."),
            _ => E($"{app} was not started: {error}"),
        },
        ColumnAction = "Action",
        StartupAllUsersAsk = "For everyone on this PC: Windows asks for administrator rights",
        StartupTickName = name => E($"Choose {name}"),
        ColumnChoose = "Choose",
        StartupLogLine = (time, on, names) => E($"{time.ToLocalTime():d MMM yyyy, HH:mm} · Startup: turned {(on ? "on" : "off")} · {names.Count:N0} {(names.Count == 1 ? "app" : "apps")} · {string.Join(", ", names.Take(5))}{(names.Count > 5 ? ", …" : "")}"),
        StateOn = "On",
        StateOff = "Off",
        FileMissing = "program file not found",
        StartupHelp = help => help switch
        {
            Cetox.Core.Startup.StartupHelp.Security => "Part of Windows Security: leave it on.",
            Cetox.Core.Startup.StartupHelp.Sound => "Belongs to the sound of this PC: leave it on.",
            Cetox.Core.Startup.StartupHelp.Touchpad => "Belongs to the touchpad: leave it on.",
            Cetox.Core.Startup.StartupHelp.CloudFiles => "Keeps your cloud files up to date: leave it on if you use it.",
            _ => "Safe to turn off: it starts when you open it.",
        },
        PdfFiles = "PDF",
        TextFiles = "Text",
        StartupListNote = "Store apps can only be turned off or on in Windows' own settings; the button opens them. Not listed: Windows' own scheduled tasks, and tasks this account may not see.",
        StartupOpenWindows = "Open Windows' startup settings",
        StartupOpenFailed = "Windows could not open the page. Go to Settings → Apps → Startup yourself.",
        StartupInWindows = "In Windows",
        StartupReading = "Reading the startup list…",
        StartupKind = source => source switch
        {
            Cetox.Core.Startup.StartupSource.StoreApp => "Store app",
            Cetox.Core.Startup.StartupSource.ScheduledTask => "Scheduled task",
            _ => null,
        },
        StartupUnread = sources => "Could not be read: " + string.Join(", ", sources.Distinct().Select(x => x switch
        {
            Cetox.Core.Startup.StartupSource.StoreApp => "Store apps",
            Cetox.Core.Startup.StartupSource.ScheduledTask => "scheduled tasks",
            Cetox.Core.Startup.StartupSource.StartupFolder => "a Startup folder",
            _ => "a list in the registry",
        })) + ". There may be more entries than shown.",
        StartupSummary = (on, total) => E($"{on} of {total} start automatically."),

        RunningHeading = "Programs using the most memory and processor now",
        RunningIntro = "The programs using the most memory and processor now. A program with a window can be closed here. Memory is the program's own (private) memory. Processor is its share of the whole PC over one second.",
        Refresh = "Refresh",
        Measuring = "Measuring for one second…",
        ColumnApp = "Program",
        ColumnProcesses = "Processes",
        ColumnMemory = "Memory",
        ColumnProcessor = "Processor",

        ReportHeading = "Report",
        ReportIntro = "A summary to paste into a chat or a ticket. Your user folder is replaced by the placeholder %USERPROFILE%.",
        CopyReport = "Copy report",
        CopiedNotice = "Copied. Paste it where you need it.",
        ClipboardBusy = "Another program is using the clipboard. Press the button again.",
        SelfTestHeading = "Self-test",
        RunSelfTest = "Run self-test",
        CopySelfTest = "Copy self-test results",
        HideFileNames = "Hide file and folder names",
        Licences = "Licences",
        LicencesMissing = "The licence file is not beside this Cetox. It is part of every download on the Releases page.",
        HiddenFileName = ext => E($"({ext} file)"),
        HiddenFileNameNoType = "(file)",
        CopyResults = "Copy results",
        CrashNotice = when => E($"Cetox closed unexpectedly on {when.ToLocalTime():d MMM, HH:mm}. What happened is saved in crash.log in Cetox's app folder on this PC; nothing was sent anywhere. If it was cleaning, see Clean up for what was done."),
        LogNoReason = "no reason given",
        ReasonWords = EnglishReason,
        ErrorCodeHeading = "Explain an error code",
        ErrorCodeIntro = "Type or paste an error code from a Windows message. Cetox looks it up in its own list; nothing goes online.",
        ErrorCodeLabel = "Error code",
        ErrorCodeButton = "Explain",
        ErrorCodeSaid = a => a.Kind switch
        {
            Cetox.Core.Errors.ErrorAnswerKind.Known => $"{a.Code}: {a.Meaning}{Environment.NewLine}What to do: {a.NextStep}",
            Cetox.Core.Errors.ErrorAnswerKind.Unknown => $"{a.Code}: Cetox does not know this code, and it does not guess. Search for the code together with the name of the program that showed it.",
            Cetox.Core.Errors.ErrorAnswerKind.DeviceManager => $"Code {a.Code}: this looks like a code of Device Manager. Those are not in Cetox's list, and the same number means something else as a Windows error. The sentence in front of the code says what is wrong with the device.",
            Cetox.Core.Errors.ErrorAnswerKind.NotACode => "There is no error code in this that Cetox can read. It looks like 0x80070005, 80070005, -2147024891 or 5.",
            _ => "Type or paste a code first, for example 0x80070005.",
        },
        JoinLetters = letters => letters.Count < 2 ? string.Concat(letters) : string.Join(", ", letters.Take(letters.Count - 1)) + " and " + letters[^1],
        AdviceHeading = "Advice about memory and drives",
        AdviceIntro = "Only from what Cetox measured or read on this PC. Memory is measured while Cetox is open and by the check at sign-in, if you switched it on.",
        AdviceMemoryTitle = "Memory",
        AdviceMemoryNotRead = "Windows did not say how much memory there is: it could not be read, so there is no advice.",
        AdviceNotEnoughMeasured = (n, need) => E($"Not enough measured yet: {Many(n, "day")} of at least {need:N0}. No advice until then."),
        AdviceMoreMemoryTitle = "More memory would help this PC",
        AdviceMoreMemory = (tight, days, size) => E($"The memory was nearly full (85 % or more in use on average) on {tight:N0} of {Many(days, "measured day")}. Installed: {size}. Closing programs helps too."),
        AdviceMemoryEnoughTitle = "The memory is enough on most days",
        AdviceMemoryEnough = (tight, days, size) => E($"It was nearly full (85 % or more in use on average) on {tight:N0} of {Many(days, "measured day")}. Installed: {size}. ")
            + (tight == 0 ? "More memory would change little." : "More memory would help only on days like those."),
        AdviceDriveTitle = on => $"Drive {on}",
        AdviceDrivesTitle = "Drives",
        AdviceDrivesNotRead = "Windows did not list the drives: they could not be read, so there is no advice.",
        AdviceReplaceTitle = on => $"Drive {on} should be replaced",
        AdviceReplace = "Windows reports that it is failing or worn. First copy your files to another drive, then have it replaced.",
        AdviceFasterTitle = on => $"An SSD would make this PC faster ({on})",
        AdviceFaster = "Windows runs from a hard disk (HDD), which is much slower than an SSD. Moving Windows to an SSD speeds up starting and opening programs.",
        AdviceFullTitle = on => $"Drive {on} is nearly full",
        AdviceFull = free => E($"Only {Math.Floor(free * 10) / 10:0.#} % is free, and that leaves little room to work. Free some space first, for example with Clean up; that needs no new drive."),
        AdviceDriveFineTitle = on => $"Drive {on} is fine",
        AdviceDriveFine = (type, free) => E($"{(type.Length > 0 ? type + ", " : "")}healthy by Windows' own check, {free:0} % free."),
        AdviceHealthWord = "its health",
        AdviceFreeWord = "its free space",
        AdviceTypeWord = "whether it is an SSD or a hard disk",
        AdviceDriveNotRead = what => $"This could not be read: {what}. So Cetox does not call the drive fine.",
        AdviceWord = k => k switch
        {
            Cetox.Core.Hardware.AdviceKind.MemoryEnough or Cetox.Core.Hardware.AdviceKind.DriveFine => "Fine",
            Cetox.Core.Hardware.AdviceKind.ReplaceDrive => "Problem",
            Cetox.Core.Hardware.AdviceKind.CouldNotRead => "Could not read",
            Cetox.Core.Hardware.AdviceKind.NotEnoughMeasured => "Not yet",
            _ => "Worth a look",
        },
        ErrorCodeWords = new Dictionary<uint, ErrorCodeText>
        {
            [0x80004005] = new("An unnamed error: Windows only says that something failed.", "The code alone does not tell the cause. Restart the PC and try again; if it comes back, look for the message together with the program's name."),
            [0x8000FFFF] = new("Something happened that Windows did not expect.", "Restart the PC and try again."),
            [0x80040154] = new("A part of a program is not registered with Windows, often because it was not installed completely.", "Install the app again from its maker's own page. If it comes back, tell the maker the code."),
            [0x80070002] = new("Windows did not find a file it needed.", "Check that the file is still where it was. If an app or an update says this, start it again; if it comes back, install it again."),
            [0x80070003] = new("Windows did not find a folder on the way to the file.", "Check that the folder still exists and that the drive is connected."),
            [0x80070004] = new("Too many files are open at once.", "Close some programs or restart the PC, then try again."),
            [0x80070005] = new("Access denied: Windows did not allow this, because your account has no permission or a security program stopped it.", "Try again as an administrator. On a company PC, ask your IT department."),
            [0x80070008] = new("There was not enough free memory for this.", "Close programs you do not need or restart the PC, then try again."),
            [0x8007000D] = new("The data is not in a form Windows can use; a file may be damaged.", "Download or copy the file again. If Windows Update says this, restart the PC and check for updates again."),
            [0x8007000E] = new("There was not enough free memory for this.", "Close programs you do not need or restart the PC, then try again."),
            [0x8007000F] = new("Windows did not find the drive.", "Check that the drive is connected and shows in File Explorer."),
            [0x80070013] = new("The drive or card is write-protected.", "Look for a small lock switch on the card or stick, or use another drive."),
            [0x80070015] = new("The device is not ready.", "Check that it is connected and, for a card or disc, that one is inserted. Then try again."),
            [0x80070017] = new("Windows read damaged data from the drive.", "Save your files to another drive first. Then look at the drive's health on this page."),
            [0x80070020] = new("Another program is using the file.", "Close the program that uses it, or restart the PC, then try again."),
            [0x80070021] = new("Another program has locked a part of the file.", "Close the program that uses it, or restart the PC, then try again."),
            [0x80070027] = new("The drive is full.", "Free some space, for example with Clean up, then try again."),
            [0x80070035] = new("Windows did not find the other computer or shared folder on the network.", "Check the name and that the other computer is on. Away from the office, you may need the VPN first."),
            [0x80070043] = new("Windows did not find a shared folder with this name.", "Check the name after the computer's name, or ask the person who shares it."),
            [0x80070057] = new("A program gave Windows a value it cannot use.", "Restart the program and try again. If it comes back, look for an update of the program."),
            [0x80070070] = new("There is not enough free space on the drive.", "Free some space, for example with Clean up, then try again."),
            [0x8007007B] = new("The file or folder name is not allowed.", "Leave out the signs \\ / : * ? \" < > | in the name."),
            [0x8007007E] = new("A part (a DLL file) that the program needs is missing.", "Install the app again from its maker's own page. If it comes back, tell the maker the code."),
            [0x8007007F] = new("A part (a DLL file) of the program does not fit the rest of it.", "Install the app again from its maker's own page. If it comes back, tell the maker the code."),
            [0x800700C1] = new("The file is not a program this Windows can run: it is damaged or made for another kind of PC.", "Download it again from its maker's own page, in the version for your Windows."),
            [0x800700CE] = new("The file name with its folders is too long.", "Move the file to a folder with a shorter path, or shorten the name."),
            [0x800700E1] = new("The antivirus stopped it, because it takes the file for a virus or unwanted software.", "Leave the file alone. Look in Windows Security → Protection history for what was found."),
            [0x8007010B] = new("The folder name is not valid.", "Check the folder in the message or in the shortcut."),
            [0x800702E4] = new("This needs administrator rights.", "Right-click the program and choose Run as administrator. On a company PC, ask your IT department."),
            [0x8007041D] = new("A Windows service did not answer in time.", "Restart the PC and try again."),
            [0x80070422] = new("A Windows service this needs is turned off.", "If Windows Update says this, its service was turned off by a program or by your IT department; ask who did it before you change it."),
            [0x80070424] = new("A Windows service this needs is not installed.", "Install the program it belongs to again."),
            [0x8007045D] = new("The drive or device did not answer correctly.", "Save your files to another drive first. Then check the cable, and look at the drive's health on this page."),
            [0x800704C7] = new("The action was cancelled, by you or by a program.", "Nothing to repair. Start it again if you want it."),
            [0x800704EC] = new("A rule on this PC blocks the program.", "The rule is usually set by a company. Ask your IT department."),
            [0x8007052E] = new("The user name or password is not right.", "Type both again, and check Caps Lock and the keyboard language."),
            [0x80070570] = new("The file or folder is damaged and cannot be read.", "Save your other files first. Then right-click the drive → Properties → Tools → Check."),
            [0x800705B4] = new("It took too long, and Windows gave up waiting.", "Try again. If it comes back, restart the PC."),
            [0x80070643] = new("An installation did not finish.", "Restart the PC and install it again. If Windows Update says this, check for updates again."),
            [0x80070652] = new("Another installation is still running.", "Wait until it has finished, or restart the PC, then try again."),
            [0x80070666] = new("Another version of this program is already installed.", "Often there is nothing to do: a version is there already. Only if the program itself does not work, uninstall it in Settings → Apps and install it again. Leave shared parts such as Visual C++ alone."),
            [0x800706BA] = new("A Windows service or another computer did not answer.", "Restart the PC. If a printer or another computer is meant, check that it is on."),
            [0x80070BC2] = new("It is installed, and Windows needs a restart to finish.", "Restart the PC."),
            [0x80072EE2] = new("The server did not answer in time.", "Check that other websites open. If they do, pause your VPN if you use one and try again. On a company PC, ask your IT department. Keep the firewall on."),
            [0x80072EE7] = new("The address of the server was not found; often there is no internet connection.", "Check that other websites open. If they do, pause your VPN if you use one and try again. On a company PC, ask your IT department. Keep the firewall on."),
            [0x80072EFD] = new("No connection to the server could be made.", "Check that other websites open. If they do, pause your VPN if you use one and try again. On a company PC, ask your IT department. Keep the firewall on."),
            [0x80072EFE] = new("The connection to the server was cut off.", "Check that other websites open. If they do, pause your VPN if you use one and try again. On a company PC, ask your IT department. Keep the firewall on."),
            [0x80072F8F] = new("No secure connection to the server could be made; often the PC's date or time is wrong.", "Check the date and time in Settings → Time & language, then try again."),
            [0x80073712] = new("Files that Windows needs for updates are damaged.", "Check for updates again. If it comes back: on Windows 11 Settings → System → Recovery → Fix problems using Windows Update, on Windows 10 Settings → Update & Security → Troubleshoot. On a company PC, ask your IT department."),
            [0x80073CF0] = new("The app package could not be opened.", "Download the app again, best from the Microsoft Store."),
            [0x80073CF3] = new("The app needs another part that is missing or too old.", "Open the Microsoft Store → Library, get all updates, then install the app again."),
            [0x80073CF9] = new("A Microsoft Store app could not be installed.", "Restart the PC and install it again from the Microsoft Store."),
            [0x80073CFB] = new("The app is already installed.", "Uninstall it in Settings → Apps first if you want to install it again."),
            [0x80073D02] = new("The app could not be updated, because it or a part of it is open.", "Close the app, or restart the PC, then update again."),
            [0x800F081F] = new("Windows did not find the files to repair or add a part of itself.", "Check for updates again. If it comes back: on Windows 11 Settings → System → Recovery → Fix problems using Windows Update, on Windows 10 Settings → Update & Security → Troubleshoot. On a company PC, ask your IT department."),
            [0x800F0831] = new("An earlier update that this one builds on is missing or damaged.", "Check for updates again. If it comes back: on Windows 11 Settings → System → Recovery → Fix problems using Windows Update, on Windows 10 Settings → Update & Security → Troubleshoot. On a company PC, ask your IT department."),
            [0x800F0922] = new("An update could not be put in place.", "Restart the PC, turn off a VPN and try again. If it comes back, ask your IT department."),
            [0x80240016] = new("An update cannot start, because another installation is running or a restart is waiting.", "Restart the PC, then check for updates again."),
            [0x80240017] = new("The update is not meant for this PC.", "Nothing to repair. Check for updates again to get the ones that are."),
            [0x8024001E] = new("Windows Update stopped, because its service or the PC was shutting down.", "Check for updates again after a restart."),
            [0x80240034] = new("An update could not be downloaded.", "Check the internet connection and the free space, then check for updates again."),
            [0x80244022] = new("The update server is busy.", "Try again in some hours. On a company PC, tell your IT department."),
            [0x8024402C] = new("Windows Update did not find the update server; a proxy or the network settings may be wrong.", "Check that other websites open. If they do, pause your VPN if you use one and try again. On a company PC, ask your IT department. Keep the firewall on."),
            [0xC0000005] = new("A program used memory in a way that is not possible, so Windows closed it.", "Update the program. If many programs do this, check the memory: search for Windows Memory Diagnostic."),
            [0xC000007B] = new("A part of the program is made for another kind of Windows (32 or 64 bit) or is damaged.", "Install the app again from its maker's own page. If it comes back, tell the maker the code."),
            [0xC0000135] = new("A part (a DLL file) that the program needs is missing.", "Install the app again from its maker's own page. If it comes back, tell the maker the code."),
            [0xC0000142] = new("A part of the program could not start.", "Restart the PC. If it comes back, install the program again."),
            [0xC0000409] = new("A program noticed a fault in itself, and Windows closed it.", "Update the program or install it again."),
            [0xC1900101] = new("An upgrade of Windows was undone, usually because of a driver.", "Update the drivers from the PC maker's page, unplug extra devices and try again."),
            [0xC1900107] = new("An earlier upgrade of Windows is still being tidied up.", "Restart the PC, then try again."),
            [0xC1900200] = new("This PC does not have what the new Windows needs.", "Compare the PC with the requirements on Microsoft's page. Your present Windows keeps working."),
            [0xC1900208] = new("An installed app does not fit the new Windows and holds the upgrade back.", "Update or uninstall the app that the upgrade names, then try again."),
            [0xC190020E] = new("There is not enough free space for the new Windows.", "Free some space, for example with Clean up, then try again."),
        },
        LogReading = "Reading the log…",
        CopyLog = "Copy log",
        LogCopied = "Copied: the log as shown, newest first. Your user folder, user name and PC name are replaced by placeholders.",
        CrashCopy = "Copy details",
        CrashCopied = "Copied, with paths shortened and file names, your user name and the PC name hidden. Check it before you send it to anyone.",
        CrashDismiss = "OK",
        LogLeftKept = n => E($"the copy that stays is gone, changed or not readable {n:N0}"),
        LogLeftByCetox = n => E($"left alone by Cetox {n:N0}"),
        LogLeft = (o, n) => o switch
        {
            Cetox.Core.Actions.Outcome.SkippedChanged => E($"changed since the review {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedInUse => E($"in use by another program {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedGuard => E($"refused by the safety check {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedNoRoom => E($"holding drive full {n:N0}"),
            Cetox.Core.Actions.Outcome.Stopped => E($"not reached (stopped) {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedGone => E($"already gone {n:N0}"),
            _ => E($"Windows refused {n:N0}"),
        },
        Passed = "passed",
        Failed = "failed",
        ReportTitle = "Cetox PC report",
        ReportVersion = "Cetox version",
        ReportTime = "Time",
        ReportNoScan = "No space scan yet.",
        ReportScanOf = path => E($"Space scan of {path}"),
        ReportTopFolders = "Biggest folders",
        SelfTestTitle = "Cetox self-test",

        AboutHeading = "About Cetox PC",
        AboutText = "An honest PC health tool: it finds what makes a PC heavy or broken, explains it in plain words, and changes nothing without your approval.",
        AboutTagline = "Feeling C sick? Cetox.",
        LookGroup = "Colour mode",
        LookSystem = "System",
        LookLight = "Light",
        LookDark = "Dark",
        VersionLine = v => E($"Version {v}"),
        UpdatesHeading = "Updates",
        CheckForUpdates = "Check for updates",
        AutoCheck = "Check for updates when Cetox starts",
        Checking = "Checking…",
        UpToDate = "Cetox is up to date.",
        UpdateAvailable = v => E($"Cetox {v} is available"),
        WhatsNew = "What's new",
        NotStartedHoldingList = "Nothing was removed: Cetox could not write its list of the files to hold on this PC's own drive. Is that drive full? Try the Recycle Bin or free a little space first.",
        InCopiedFolder = "(in the copied folder above)",
        WhyListNoRoom = (size, recycle) => E($"The holding area is switched off: Cetox keeps a list of every held file on the Windows drive, and for so many files it needs about {size} there. That is more than is free{(recycle ? ", so the Recycle Bin is pre-selected." : ", and the Recycle Bin cannot take this batch either. Make room there, choose a way yourself, or tick fewer places.")}"),
        ReserveUsed = "The Windows drive was full, so Cetox used the small room it keeps for its own log to write this batch down. It makes that room again when the drive has space.",
        ReportOnGitHub = "Report on GitHub",
        IntroTitle = "How Cetox works",
        IntroSteps = "1. Look: Cetox measures what could be cleaned. This changes nothing.\n"
            + "2. Review: you see every file before anything happens to it.\n"
            + "3. Remove: you decide what happens to those files: keep them in the holding area for some days, send them to the Recycle Bin, or delete them for good. Until you press that button, nothing changes.",
        StartHereTitle = "Start here: see what could be cleaned",
        StartHereDetail = "Look only measures. You see every file before anything is removed.",
        StartHereAction = "Look now",
        LookFailed = reason => E($"Cetox could not finish looking: {EnglishReason(reason)}. Press Look to try again; nothing was changed."),
        ReviewFailed = reason => E($"Cetox could not list the files to review: {EnglishReason(reason)}. Press Back, then Review to try again; nothing was changed."),
        OpenWayFailed = reason => E($"Windows could not open it: {reason}."),
        ListSaveFailed = reason => E($"The list could not be saved: {reason}. Choose another folder and try again."),
        CleaningFailed = reason => E($"The cleaning stopped: {reason}. Clean up → Show log lists everything done before it stopped."),
        PdfSaveFailed = reason => E($"The PDF could not be saved: {reason}. Choose another folder and try again."),
        NetworkCheckFailed = reason => E($"The network check could not finish: {reason}. Press Check network to try again."),
        OverviewFactFailed = reason => E($"Could not be read: {reason}. Press Look again to try once more."),
        UpdateDownloadFailed = reason => E($"The update could not be downloaded: {reason}. Nothing was changed; try again now or later."),
        TryAgain = "Try again",
        CopyNoteForIt = "Copy note for IT",
        SeeWhatCanBeCleaned = "See what can be cleaned",
        SpaceToCleanup = "To free space, Clean up lists what can go. It changes nothing before you have seen the list and agreed.",
        OpenCleanup = "Open Clean up",
        NoteForItCopied = "The note for IT is copied: what these places are, where and how big. Paste it into a mail or ticket to your IT department; no password was needed.",
        GitHubPublic = "Anything posted on GitHub is public: anyone can read it. Check a copied log before you paste it there.",
        GitHubOpened = "GitHub's page for a new report opened in your browser. Paste the copied log only if you are happy for anyone to read it.",
        NoProjectLink = "This copy of Cetox was built without its web address, so it cannot open that page.",
        Website = "Website",
        ReleaseNotes = "Release notes",
        UpdateBusy = "Cetox is removing, holding or restoring files right now. Update when that has finished; nothing is downloaded before.",
        UpdateDownloading = (version, percent) => E($"Downloading Cetox {version}: {percent} % (Cetox restarts when it is done)"),
        HideWhatsNew = "Hide what's new",
        UpdateNow = "Update and restart",
        UpdateNotesHeading = v => E($"What is new in {v}:"),
        UpdateNoNotes = "This release has no notes. Read about it on Cetox's GitHub page before you update.",
        UpdateOlder = (offered, running) => E($"Version {offered} is offered, which is not newer than this one ({running}). Install it anyway? Only do this if you were told to."),
        UpdateInstallOlder = "Install the older version",
        UpdateOlderNotConfirmed = "Nothing was installed: the offered version is not newer than this one.",
        UpdateNothingOffered = "Nothing was installed: no new version is offered. Check again.",
        Later = "Later",
        UpdateFailed = reason => E($"Could not check for updates: {reason}. Nothing was changed."),
        UpdateProblem = p => p switch
        {
            Cetox.Core.Updates.UpdateProblem.NoConnection => "GitHub could not be reached; check the internet connection, or a company network may not allow it",
            Cetox.Core.Updates.UpdateProblem.Proxy => "the company's network asks for a sign-in that Cetox does not have; ask IT",
            Cetox.Core.Updates.UpdateProblem.TimedOut => "GitHub did not answer in time",
            Cetox.Core.Updates.UpdateProblem.TooManyRequests => "GitHub allows only so many questions an hour from one network, or the network blocks it; try again in an hour",
            Cetox.Core.Updates.UpdateProblem.ServerProblem => "GitHub answered with an error; try again later",
            Cetox.Core.Updates.UpdateProblem.DiskFull => "the drive is full",
            _ => "something went wrong; the details are in the diagnostic log (About, \"Copy diagnostic log\")",
        },
        NotInstalled = "Updates work in the installed version (Cetox-win-Setup.exe from the release page).",
        NoUpdateSource = "This build has no update source.",
        FirstRunQuestion = "Should Cetox check for new versions when it starts? It contacts GitHub only for that, and asks before updating.",
        Yes = "Yes",
        No = "No",
        SettingsNotSaved = "Your choice could not be saved (the settings file cannot be written). Cetox will ask again next time.",
        CouldNotRead = "Cetox could not read this. It may need administrator rights, or this PC does not have it.",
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
        StatusCounts = (attention, problems) => (problems, attention) switch { (0, 0) => "Everything Cetox checked looks fine.", (0, 1) => "1 thing worth a look, no problems.", (0, _) => E($"{attention} things worth a look, no problems."), (1, _) => E($"1 problem, {attention} worth a look."), _ => E($"{problems} problems, {attention} worth a look.") },
        NoProblemsRecorded = "Windows recorded none of the problems Cetox looks for.",
        CheckRecordedProblems = "Windows' record of problems",
        CheckTpm = "Security chip (TPM)",
        TpmPresent = v => E($"Present, version {v}. Windows 11 and BitLocker need it."),
        TpmMissing = "Not found. Windows 11 security features and BitLocker need it. Ask IT, or whoever looks after this PC.",
        CheckSecureBoot = "Secure Boot",
        SecureBootOn = "On: only signed start-up software can run.",
        SecureBootOff = "Off: the PC starts any start-up software. Usually turned on in the firmware settings. Ask IT, or whoever looks after this PC.",
        CheckBitLocker = drive => E($"Drive encryption (BitLocker) on {drive}"),
        BitLockerOn = drive => E($"On: if the PC is lost, the data on {drive} cannot be read."),
        BitLockerOff = drive => E($"Off: anyone holding the drive can read {drive}. Many companies require it on laptops."),
        CheckAntivirus = "Antivirus",
        AntivirusOn = names => E($"On: {names}."),
        AntivirusOff = "No antivirus is on. Windows Security can be turned back on in Settings.",
        AntivirusOutOfDate = name => E($"{name} is on but its definitions are out of date."),
        CheckFirewall = "Firewall",
        FirewallOn = "On for every network type.",
        FirewallOff = "Off for at least one network type.",
        CheckSupport = "Windows version support",
        SupportUntil = end => E($"Microsoft sends updates for this version until {end:d MMM yyyy}."),
        SupportEndsSoon = end => E($"Updates for this version end on {end:d MMM yyyy}. Plan the upgrade to a newer version."),
        SupportEnded = end => E($"Microsoft stopped updating this version on {end:d MMM yyyy}. It gets no more security fixes unless this PC has extended security updates. Plan the upgrade; on a company PC, IT decides."),
        SupportUnknown = v => E($"Cetox does not know the end date of version {v} yet."),
        CheckLastUpdate = "Last update installed",
        LastUpdate = (when, days) => days <= 1 ? E($"{when:d MMM yyyy}, today or yesterday.") : E($"{when:d MMM yyyy}, {days} days ago."),
        CheckRestart = "Restart waiting",
        RestartPending = "Windows waits for a restart to finish installing updates.",
        NoRestartPending = "No restart is waiting.",
        CheckUptime = "Time since the last restart",
        Uptime = (days, hours) => days == 0 ? E($"{Many(hours, "hour")}.") : E($"{Many(days, "day")}, {Many(hours, "hour")}."),
        UptimeAdvice = "A restart every few days lets updates finish and clears memory.",
        CheckDisks = "Disks",
        CheckDisk = name => E($"Disk: {name}"),
        DiskHealthy = "Healthy, as the disk itself reports.",
        DiskWarning = "The disk reports a warning. Back up your files and tell IT.",
        DiskUnhealthy = "The disk reports that it is failing. Back up your files now and tell IT.",
        CheckBattery = "Battery",
        BatteryHolds = share => E($"Holds {share:P0} of its original charge."),
        CheckDevices = "Devices",
        DevicesFine = "No device reports a problem.",
        DevicesWithProblems = n => n == 1 ? "1 device reports a problem." : E($"{n} devices report a problem."),
        AntivirusNoName = "Antivirus without a name",
        DiskNoName = "without a name",
        DeviceNoName = kind => string.IsNullOrWhiteSpace(kind) ? "A device without a name" : $"A device without a name, kind: {kind}",
        DeviceProblemLine = (name, code) => E($"{(string.IsNullOrWhiteSpace(name) ? "A device without a name" : name)} (Device Manager code {code})"),
        CheckJoin = "How this PC signs in",
        JoinedDomain = d => E($"Joined to the company network {d}."),
        JoinedEntra = d => E($"Joined to Microsoft Entra ID ({d})."),
        RegisteredEntra = d => E($"A work account is registered ({d})."),
        NotJoined = "Not joined to a company network (home or workgroup PC).",
        ProblemTitle = (kind, subject, count) => kind switch
        {
            Cetox.Core.Status.ProblemKind.BlueScreen => E($"Blue screen (stop error) {Times(count)}"),
            Cetox.Core.Status.ProblemKind.UnexpectedShutdown => E($"Turned off without shutting down {Times(count)}"),
            Cetox.Core.Status.ProblemKind.DiskError => E($"Disk errors {Times(count)}") + (subject is null ? "" : E($" on {subject}")),
            Cetox.Core.Status.ProblemKind.DiskWarning => E($"Disk read problems {Times(count)}") + (subject is null ? "" : E($" on {subject}")),
            Cetox.Core.Status.ProblemKind.AppUpdateFailed => E($"A Store app update failed {Times(count)}: {subject}"),
            Cetox.Core.Status.ProblemKind.UpdateFailed => E($"An update failed to install {Times(count)}") + (subject is null ? "" : E($": {subject}")),
            Cetox.Core.Status.ProblemKind.TpmError => E($"Security chip (TPM) errors {Times(count)}"),
            Cetox.Core.Status.ProblemKind.SignInError => E($"Work account sign-in errors {Times(count)}"),
            Cetox.Core.Status.ProblemKind.AppCrash => E($"{subject ?? "A program"} crashed {Times(count)}"),
            _ => E($"{subject ?? "A program"} stopped responding {Times(count)}"),
        },
        ProblemExplain = kind => kind switch
        {
            Cetox.Core.Status.ProblemKind.BlueScreen => "Windows stopped with an error and restarted.",
            Cetox.Core.Status.ProblemKind.UnexpectedShutdown => "The PC lost power, froze or was held off with the power button.",
            Cetox.Core.Status.ProblemKind.DiskError => "Windows had trouble reading or writing a disk.",
            Cetox.Core.Status.ProblemKind.DiskWarning => "Windows had trouble reading a disk. On a USB stick or SD card this often happens when it is pulled out.",
            Cetox.Core.Status.ProblemKind.AppUpdateFailed => "Usually the app was open while the Microsoft Store tried to update it; the Store tries again.",
            Cetox.Core.Status.ProblemKind.UpdateFailed => "Windows Update tried and failed.",
            Cetox.Core.Status.ProblemKind.TpmError => "The chip that protects sign-in keys reported errors. Sign-in to work apps can fail.",
            Cetox.Core.Status.ProblemKind.SignInError => "The work account's sign-in key could not be used (a key or security-chip error).",
            Cetox.Core.Status.ProblemKind.AppCrash => "The program closed with an error.",
            _ => "The program froze and was closed.",
        },
        ProblemAdvice = kind => kind switch
        {
            Cetox.Core.Status.ProblemKind.BlueScreen => "If it happens again, copy the report to IT.",
            Cetox.Core.Status.ProblemKind.UnexpectedShutdown => "If you did not turn it off yourself, tell IT.",
            Cetox.Core.Status.ProblemKind.DiskError => "Back up your files and tell IT.",
            Cetox.Core.Status.ProblemKind.DiskWarning => "If you did not pull out a USB drive or card, back up what is on it and keep an eye on it.",
            Cetox.Core.Status.ProblemKind.AppUpdateFailed => "Nothing to do unless it keeps failing for weeks.",
            Cetox.Core.Status.ProblemKind.UpdateFailed => "Restart and run Windows Update again; if it fails again, tell IT.",
            Cetox.Core.Status.ProblemKind.TpmError or Cetox.Core.Status.ProblemKind.SignInError => "Copy the report to IT; the error code helps them.",
            _ => "Update the program; if it keeps happening, tell IT.",
        },
        ProblemDetail = (last, code, advice) => E($"Last on {last:d MMM, HH:mm}.") + (code is null ? "" : E($" Error code {code}.")) + " " + advice,
        ShowDetails = "Details",
        FindingStatusTitle = (problems, attention) => problems switch
        {
            0 => attention == 1 ? "Windows status: 1 thing worth a look" : E($"Windows status: {attention} things worth a look"),
            1 => attention == 0 ? "Windows status: 1 problem" : E($"Windows status: 1 problem, {attention} worth a look"),
            _ => attention == 0 ? E($"Windows status: {problems} problems") : E($"Windows status: {problems} problems, {attention} worth a look"),
        },
        OpenAction = "Open",
        ReportSummaryHeading = "Summary (worth a look and problems first)",
        ProblemReportNote = (last, code) => E($"last {last:yyyy-MM-dd HH:mm}") + (code is null ? "" : E($", error code {code}")),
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
        NavCleanup = "Clean up",
        CleanupHeading = "Clean up",
        CategoriesName = "Categories of places",
        CategoryTicked = (ticked, canTick) => canTick ? E($"{ticked:N0} ticked") : "look only",
        CategoryName = (risk, size, ticked) => (risk switch
        {
            Cetox.Core.Cleanup.CleanupRisk.Safe => "Safe to clean",
            Cetox.Core.Cleanup.CleanupRisk.CheckFirst => "Check first",
            Cetox.Core.Cleanup.CleanupRisk.YourFiles => "Your files",
            _ => "Needs admin",
        }) + (size.Length == 0 ? "" : ", " + size) + ", " + ticked,
        CategoryNothing = "nothing found",
        CategoryNotLookedShort = "not looked yet",
        CategoryNotLooked = "Press Look to see what fills this PC. Looking changes nothing.",
        CategoryLooking = "Cetox is still looking.",
        CategoryLookingShort = "looking…",
        RestoreHint = choice => E($"If a file with the same name is there again: {choice}"),
        CategoryEmpty = "Nothing found in this category.",
        PlaceDetails = "Largest first",
        PlaceDetailsName = (name, open) => $"{(open ? "Hide" : "Show")} what {name} holds, largest first",
        TickedHeading = "Ticked",
        ReviewFirst = "Nothing is removed before you have seen the list.",
        PlacesBack = "Back to the places",
        LogHeading = "What Cetox did",
        HeldFilesButton = "Files",
        HeldMore = more => more == 1 ? "1 more batch" : E($"{more:N0} more batches"),
        DaysLeft = days => days <= 0 ? "Its days are over: Cetox asks before it goes for good." : E($"{Many(days, "day")} left"),
        KeepThisCopyHint = "Keep this one; the other copies can then be ticked",
        CleanupLook = "Look",
        CleanupLooking = name => E($"Looking at: {name}…"),
        CleanupStopped = "Stopped. The list shows the places looked at so far.",
        DuplicatesNotLookedAt = "Duplicate files are left out: their size was changed after the last look.",
        CleanupReportStopped = "  (The look was stopped early: places after the last one listed were not measured.)",
        CleanupDone = when => E($"Looked at {when:HH:mm}. Nothing was changed."),
        CleanupNothingFound = "Nothing found here.",
        RiskWord = r => r switch
        {
            Cetox.Core.Cleanup.CleanupRisk.Safe => "Safe",
            Cetox.Core.Cleanup.CleanupRisk.CheckFirst => "Check first",
            Cetox.Core.Cleanup.CleanupRisk.YourFiles => "Your files",
            _ => "Needs admin",
        },
        RiskTile = r => r switch
        {
            Cetox.Core.Cleanup.CleanupRisk.Safe => "Safe to clean",
            Cetox.Core.Cleanup.CleanupRisk.CheckFirst => "Check first",
            Cetox.Core.Cleanup.CleanupRisk.YourFiles => "Your files",
            _ => "Needs admin",
        },
        CleanupGroupName = g => g switch
        {
            Cetox.Core.Cleanup.CleanupGroup.Temporary => "Temporary files",
            Cetox.Core.Cleanup.CleanupGroup.Browsers => "Browsers",
            Cetox.Core.Cleanup.CleanupGroup.Apps => "Apps",
            Cetox.Core.Cleanup.CleanupGroup.Developer => "Developer tools",
            Cetox.Core.Cleanup.CleanupGroup.Cloud => "Cloud",
            Cetox.Core.Cleanup.CleanupGroup.Windows => "Windows (needs administrator rights)",
            _ => "Your files",
        },
        CleanupPlaces = new Dictionary<string, CleanupText>
        {
            ["user-temp"] = new("Temporary files", "Files programs left in your temp folder, older than one day.", "Nothing is lost; programs make new ones when needed."),
            ["error-reports"] = new("Error reports and crash dumps", "Reports Windows kept after programs crashed.", "Nothing you use; IT may want recent ones."),
            ["thumbnails"] = new("Picture previews", "Small previews Explorer keeps of your pictures and videos.", "Folders show previews a little slower once."),
            ["internet-cache"] = new("Windows internet cache", "Files kept by Windows' own web components.", "Nothing is lost; it is downloaded again when needed."),
            ["chrome-cache"] = new("Google Chrome cache", "Copies of web pages Chrome keeps to load sites faster. Passwords, sign-ins, history and bookmarks are not part of it.", "Sites load a little slower the first time."),
            ["edge-cache"] = new("Microsoft Edge cache", "Copies of web pages Edge keeps to load sites faster. Passwords, sign-ins, history and favourites are not part of it.", "Sites load a little slower the first time."),
            ["firefox-cache"] = new("Firefox cache", "Copies of web pages Firefox keeps to load sites faster. Passwords, sign-ins, history and bookmarks are not part of it.", "Sites load a little slower the first time."),
            ["teams-web-cache"] = new("Microsoft Teams web cache", "Pages and pictures the new Teams keeps, like a browser does.", "Teams loads pictures again once; files in use while Teams runs are left alone."),
            ["teams-cache"] = new("Microsoft Teams (classic) cache", "Files classic Teams keeps to start faster.", "Teams starts slower once; it must be closed first."),
            ["vscode-cache"] = new("Visual Studio Code cache", "Files VS Code rebuilds by itself.", "Nothing is lost; VS Code rebuilds them."),
            ["chat-media-cache"] = new("Discord and Slack caches", "Pictures and videos these apps keep.", "Nothing is lost; they are loaded again when needed."),
            ["spotify-cache"] = new("Spotify data", "Music Spotify keeps, including songs saved for offline listening.", "Songs must be downloaded again, also those saved for offline listening. Close Spotify first."),
            ["package-caches"] = new("Developer package caches", "Libraries downloaded by npm, pip, NuGet, Gradle, Maven or Cargo, kept so builds need not download them again.", "The next build downloads them again (slower once, needs internet). Libraries you built and installed yourself (mvn install) go too, and only a new build of them brings them back. Your own changes inside these folders go too. Close editors and builds first: a package removed in part can break a build."),
            ["embedded-tool-caches"] = new("Embedded tool caches", "Firmware packages and downloads kept by STM32Cube and Arduino. The packages hold example projects too, and some people open and change those on the spot.", "Example projects and your own changes inside the packages go too, and no download brings your changes back: copy them elsewhere first. The packages themselves are downloaded again; a project that points at a specific package needs it re-installed. Close these tools first."),
            ["onedrive-local"] = new("OneDrive files kept on this PC", "Files that are also in OneDrive and not set to \"Always keep on this device\". They can be made online-only.", "They need internet to open (they download again when opened)."),
            ["windows-temp"] = new("Windows temporary files", "Temporary files of Windows itself.", "Nothing; only an administrator can remove them."),
            ["update-downloads"] = new("Windows Update downloads", "Update files already installed or waiting to install.", "Nothing once installed; only an administrator can remove them."),
            ["windows-old"] = new("Previous Windows (Windows.old)", "A copy of the Windows you had before the last big upgrade. Windows removes it by itself after a while; Windows' own Temporary files page can remove it now (\"Previous Windows installation(s)\").", "Going back to the older Windows is no longer possible."),
            [Cetox.Core.Actions.OldDrivers.PlaceId] = new("Old drivers", "Driver versions that a newer version of the same driver has replaced and that no device uses. Windows keeps the newest.", "Nothing for your devices; going back to that old version is no longer possible. Only an administrator can remove them."),
            [Cetox.Core.Actions.AdminCatalog.ProgramLeftovers] = new("Leftovers of uninstalled programs (Program Files)", "Folders in Program Files that no installed program uses any more, unchanged for half a year. A guess: check each folder.", "The program itself and everything it saved there, perhaps also your own files. The folder goes to the Recycle Bin and can be put back from there. Only an administrator can move it."),
            ["delivery-optimization"] = new("Windows update sharing cache", "Update pieces Windows keeps to share with other PCs (Delivery Optimization).", "Nothing; Windows downloads again what it needs. Only an administrator can remove them."),
            ["memory-dumps"] = new("Memory dumps", "Snapshots Windows saved after blue screens.", "IT can no longer study past blue screens; only an administrator can remove them."),
            ["hibernation-file"] = new("Hibernation file (hiberfil.sys)", "Where Windows saves memory when the PC hibernates; Fast Startup uses it too.", "Turning hibernation off removes it: no hibernation and a slightly slower start. Needs an administrator."),
            ["recycle-bin"] = new("Recycle Bin", "Files you deleted; they take space until the bin is emptied.", "Emptying it is permanent: check nothing in it is needed."),
            ["old-downloads"] = new("Old downloads", "Files in Downloads that are older than 90 days and were not changed since.", "Your files: the list shows each one with its size and date, and you tick what may go."),
            ["big-old-files"] = new("Big files not changed for six months", "Files of 500 MB or more in Desktop, Documents, Downloads, Pictures, Videos and Music.", "Your files: decide one by one; perhaps move them to another drive."),
            ["duplicates"] = new("Duplicate files", "Files, and whole folders of 1 MB or more, that are exact copies of each other. To find them Cetox reads the files; it changes nothing.", "Keeping one copy frees the rest; check which copy you use."),
            ["leftovers"] = new("Possible leftovers of removed programs", "Folders in AppData of 100 MB or more that no installed program seems to own and that nobody changed for six months. This is a guess.", "The settings and everything the removed program saved there, perhaps also your own files. If a program still uses the folder, it starts as if it were new. Nothing is deleted for good at once: the folder goes to the holding area or the Recycle Bin and can be put back from there."),
        },
        SizeNotReadable = "Size not readable without administrator rights.",
        FileCountText = n => Files(n),
        CopiesLine = (copies, size) => E($"{copies} copies of {size} each"),
        ChangedOn = d => E($"changed {d:d MMM yyyy}"),
        FindingCleanupTitle = size => E($"About {size} could be cleaned safely"),
        FindingCleanupDetail = "Caches and temporary files that rebuild by themselves. Tick them on Clean up and review the list before anything goes.",
        CleanupReportHeading = "What could be cleaned when Cetox last looked (sizes only; what was cleaned is in the action log)",
        ShowFiles = "Show files",
        FilesOfBatch = line => E($"Files of {line}"),
        AdminLogNotClosed = "the closing line of the action log could not be written",
        WhyEncryptedSource = drive => E($"Some of your files are on an encrypted drive, and drive {drive} is not encrypted: held there, they would lie unencrypted. So the Recycle Bin, on their own drive, is chosen. You can still choose the holding area."),
        HoldingTempNotEncrypted = drive => E($"Drive {drive} is not encrypted: these temporary files come from an encrypted drive and would lie there unencrypted while held."),
        RecycleKeepsThem = "The Recycle Bin keeps them on their own drive.",
        LogStays = @"This log stays on this PC when you uninstall Cetox, in %LOCALAPPDATA%\Cetox history, so a new installation still shows it. Delete that folder to remove it.",
        WayHoldingEmpty = (drive, days) => E($"Holding area on drive {drive} — you can restore everything for {Many(days, "day")}."),
        HoldingNotEncrypted = drive => E($"Drive {drive} is not encrypted: your files from an encrypted drive would lie there unencrypted while held."),
        HideFiles = "Hide files",
        RestoreSelected = "Restore selected",
        ChooseHeldFile = path => E($"Choose {path}"),
        HoldingUnreachable = (batches, drives) => E($"{(batches == 1 ? "1 held batch" : E($"{batches} held batches"))} on {drives} cannot be reached now: the drive is locked, not connected or not working. Cetox keeps {(batches == 1 ? "it" : "them")} in its list; unlock or connect the drive and open Clean up again."),
        HoldingFolderGone = (batches, drives) => E($"{(batches == 1 ? "1 held batch" : E($"{batches} held batches"))} on {drives} {(batches == 1 ? "is" : "are")} no longer where Cetox put {(batches == 1 ? "it" : "them")}: the folder was removed, or its permissions were changed. Cetox cannot restore {(batches == 1 ? "it" : "them")}. Forget {(batches == 1 ? "it" : "them")} to stop this note; anything still in that folder stays there."),
        ForgetBatches = "Forget these batches",
        BatchesForgotten = (done, all) => done == all ? E($"Forgotten: {done:N0} {(done == 1 ? "batch" : "batches")} (written to the log; nothing on the drive was touched).") : E($"Forgotten: {done:N0} of {all:N0} batches; the others could not be (see Show log)."),
        HoldingFoundAgain = batches => E($"Cetox found {(batches == 1 ? "1 held batch" : E($"{batches} held batches"))} from an earlier installation. {(batches == 1 ? "It is" : "They are")} listed below: restore or remove as before."),
        RecoveryFailedNote = reason => E($"At start, Cetox could not finish checking an earlier cleaning ({EnglishReason(reason)}). Nothing was changed by that; it tries again at the next start, and Show log has the details."),
        ListNotSaved = " Cetox could not save the holding list, so a batch may still list files that are already done; each one is checked again before anything happens to it.",
        ExpiredListHeading = "These batches:",
        NoteLogLine = (time, type, details) => E($"{time.ToLocalTime():d MMM yyyy, HH:mm} · ") + type switch
        {
            "recovery-failed" => "Checking an earlier cleaning at start failed: " + string.Join("; ", details),
            "holding-leftovers" => E($"{details.Count:N0} {(details.Count == 1 ? "item" : "items")} left in a holding folder after its batch was gone (not deleted): ") + string.Join("; ", details.Take(3)),
            "found-again" => "Held files from an earlier installation found again: " + string.Join("; ", details),
            "forgotten" => E($"A held batch Cetox could no longer reach was forgotten ({details.Count:N0} {(details.Count == 1 ? "file" : "files")}); nothing on the drive was touched"),
            "recycle-check" => "The Recycle Bin took fewer items than Cetox handed over: " + string.Join("; ", details),
            "driver-remove" => E($"Old drivers: removal of {details.Count:N0} started; the outcome was not recorded (Cetox stopped or the helper did not answer)"),
            _ => type,
        },
        NoTickWhy = key => key switch
        {
            "recycle-bin" => "Cetox does not empty the Recycle Bin. Open it to check what is in it, then empty it there.",
            "onedrive" => "Cetox does not remove OneDrive files. In OneDrive, \"Free up space\" keeps a file online only; Storage settings can do it for files you have not opened for a while.",
            "windows-old" => "Windows removes this itself: Storage settings → Temporary files → Previous Windows installation.",
            "hibernation" => "Cetox does not turn hibernation off. Only an administrator can, in Windows' power settings; the file goes with it.",
            _ => "Cetox only lists this.",
        },
        WindowsWayButton = way => way switch
        {
            Cleanup.WindowsWay.RecycleBin => "Open the Recycle Bin",
            _ => "Open Storage settings",
        },
        WindowsWayName = (way, place) => way switch
        {
            Cleanup.WindowsWay.RecycleBin => "Open the Recycle Bin in Windows",
            _ => E($"Open Windows' Storage settings for {place}"),
        },
        TickPlace = name => E($"Clean {name}"),
        ReviewButton = "Review…",
        TickAllSafe = "Tick all Safe places",
        TickedSummary = (places, size) => E($"{places} selected · {size}"),
        NothingTicked = "Nothing selected yet: tick the places to clean.",
        ExamplePcLabel = "Example PC",
        LeftoversNeedAdminAccount = "Program leftovers go to the Recycle Bin of the account that moves them, so they can only be cleaned while an administrator is signed in. Nothing was changed.",
        ReportAreaName = area => area switch
        {
            "Security" => "Security",
            "Updates" => "Updates",
            "Hardware" => "Disks and hardware",
            "SignIn" => "Sign-in",
            "Problems" => "Recorded problems",
            "Network" => "Network",
            _ => area,
        },
        ReportStatusNotChecked = "Windows status could not be read just now.",
        ReportMemory = (used, total) => $"Memory: {used} in use of {total}",
        ReportMemoryUnknown = "Memory: could not be read",
        ReportCpu = "processor",
        IncludePcName = "Include the PC name (helps IT find this PC)",
        ReportPcName = "PC name",
        ReportCollecting = "Reading the startup list, the running apps and the Windows status…",
        ReportLogHeading = "Cetox's action log",
        ReportContents = "Contents",
        ReportPageWord = "Page",
        ReportOfWord = "of",
        PdfMissingSigns = "Some names in this report use a script or signs that this PDF cannot show correctly. \"Copy report\" in Cetox gives the same report as text, with every name complete.",
        SavePdf = "Save as PDF",
        PdfSaved = path => E($"Saved: {path}"),
        UntickName = name => E($"Untick {name}"),
        ReviewHeading = "Review before anything is removed",
        ReviewListing = "Listing the files…",
        ReviewSummary = (files, size, places) => E($"{Files(files)}, {size}, in {places} {(places == 1 ? "place" : "places")}. Only these files are touched; files that change before then are left alone."),
        ReviewNothing = "These places hold no files that can be removed now.",
        ReviewChoose = what => E($"Choose {what}"),
        KeepThisCopy = "Keep",
        KeepThisCopyName = path => E($"Keep this copy instead: {path}"),
        CopyStays = "stays",
        DuplicateLimit = "Cetox stopped comparing after reading 20 GB, so there may be more duplicates. Clean some of these, then look again.",
        LinkedPlace = n => n == 1
            ? "This folder is linked to another place or drive. Cetox leaves it alone and does not count it."
            : E($"{n:N0} folders of this place are linked to another place or drive. Cetox leaves them alone and does not count them."),
        FoldersNotRead = n => E($"{n:N0} {(n == 1 ? "folder" : "folders")} could not be read, left alone and not counted."),
        NamesLeftOut = n => E($"Not on the list and not touched: {n:N0} {(n == 1 ? "file or folder whose name ends" : "files or folders whose names end")} with a dot or a space. Windows itself cannot handle such names."),
        CleanupDoneAfter = when => E($"Looked at {when:HH:mm}, after the cleaning."),
        WayRecycleRule = "Recycle Bin: a rule of your organization switches it off on this PC, so Windows would delete the files for good.",
        WayRecycleOff = "Recycle Bin: it is switched off in its own settings, so Windows would delete the files for good.",
        AdminSelectWay = "Select \"Delete permanently\" below if you want that; until then nothing can be deleted.",
        ResultName = "Result",
        ProgressName = "Progress",
        FoldersInUse = n => E($"Left alone and not counted: {n:N0} {(n == 1 ? "folder" : "folders")}. A program may still use what is inside (changed in the last day, or named after a running program)."),
        Stopping = "Stopping…",
        StoppingNote = "Stopping: Cetox finishes the file it is working on.",
        ShowFilesOf = n => E($"Show {Files(n)}"),
        HideFilesOf = "Hide files",
        FoldName = (folder, open) => $"{(open ? "Hide" : "Show")} the files of {folder}, now {(open ? "open" : "closed")}",
        TickedInside = (n, all) => E($" · {n:N0} of {all:N0} ticked"),
        DuplicateLimitShort = "not everything was compared (20 GB read)",
        PlaceNotReadable = "Cetox could not look inside this place (Windows did not allow it). Nothing was changed.",
        NothingFoundIn = id => id switch
        {
            "leftovers" => "No leftovers found. Cetox looks for folders of at least 100 MB, unchanged for half a year, whose name no installed program or publisher uses.",
            "program-leftovers" => "No leftovers found. Cetox looks for Program Files folders of at least 100 MB, unchanged for half a year, that nothing installed uses and only administrators can change.",
            "big-old-files" => "No big old files found.",
            "old-drivers" => "No old drivers found.",
            _ => "Nothing found here.",
        },
        CopyProtected = "never removed: in OneDrive or another cloud folder, or in a Windows or program folder",
        CopyNotRemovable = why => E($"never removed: {EnglishReason(why)}"),
        DuplicateSizeLabel = "Duplicate files: list from",
        DuplicateSizeChoice = mb => E($"{mb} MB"),
        DuplicatesAbout = mb => E($"Files of {mb} MB or more that are exact copies of each other, and copied folders of 1 MB or more. To find them Cetox reads the files; it changes nothing."),
        DuplicatesOtherSize = mb => E($"The last look used another size. Press \"Look\" again to list files from {mb} MB."),
        NoDuplicatesFrom = mb => E($"No duplicates found: no copied folders, and no files of {mb} MB or more, in your folders."),
        DuplicateGroupLine = (copies, size) => E($"{copies} identical copies, {size} each:"),
        CopiedFolderLine = (copies, files, size) => E($"Copied folder: {copies} identical copies, {Files(files)} and {size} each. One tick takes the whole copy; its folders go too once they are empty:"),
        DiagnosticsHeading = "When something goes wrong",
        DiagnosticsNote = "Cetox keeps a diagnostic log on this PC: what it looked at, what it decided and why, and any error, for the last 7 days. It never leaves this PC by itself. Copy it to send it to whoever helps you: paths are shortened, and file names, your user name and the PC name are hidden in the copy.",
        CopyDiagnostics = "Copy diagnostic log",
        DiagnosticsEmpty = "The diagnostic log is empty.",
        DiagnosticsCopyTitle = v => E($"Cetox {v} diagnostic log (paths shortened, names hidden)"),
        DiagnosticsCopied = lines => E($"Copied {lines:N0} {(lines == 1 ? "line" : "lines")}: paths shortened, file names and your names hidden. Check it before you send it."),
        FolderFiles = n => E($"{n:N0} {(n == 1 ? "file" : "files")}"),
        CopyIsMainFolder = "never removed: it is or holds one of your main folders",
        EmptyFolder = "empty folder",
        CopiedFolderResult = (folder, done, total, emptied, notEmptied, why) =>
            E($"Copied folder {folder}: {done:N0} of {Files(total)} removed")
            + (emptied > 0 ? E($", and {emptied:N0} empty {(emptied == 1 ? "folder" : "folders")}") : "") + "."
            + (why.Length > 0 ? E($" Not removed: {why}. Those files and their folders stay.") : "")
            + (notEmptied > 0 ? E($" {notEmptied:N0} empty {(notEmptied == 1 ? "folder" : "folders")} could not be removed (see Show which).") : ""),
        YourFilesNote = "Your own files are not ticked: tick each one you want to remove.",
        DuplicatesNote = "In \"Duplicate files\" one copy always stays.",
        NoCopyStays = files => $"No copy stays: these files have the same content, and all of them are ticked: {files}. Cetox knows of no other copy. To keep one, untick it.",
        NoCopyNotCompared = files => $"Cetox could not compare all of these files, for example because a program uses one: {files}. They have the same size, so they may be the same. If they are, none would be left.",
        AndMoreFiles = n => E($"and {n:N0} more"),
        NoCopyMayStay = files => $"These files have the same size, and all of them are ticked: {files}. Cetox is comparing them now: if they are the same, none would be left.",
        LeftoversNoPermanent = "Folders left by uninstalled apps go to the holding area (kept at least 30 days) or the Recycle Bin, never straight to permanent deletion.",
        ReviewTickSome = "Tick the files you want to remove.",
        AdminSeparate = "Places that need administrator rights are cleaned on their own: Windows' own files in one step, program leftovers in another. Untick the others, then review again.",
        DriversWhy = "Old drivers are removed with Windows' own call, one package at a time; Windows keeps the newer version.",
        ActDrivers = n => E($"Remove {n} old driver{(n == 1 ? "" : "s")} (Windows will ask)"),
        DriversRestart = "Windows asks for a restart to finish removing some drivers.",
        DriverLine = (size, name, provider, date, inf) => E($"{size,10}   {name} · {provider} · {date} ({inf})"),
        AdminLeftoversNoRoom = "The Recycle Bin is too small for all of these. Tick fewer folders after emptying the Recycle Bin, or make it bigger; leftovers are never deleted for good.",
        AdminLeftoversWhy = "Program leftovers only go to the Recycle Bin, so you can put a folder back if it still belonged to something.",
        ActAdminRecycle = size => E($"Move {size} to the Recycle Bin"),
        AdminListing = "Windows asks for administrator rights to list these files (on a standard account: an administrator's name and password). Cetox never sees a password. Nothing is removed yet: you see the list first, and nothing goes until you press the button below it. Windows asks only this once.",
        AdminBlocked = why => $"Windows did not let Cetox ask for administrator rights ({why.TrimEnd('.')}). On a company PC this is usually a rule set by IT. Nothing was changed.",
        AdminDeclined = "You said no at Windows' prompt. Nothing was changed.",
        AdminFailed = why => E($"The administrator step did not finish: {EnglishReason(why)}. Nothing else was changed."),
        AdminWayWhy = "Windows' own files are only deleted permanently, as Windows' own Disk Cleanup does. Moving them elsewhere first could be misused to reach other files.",
        ActAdmin = size => E($"Delete {size} permanently"),
        AdminWaiting = "Waiting for Windows' prompt, then deleting. Cetox never sees a password.",
        AdminWorking = "Removing the files on the list.",
        AdminNamesLeftOut = n => E($"Not on the list and not touched: {Files(n)} whose name holds characters that cannot be passed on."),
        AdminListExpired = "the list is older than half an hour, so the administrator rights were given back; press Back, then Review again",
        AdminWaitingSwitch = "Waiting for Windows' prompt, then switching. Nothing is deleted, and Cetox never sees a password.",
        AdminReportIntro = "If nobody can give an administrator's name and password, copy this report and send it to your IT department.",
        AdminReportTitle = "Cleaning that needs an administrator (from Cetox):",
        AdminReportHow = "An administrator can remove these with Windows' own Disk Cleanup (\"Clean up system files\") or with Cetox on an administrator account.",
        AdminReportOlder = "files not changed for at least a day",
        ReportCopied = "The report is copied. Paste it into a message to IT.",
        OpenStorageSettings = "Open Windows' storage settings",
        OpenStorageName = "Open Windows' storage settings: choose Temporary files, then Previous Windows installation(s)",
        KeptCopyTicked = "You ticked the copy of a duplicate that stays. Untick it, or press \"Keep\" on another copy.",
        KeptCopyTickedShort = "One copy of each duplicate must stay",
        SaveList = "Save list as text…",
        ListSaved = file => E($"List saved: {file}"),
        WayHeading = "How to remove them",
        WayHolding = (drive, freed, days) => freed.Length == 0
            ? E($"Holding area on drive {drive} — the files are on {drive} already, so this frees no space until they are removed for good; you can restore everything for {Many(days, "day")}.")
            : E($"Holding area on drive {drive} — the space on {freed} comes free now, and you can restore everything for {Many(days, "day")}."),
        WayHoldingNone = "Holding area: no other fixed drive has room for this batch.",
        WayRecycle = "Recycle Bin: you can restore from Windows' Recycle Bin; the space comes free when the bin is emptied.",
        WayRecycleNone = "Recycle Bin: it has no room for this batch, so Windows would delete part of it for good.",
        WayPermanent = "Delete permanently: the space comes free now; there is no way back.",
        WhyNoOtherDrive = "This PC has no other fixed drive for a holding area, so the Recycle Bin is pre-selected.",
        WhyOtherDrivesFull = size => E($"No other fixed drive has {size} free and a reserve left, so the Recycle Bin is pre-selected."),
        WhyNothingFits = "Neither a holding area nor the Recycle Bin can take this batch. Choose a way yourself, or tick fewer places.",
        RememberWay = "Remember my choice (holding area or Recycle Bin)",
        HoldingDriveLabel = "Drive for the holding area",
        AppOpenNote = app => E($"{app} is open: files it is using will be left alone. Close it first to clean more."),
        ActHolding = (size, drive) => E($"Move {size} to the holding area on {drive}"),
        ActRecycle = size => E($"Move {size} to the Recycle Bin"),
        ActPermanent = size => E($"Delete {size} permanently"),
        ActChoose = "Choose a way first",
        Back = "Back",
        Working = (done, total) => E($"Working: {done:N0} of {Files(total)}…"),
        ResultHeading = "Done",
        ResultHeld = (n, size, drive) => E($"Moved {Files(n)} ({size}) to the holding area on drive {drive.TrimEnd(':')}."),
        ResultRecycled = (n, size) => E($"In the Recycle Bin: {Files(n)}, {size}. To undo, open the Recycle Bin and choose Restore. The space comes free when the Recycle Bin is emptied."),
        ResultDeleted = (n, size) => E($"Deleted: {Files(n)}, {size}."),
        ResultLeft = (o, n) => o switch
        {
            Cetox.Core.Actions.Outcome.SkippedChanged => E($"Changed since the review, left alone: {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedInUse => E($"In use by another program, left alone: {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedGuard => E($"Refused by Cetox's own safety check, left alone: {n:N0}. This should not happen: please send the report."),
            Cetox.Core.Actions.Outcome.SkippedNoRoom => E($"The holding drive became full, left alone: {n:N0}"),
            Cetox.Core.Actions.Outcome.Stopped => E($"Not reached before Stop, left alone: {n:N0}"),
            Cetox.Core.Actions.Outcome.SkippedGone => E($"Already gone (removed by their own program meanwhile): {n:N0}"),
            _ => E($"Windows refused, left alone: {n:N0}"),
        },
        ResultHeadingStopped = "Stopped",
        ResultHeadingNothing = "Nothing was removed",
        ResultLeftKept = n => E($"Not removed, because the copy that stays is gone, has changed or could not be read: {n:N0}"),
        ResultNotKnown = (n, why) => E($"Gone or not known: {n:N0} ({why})"),
        LogNotKnown = n => E($"gone or not known {n:N0}"),
        ResultHeadingNotKnown = "Please check the result",
        FoldersNotReadAdmin = n => E($"{n:N0} {(n == 1 ? "folder" : "folders")} could not be read from this account and not counted. The review with administrator rights can show more."),
        DownloadsLeftAlone = n => E($"Not offered: {n:N0} old {(n == 1 ? "file" : "files")} because OneDrive or another folder Cetox never touches is in the same place."),
        ResultLeftByCetox = (n, why) => E($"Left alone by Cetox: {n:N0} ({why})"),
        ResultLeftElsewhere = n => E($"Not where the list says (a link, a network folder or a substituted drive), left alone: {n:N0}"),
        NotLookedAtAway = folders => $"Not looked at, because they are on a network or substituted drive or linked to another place (Cetox removes no files there): {folders}",
        FreedMeasured = (drive, delta) => delta >= 0
            ? E($"{drive} has {SizeFormat.Bytes(delta)} more free space now (measured).")
            : E($"Free space on {drive} went down by {SizeFormat.Bytes(-delta)} while Cetox worked (other programs write to the disk too)."),
        ShowWhich = "Show which",
        HideWhich = "Hide the list",
        RestoreBatch = "Restore this batch",
        LogIncomplete = "The closing line of the action log could not be written; the full list was written before the first file.",
        NotStartedLog = "Nothing was removed: Cetox could not write its action log first. Is the disk full?",
        HoldingListNotSaved = drive => E($"Cetox could not save its list of this batch. The files are safe in the holding area on drive {drive}; Cetox sets the list right the next time it starts."),
        UndoNotFound = "Cetox could not find this batch in the holding area any more. See Holding area below.",
        UpdateInProgress = "Cetox is downloading an update and restarts when it is done. Clean up after that.",
        OtherWindowWorking = "Cetox is already working on files (in this window or another one). Try again in a moment.",
        CloseWhileWorking = "Cetox is working on files. Press Stop, wait for the result, then close Cetox.",
        RecycleMaybePermanent = n => E($"Windows may have deleted up to {n:N0} of these files permanently instead of putting them in the Recycle Bin: the bin gained fewer files than Cetox handed it."),
        NotStartedHolding = drive => E($"Nothing was removed: Cetox could not prepare the holding area on drive {drive.TrimEnd(':')}."),
        HoldingHeading = "Holding area",
        HoldingEmpty = "Nothing is in the holding area.",
        HoldingBatchLine = (made, drive, files, size) => E($"{made.ToLocalTime():d MMM, HH:mm} · {drive} · {Files(files)} · {size}"),
        Restore = "Restore",
        RemoveNow = "Remove now",
        RemoveConfirm = (files, size) => E($"Remove {Files(files)} ({size}) for good?"),
        RemoveYes = "Remove for good",
        Keep = "Keep",
        RestoreConflictLabel = "When a new file has the same name",
        RestoreKeepBoth = "Keep both (restored copy renamed)",
        RestoreSkip = "Leave that file held",
        RestoredResult = (done, left) => left == 0 ? E($"Restored: {Files(done)}.") : E($"Restored: {Files(done)}. Still held: {left:N0} (see the reasons in the log)."),
        RemovedResult = (done, left) => left == 0 ? E($"Removed for good: {Files(done)}.") : E($"Removed for good: {Files(done)}. Still held: {left:N0}."),
        ExpiredCard = (batches, size, days) => E($"{(batches == 1 ? "1 batch" : E($"{batches} batches"))} in the holding area {(batches == 1 ? "is" : "are")} older than {Many(days, "day")} ({size})."),
        RemoveExpired = "Remove them",
        ShowLog = "Show log",
        HideLog = "Hide log",
        LogEmpty = "Nothing has been removed yet.",
        WayName = w => w switch
        {
            Cetox.Core.Actions.RemoveWay.HoldingArea => "Holding area",
            Cetox.Core.Actions.RemoveWay.RecycleBin => "Recycle Bin",
            _ => "Deleted permanently",
        },
        LogLine = (time, what, files, outcome) => E($"{time.ToLocalTime():d MMM yyyy, HH:mm} · {what} · {Files(files)} · {outcome}"),
        BrokenOffLine = (kind, time, done, left, unknown, held) =>
        {
            var still = held == 0 ? "nothing is held any more" : held == 1 ? "still held in the holding area: 1 file" : E($"{Files(held)} are still held in the holding area");
            var open = unknown == 0 ? "" : E($", {unknown:N0} not clear");
            return kind switch
            {
                Cetox.Core.Actions.BrokenOffKind.Restore => E($"Cetox stopped during a restore (begun {time.ToLocalTime():d MMM, HH:mm}): {Files(done)} back in place{open}, {still}. To go on, press Restore on Clean up."),
                Cetox.Core.Actions.BrokenOffKind.Removal => E($"Cetox stopped while it removed held files for good (begun {time.ToLocalTime():d MMM, HH:mm}): {Files(done)} gone{open}, {still}."),
                Cetox.Core.Actions.BrokenOffKind.ListSetRight => E($"The list of the cleaning of {time.ToLocalTime():d MMM, HH:mm} was not finished, for example because the PC stopped. Cetox has now checked every file of it and finished the list: {still}{open}. There is nothing for you to do."),
                Cetox.Core.Actions.BrokenOffKind.Holding => E($"Cetox stopped during a cleaning (begun {time.ToLocalTime():d MMM, HH:mm}): {still}{(done > held ? E($", {done - held:N0} no longer there") : "")}, {left:N0} left alone{open}. The log has the details."),
                _ => E($"Cetox stopped during a cleaning (begun {time.ToLocalTime():d MMM, HH:mm}): {Files(done)} removed, {left:N0} left alone{open}. The log has the details."),
            };
        },
        StartNoticeClean = "Open Clean up",
        StartNoticeClose = "OK",
        SettingsPutAside = "Your settings file was damaged, so Cetox uses its standard settings now. The damaged file is kept beside the new one.",
        HoldingDaysLabel = "Keep files in the holding area for",
        HoldingDaysChoice = d => d == 1 ? "1 day" : E($"{d} days"),
        FindingHeldTitle = batches => batches == 1 ? "1 batch in the holding area is due" : E($"{batches} batches in the holding area are due"),
        FindingHeldDetail = (size, days) => E($"Kept for {Many(days, "day")}: {size}. Review them on Clean up and remove them with one click."),
        FindingDropTitle = (drive, lost) => E($"{drive} lost {lost} of free space in a week"),
        FindingDropDetail = "At this pace the drive fills up soon. A scan shows what grew.",
        HistoryHeading = drive => E($"Free space on {drive}, last 30 days"),
        HistoryEmpty = "Cetox notes free space each day it runs; the chart fills from the second day.",
        HistoryToday = free => E($"Today: {free} free (updated after every scan)."),
        CleanupReportNotLooked = "What could be cleaned: not looked at since Cetox was opened (Clean up, then Look).",
        HistoryBar = (day, free) => E($"{day:d MMM}: {free} free"),
        GrewHeading = since => E($"What grew since the scan of {since:d MMM, HH:mm}"),
        GrewNothing = "No folder grew by 100 MB or more since the last scan.",
        GrewFirstHeading = "What grew",
        GrewFirstScan = "First scan of this folder. Scan it again another day to see which folders grew.",
        GrewLine = (path, delta) => E($"+{delta}   {path}"),
        GrewAtLeast = (path, delta) => E($"at least +{delta}   {path}"),
        WarningsHeading = "Space warnings",
        WarnLevelLabel = "Warn me when a drive has less free space than",
        WarnLevelChoice = p => E($"{p}%"),
        CheckAtSignIn = "Check free space when I sign in",
        SignInOpened = (drive, free, total) => E($"Cetox opened because {drive} has only {free} free of {total}."),
        RemindLater = "Remind me in 7 days",
        RemindLaterDone = until => E($"Cetox will not open at sign-in before {until:d MMMM yyyy}. The check itself stays on; you can turn it off on About."),
        CheckAtSignInNote = "Cetox then starts briefly at sign-in, notes the free space and opens only when the Windows drive is below your level and has less than 30 GB free, or less than 5 GB at any size. It appears in your startup apps, and unticking removes it.",
        WatchStartupName = "Cetox PC",
        IfRemoved = "If removed: ",
        NetworkIntro = "Only when you press the button: Cetox then asks Microsoft's test page (the one Windows itself uses) whether the internet can be reached.",
        CheckNetworkButton = "Check network",
        NetworkChecking = "Checking the network…",
        CheckAdapter = "Connection",
        AdapterUp = name => E($"Connected through {name}."),
        NoAdapter = "No network connection is up.",
        CheckVpn = "VPN",
        VpnOn = name => E($"Connected: {name}."),
        VpnOff = "No VPN is connected.",
        CheckProxy = "Proxy",
        ProxyOn = "Web traffic goes through a proxy (usual on company networks).",
        ProxyOff = "No proxy is set.",
        CheckDns = "Name lookup (DNS)",
        DnsFine = ms => E($"Works ({ms} ms)."),
        DnsSlow = ms => E($"Works but slowly ({ms} ms); web pages start slowly."),
        DnsFailed = "Names cannot be looked up, so web addresses do not open.",
        CheckInternet = "Internet",
        InternetFine = "Reachable.",
        InternetFailed = reason => E($"Not reachable: {reason}"),
    };

    /// <summary>"1 file", "18,600 files" (inbox 83).</summary>
    private static string Many(long count, string one) => E($"{count:N0} {one}{(count == 1 ? "" : "s")}");

    private static string Files(long count) => Many(count, "file");

    private static string Times(int count) => count == 1 ? "once" : E($"{count} times");

    public static TextSet Current { get; set; } = English;
}

/// <summary>What an error code means and what to do next.</summary>
public sealed record ErrorCodeText(string Meaning, string NextStep);

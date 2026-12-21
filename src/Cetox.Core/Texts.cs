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
    public required Func<int, string> StartupTurnOff { get; init; }
    public required Func<int, string> StartupTurnOn { get; init; }
    public required Func<bool, int, string> StartupChanged { get; init; }
    public required Func<string, string, string> StartupNotChanged { get; init; }
    public required string StartupUndo { get; init; }
    public required string AppClose { get; init; }
    public required Func<string, string> AppCloseName { get; init; }
    public required string AppNoWindow { get; init; }
    public required Func<string, int, int, string> AppClosed { get; init; }
    public required string AppStartAgain { get; init; }
    public required Func<string, string> AppCloseNotLogged { get; init; }
    public required Func<string, string?, string> AppStarted { get; init; }
    public required string ColumnAction { get; init; }
    public required string StartupNeedsAdmin { get; init; }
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
    public required Func<DateTimeOffset, string> CrashNotice { get; init; }
    public required string CrashCopy { get; init; }
    public required string CrashCopied { get; init; }
    public required string CrashDismiss { get; init; }
    public required Func<Cetox.Core.Actions.Outcome, int, string> LogLeft { get; init; }
    public required string LogNoReason { get; init; }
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
    public required string UpdateInProgress { get; init; }
    public required string NotStartedHoldingList { get; init; }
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
    public required string CleanupIntro { get; init; }
    public required string CleanupLook { get; init; }
    public required Func<string, string> CleanupLooking { get; init; }
    public required string CleanupStopped { get; init; }
    public required string CleanupReportStopped { get; init; }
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
    public required string CleanupActNote { get; init; }
    /// <summary>Why a place has no tick box (review F-01), by <see cref="Cleanup.CleanupWays.WhyNot"/>.</summary>
    public required Func<string, string> NoTickWhy { get; init; }
    public required string ShowFiles { get; init; }
    public required Func<string, string> FilesOfBatch { get; init; }
    public required string AdminLogNotClosed { get; init; }
    public required Func<string, string> WhyEncryptedSource { get; init; }
    public required Func<string, string> HoldingNotEncrypted { get; init; }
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
    public required string ReviewButton { get; init; }
    public required Func<int, string, string> TickedSummary { get; init; }
    public required string NothingTicked { get; init; }
    public required string ExamplePcLabel { get; init; }
    public required string LeftoversNeedAdminAccount { get; init; }
    public required Func<string, string> ReportAreaName { get; init; }
    public required string ReportStatusNotChecked { get; init; }
    public required string ReportLogHeading { get; init; }
    public required string ReportContents { get; init; }
    public required string ReportPageWord { get; init; }
    public required string ReportOfWord { get; init; }
    public required string SavePdf { get; init; }
    public required Func<string, string> PdfSaved { get; init; }
    public required string ShowSelected { get; init; }
    public required string HideSelected { get; init; }
    public required string Untick { get; init; }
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
    public required string CopyProtected { get; init; }
    public required Func<string, string> CopyNotRemovable { get; init; }
    public required Func<int, string, string> DuplicateGroupLine { get; init; }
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
    public required string LeftoversNoPermanent { get; init; }
    public required string ReviewTickSome { get; init; }
    public required string AdminSeparate { get; init; }
    public required string AdminListing { get; init; }
    public required string AdminDeclined { get; init; }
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
    public required Func<DateTimeOffset, int, int, string> Reconciled { get; init; }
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
    public required string WarningsHeading { get; init; }
    public required string WarnLevelLabel { get; init; }
    public required Func<int, string> WarnLevelChoice { get; init; }
    public required string CheckAtSignIn { get; init; }
    public required string CheckAtSignInNote { get; init; }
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
            _ => $"Not changed ({why}).",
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
        FreeOfTotal = (free, total, percent) => $"{free} free of {total} ({percent:0.0}%)",
        LowSpaceWarning = "Less than 10% free. Windows can slow down or misbehave when its drive is this full.",
        ScanDrive = drive => $"See what fills {drive}",
        FindingLowSpaceTitle = (drive, free, total, pct) => $"{drive} has {free} free of {total} ({pct:0.0}%)",
        FindingLowSpaceDetail = level => level <= 10 ? $"Below {level}% free, Windows updates can fail and the PC can slow down." : $"Below your warning level of {level}% free.",
        FindingStartupTitle = n => $"{n} programs start when you sign in",
        FindingStartupDetail = "Each one adds a little to the sign-in time. Turn off the ones you don't need on Startup apps; you can turn them on again there.",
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
        UnexpectedError = reason => $"Something went wrong: {reason}\n\nIf Cetox was cleaning, Clean up → Show log says what was done. About → Copy diagnostic log copies the details to send to whoever helps you.",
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
        StartupIntro = "Tick programs and turn them off or on at startup. This uses Windows' own switch (the same as Settings → Apps → Startup), so you can also undo it there. It takes effect the next time you sign in; nothing is deleted.",
        ColumnName = "Name",
        ColumnPublisher = "Publisher",
        ColumnStartsFor = "Starts for",
        ColumnState = "State",
        ColumnProgram = "Program",
        ScopeThisUser = "You",
        ScopeAllUsers = "Everyone",
        StartupTurnOff = n => n == 0 ? "Turn off at startup" : $"Turn off at startup ({n:N0})",
        StartupTurnOn = n => n == 0 ? "Turn on at startup" : $"Turn on at startup ({n:N0})",
        StartupChanged = (on, n) => on ? $"Turned on at startup: {n:N0}. They start again the next time you sign in." : $"Turned off at startup: {n:N0}. They no longer start the next time you sign in; programs open now stay open.",
        StartupNotChanged = (name, why) => why switch
        {
            "admin" => $"{name}: starts for everyone, so changing it needs administrator rights, which this account does not have. Ask your IT department.",
            "declined" => $"{name}: not changed, because you said no at Windows' prompt.",
            "unusual" => $"{name}: Windows keeps an unusual value for it, so Cetox leaves it alone. Change it in Settings → Apps → Startup.",
            "log" => $"{name}: not changed, because Cetox could not write its action log first. Is the disk full?",
            _ => $"{name}: not changed ({why}).",
        },
        StartupUndo = "Undo",
        AppClose = "Close",
        AppCloseName = app => $"Close {app}",
        AppNoWindow = "No window",
        AppClosed = (app, asked, open) => asked == 0
            ? $"{app} has no window Cetox can ask to close. Quit it from its icon near the clock, or turn it off on Startup apps. Cetox never ends a program by force."
            : open == 0 ? $"{app} closed."
            : $"{app} was asked to close and is still open: it may be asking you to save, or have more windows. Cetox never ends a program by force.",
        AppStartAgain = "Start again",
        AppCloseNotLogged = app => $"{app} was not asked to close: Cetox could not write its action log first. Is the disk full?",
        AppStarted = (app, error) => error switch
        {
            null => $"{app} started again.",
            "log" => $"{app} was not started: Cetox could not write its action log first.",
            "not-allowed" => $"{app} was not started: Cetox only starts the app's own program file.",
            _ => $"{app} was not started: {error}",
        },
        ColumnAction = "Action",
        StartupNeedsAdmin = "Needs administrator rights",
        StartupAllUsersAsk = "For everyone on this PC: Windows asks for administrator rights",
        StartupTickName = name => $"Choose {name}",
        ColumnChoose = "Choose",
        StartupLogLine = (time, on, names) => $"{time.ToLocalTime():d MMM yyyy, HH:mm} · Startup: turned {(on ? "on" : "off")} · {names.Count:N0} {(names.Count == 1 ? "app" : "apps")} · {string.Join(", ", names.Take(5))}{(names.Count > 5 ? ", …" : "")}",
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
        CrashNotice = when => $"Cetox closed unexpectedly on {when.ToLocalTime():d MMM, HH:mm}. What happened is saved in crash.log in Cetox's app folder on this PC; nothing was sent anywhere. If it was cleaning, see Clean up for what was done.",
        LogNoReason = "no reason given",
        CopyLog = "Copy log",
        LogCopied = "Copied: the log as shown, newest first. Your user folder, user name and PC name are replaced by placeholders.",
        CrashCopy = "Copy details",
        CrashCopied = "Copied. Your user name, PC name and user folder are replaced by placeholders; check the text before you send it to anyone.",
        CrashDismiss = "OK",
        LogLeft = (o, n) => o switch
        {
            Cetox.Core.Actions.Outcome.SkippedChanged => $"changed since the review {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedInUse => $"in use by another program {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedGuard => $"refused by the safety check {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedNoRoom => $"holding drive full {n:N0}",
            Cetox.Core.Actions.Outcome.Stopped => $"not reached (stopped) {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedGone => $"already gone {n:N0}",
            _ => $"Windows refused {n:N0}",
        },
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
        AboutTagline = "Feeling C sick? Cetox.",
        LookGroup = "Colour mode",
        LookSystem = "System",
        LookLight = "Light",
        LookDark = "Dark",
        VersionLine = v => $"Version {v}",
        UpdatesHeading = "Updates",
        CheckForUpdates = "Check for updates",
        AutoCheck = "Check for updates when Cetox starts",
        Checking = "Checking…",
        UpToDate = "Cetox is up to date.",
        UpdateAvailable = v => $"Cetox {v} is available",
        WhatsNew = "What's new",
        NotStartedHoldingList = "Nothing was removed: Cetox could not write its list of the files to hold on this PC's own drive. Is that drive full? Try the Recycle Bin or free a little space first.",
        ReserveUsed = "The Windows drive was full, so Cetox used the small room it keeps for its own log to write this batch down. It makes that room again when the drive has space.",
        UpdateBusy = "Cetox is removing, holding or restoring files right now. Update when that has finished; nothing is downloaded before.",
        UpdateDownloading = (version, percent) => $"Downloading Cetox {version}: {percent} % (Cetox restarts when it is done)",
        HideWhatsNew = "Hide what's new",
        UpdateNow = "Update and restart",
        UpdateNotesHeading = v => $"What is new in {v}:",
        UpdateNoNotes = "This release has no notes. Read about it on Cetox's GitHub page before you update.",
        UpdateOlder = (offered, running) => $"Version {offered} is offered, which is not newer than this one ({running}). Install it anyway? Only do this if you were told to.",
        UpdateInstallOlder = "Install the older version",
        UpdateOlderNotConfirmed = "Nothing was installed: the offered version is not newer than this one.",
        UpdateNothingOffered = "Nothing was installed: no new version is offered. Check again.",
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
        Uptime = (days, hours) => days == 0 ? $"{hours} hours." : $"{days} days, {hours} hours.",
        UptimeAdvice = "A restart every few days lets updates finish and clears memory.",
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
            Cetox.Core.Status.ProblemKind.DiskError => $"Disk errors {Times(count)}" + (subject is null ? "" : $" on {subject}"),
            Cetox.Core.Status.ProblemKind.DiskWarning => $"Disk read problems {Times(count)}" + (subject is null ? "" : $" on {subject}"),
            Cetox.Core.Status.ProblemKind.AppUpdateFailed => $"A Store app update failed {Times(count)}: {subject}",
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
        NavCleanup = "Clean up",
        CleanupHeading = "What could be cleaned",
        CleanupIntro = "Cetox looks at the places that usually fill a PC and says how much each holds and what removing it would cost.",
        CleanupLook = "Look",
        CleanupLooking = name => $"Looking at: {name}…",
        CleanupStopped = "Stopped. The list shows the places looked at so far.",
        CleanupReportStopped = "  (The look was stopped early: places after the last one listed were not measured.)",
        CleanupDone = when => $"Looked at {when:HH:mm}. Nothing was changed.",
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
            Cetox.Core.Cleanup.CleanupRisk.YourFiles => "Your files (lists may overlap)",
            _ => "Needs IT (admin rights)",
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
            ["user-temp"] = new("Temporary files", "Files programs left in your temp folder, older than one day.", "Nothing: programs make new ones when needed."),
            ["error-reports"] = new("Error reports and crash dumps", "Reports Windows kept after programs crashed.", "Nothing you use; IT may want recent ones."),
            ["thumbnails"] = new("Picture previews", "Small previews Explorer keeps of your pictures and videos.", "Folders show previews a little slower once."),
            ["internet-cache"] = new("Windows internet cache", "Files kept by Windows' own web components.", "Nothing: downloaded again when needed."),
            ["chrome-cache"] = new("Google Chrome cache", "Copies of web pages Chrome keeps to load sites faster. Passwords, sign-ins, history and bookmarks are not part of it.", "Sites load a little slower the first time."),
            ["edge-cache"] = new("Microsoft Edge cache", "Copies of web pages Edge keeps to load sites faster. Passwords, sign-ins, history and favourites are not part of it.", "Sites load a little slower the first time."),
            ["firefox-cache"] = new("Firefox cache", "Copies of web pages Firefox keeps to load sites faster. Passwords, sign-ins, history and bookmarks are not part of it.", "Sites load a little slower the first time."),
            ["teams-web-cache"] = new("Microsoft Teams web cache", "Pages and pictures the new Teams keeps, like a browser does.", "Teams loads pictures again once; files in use while Teams runs are left alone."),
            ["teams-cache"] = new("Microsoft Teams (classic) cache", "Files classic Teams keeps to start faster.", "Teams starts slower once; it must be closed first."),
            ["vscode-cache"] = new("Visual Studio Code cache", "Files VS Code rebuilds by itself.", "Nothing: VS Code rebuilds them."),
            ["chat-media-cache"] = new("Discord and Slack caches", "Pictures and videos these apps keep.", "Nothing: loaded again when needed."),
            ["spotify-cache"] = new("Spotify data", "Music Spotify keeps, including songs saved for offline listening.", "Offline songs must be downloaded again."),
            ["package-caches"] = new("Developer package caches", "Libraries downloaded by npm, pip, NuGet, Gradle, Maven or Cargo, kept so builds need not download them again.", "The next build downloads them again (slower once, needs internet). Libraries you built and installed yourself (mvn install) are in there too."),
            ["embedded-tool-caches"] = new("Embedded tool caches", "Firmware packages and downloads kept by STM32Cube and Arduino.", "The tools download them again; a project that points at a specific package needs it re-installed."),
            ["onedrive-local"] = new("OneDrive files kept on this PC", "Files that are also in OneDrive and not set to \"Always keep on this device\". They can be made online-only.", "They need internet to open (they download again when opened)."),
            ["windows-temp"] = new("Windows temporary files", "Temporary files of Windows itself.", "Nothing; only an administrator can remove them."),
            ["update-downloads"] = new("Windows Update downloads", "Update files already installed or waiting to install.", "Nothing once installed; only an administrator can remove them."),
            ["windows-old"] = new("Previous Windows (Windows.old)", "A copy of the Windows you had before the last big upgrade. Windows removes it by itself after a while; Windows' own Temporary files page can remove it now (\"Previous Windows installation(s)\").", "Going back to the older Windows is no longer possible."),
            [Cetox.Core.Actions.OldDrivers.PlaceId] = new("Old drivers", "Driver versions that a newer version of the same driver has replaced and that no device uses. Windows keeps the newest.", "Nothing for your devices; going back to that old version is no longer possible. Only an administrator can remove them."),
            [Cetox.Core.Actions.AdminCatalog.ProgramLeftovers] = new("Leftovers of uninstalled programs (Program Files)", "Folders in Program Files that no installed program uses any more, unchanged for half a year. A guess: check each folder.", "If a folder still belonged to something, it can be put back from the Recycle Bin. Only an administrator can move them."),
            ["delivery-optimization"] = new("Windows update sharing cache", "Update pieces Windows keeps to share with other PCs (Delivery Optimization).", "Nothing; Windows downloads again what it needs. Only an administrator can remove them."),
            ["memory-dumps"] = new("Memory dumps", "Snapshots Windows saved after blue screens.", "IT can no longer study past blue screens; only an administrator can remove them."),
            ["hibernation-file"] = new("Hibernation file (hiberfil.sys)", "Where Windows saves memory when the PC hibernates; Fast Startup uses it too.", "Turning hibernation off removes it: no hibernation and a slightly slower start. Needs an administrator."),
            ["recycle-bin"] = new("Recycle Bin", "Files you deleted; they take space until the bin is emptied.", "Emptying it is permanent: check nothing in it is needed."),
            ["old-downloads"] = new("Old downloads", "Files in Downloads not changed for 90 days.", "Your files: look at the list and decide."),
            ["big-old-files"] = new("Big files not changed for six months", "Files of 500 MB or more in Desktop, Documents, Downloads, Pictures, Videos and Music.", "Your files: decide one by one; perhaps move them to another drive."),
            ["duplicates"] = new("Duplicate files", "Files of 10 MB or more that are exact copies of each other. To find them Cetox reads the files; it changes nothing.", "Keeping one copy frees the rest; check which copy you use."),
            ["leftovers"] = new("Possible leftovers of removed programs", "Folders in AppData of 100 MB or more that no installed program seems to own and that nobody changed for six months. This is a guess.", "Check first: a program may still use it."),
        },
        SizeNotReadable = "Size not readable without administrator rights.",
        FileCountText = n => n == 1 ? "1 file" : $"{n:N0} files",
        CopiesLine = (copies, size) => $"{copies} copies of {size} each",
        ChangedOn = d => $"changed {d:d MMM yyyy}",
        FindingCleanupTitle = size => $"About {size} could be cleaned safely",
        FindingCleanupDetail = "Caches and temporary files that rebuild by themselves. Tick them on Clean up and review the list before anything goes.",
        CleanupReportHeading = "What could be cleaned (sizes only; nothing was removed)",
        ShowFiles = "Show files",
        FilesOfBatch = line => $"Files of {line}",
        AdminLogNotClosed = "the closing line of the action log could not be written",
        WhyEncryptedSource = drive => $"Some of your files are on an encrypted drive, and drive {drive} is not encrypted: held there, they would lie unencrypted. So the Recycle Bin, on their own drive, is chosen. You can still choose the holding area.",
        HoldingNotEncrypted = drive => $"Drive {drive} is not encrypted: your files from an encrypted drive would lie there unencrypted while held.",
        HideFiles = "Hide files",
        RestoreSelected = "Restore selected",
        ChooseHeldFile = path => $"Choose {path}",
        HoldingUnreachable = (batches, drives) => $"{(batches == 1 ? "1 held batch" : $"{batches} held batches")} on {drives} cannot be reached now: the drive is locked, not connected or not working. Cetox keeps {(batches == 1 ? "it" : "them")} in its list; unlock or connect the drive and open Clean up again.",
        HoldingFolderGone = (batches, drives) => $"{(batches == 1 ? "1 held batch" : $"{batches} held batches")} on {drives} {(batches == 1 ? "is" : "are")} no longer where Cetox put {(batches == 1 ? "it" : "them")}: the folder was removed, or its permissions were changed. Cetox cannot restore {(batches == 1 ? "it" : "them")}. Forget {(batches == 1 ? "it" : "them")} to stop this note; anything still in that folder stays there.",
        ForgetBatches = "Forget these batches",
        BatchesForgotten = (done, all) => done == all ? $"Forgotten: {done:N0} {(done == 1 ? "batch" : "batches")} (written to the log; nothing on the drive was touched)." : $"Forgotten: {done:N0} of {all:N0} batches; the others could not be (see Show log).",
        HoldingFoundAgain = batches => $"Cetox found {(batches == 1 ? "1 held batch" : $"{batches} held batches")} from an earlier installation. {(batches == 1 ? "It is" : "They are")} listed below: restore or remove as before.",
        RecoveryFailedNote = reason => $"At start, Cetox could not finish checking an earlier cleaning ({reason}). Nothing was changed by that; it tries again at the next start, and Show log has the details.",
        ListNotSaved = " Cetox could not save the holding list, so a batch may still list files that are already done; each one is checked again before anything happens to it.",
        ExpiredListHeading = "These batches:",
        NoteLogLine = (time, type, details) => $"{time.ToLocalTime():d MMM yyyy, HH:mm} · " + type switch
        {
            "recovery-failed" => "Checking an earlier cleaning at start failed: " + string.Join("; ", details),
            "holding-leftovers" => $"{details.Count:N0} {(details.Count == 1 ? "item" : "items")} left in a holding folder after its batch was gone (not deleted): " + string.Join("; ", details.Take(3)),
            "found-again" => "Held files from an earlier installation found again: " + string.Join("; ", details),
            "forgotten" => $"A held batch Cetox could no longer reach was forgotten ({details.Count:N0} {(details.Count == 1 ? "file" : "files")}); nothing on the drive was touched",
            "recycle-check" => "The Recycle Bin took fewer items than Cetox handed over: " + string.Join("; ", details),
            "driver-remove" => $"Old drivers: removal of {details.Count:N0} started; the outcome was not recorded (Cetox stopped or the helper did not answer)",
            _ => type,
        },
        NoTickWhy = key => key switch
        {
            "recycle-bin" => "Cetox does not empty the Recycle Bin. Open it to check what is in it, then empty it there.",
            "old-downloads" => "Cetox lists old downloads but does not remove them. Open Downloads to sort them; big ones also appear under Big old files.",
            "onedrive" => "Cetox does not remove OneDrive files. In OneDrive, \"Free up space\" keeps a file online only; Storage settings can do it for files you have not opened for a while.",
            "windows-old" => "Windows removes this itself: Storage settings → Temporary files → Previous Windows installation.",
            "hibernation" => "Cetox does not turn hibernation off. Only an administrator can, in Windows' power settings; the file goes with it.",
            "check-first" => "Cetox does not remove this: it can hold things you want to keep. Clear it in the program it belongs to, if you are sure.",
            _ => "Cetox only lists this.",
        },
        WindowsWayButton = way => way switch
        {
            Cleanup.WindowsWay.RecycleBin => "Open the Recycle Bin",
            Cleanup.WindowsWay.Downloads => "Open Downloads",
            _ => "Open Storage settings",
        },
        WindowsWayName = (way, place) => way switch
        {
            Cleanup.WindowsWay.RecycleBin => "Open the Recycle Bin in Windows",
            Cleanup.WindowsWay.Downloads => "Open your Downloads folder in Windows",
            _ => $"Open Windows' Storage settings for {place}",
        },
        CleanupActNote = "Places with a tick box can be removed: tick them and press Review. Nothing is removed before you have seen the list and chosen how. A place without a tick box says why, and where Windows can do it.",
        TickPlace = name => $"Clean {name}",
        ReviewButton = "Review…",
        TickedSummary = (places, size) => $"{places} selected · {size}",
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
        ReportStatusNotChecked = "Windows status was not checked in this session (open Windows status first).",
        ReportLogHeading = "Cetox's action log",
        ReportContents = "Contents",
        ReportPageWord = "Page",
        ReportOfWord = "of",
        SavePdf = "Save as PDF",
        PdfSaved = path => $"Saved: {path}",
        ShowSelected = "Show selected",
        HideSelected = "Hide selected",
        Untick = "Untick",
        UntickName = name => $"Untick {name}",
        ReviewHeading = "Review before anything is removed",
        ReviewListing = "Listing the files…",
        ReviewSummary = (files, size, places) => $"{files:N0} files, {size}, in {places} {(places == 1 ? "place" : "places")}. Only these files are touched; files that change before then are left alone.",
        ReviewNothing = "These places hold no files that can be removed now.",
        ReviewChoose = what => $"Choose {what}",
        KeepThisCopy = "Keep this one",
        KeepThisCopyName = path => $"Keep this copy instead: {path}",
        CopyStays = "stays",
        PlaceNotReadable = "Cetox could not look inside this place (Windows did not allow it). Nothing was changed.",
        NothingFoundIn = id => id switch
        {
            "leftovers" => "No leftovers found. Cetox looks for folders of at least 100 MB, unchanged for half a year, whose name no installed program or publisher uses.",
            "program-leftovers" => "No leftovers found. Cetox looks for Program Files folders of at least 100 MB, unchanged for half a year, that nothing installed uses and only administrators can change.",
            "duplicates" => "No duplicates found (copied folders of 1 MB or more, and files of 10 MB or more, in your folders).",
            "big-old-files" => "No big old files found.",
            "old-drivers" => "No old drivers found.",
            _ => "Nothing found here.",
        },
        CopyProtected = "never removed: in OneDrive or a Windows or program folder",
        CopyNotRemovable = why => $"never removed: {why}",
        DuplicateGroupLine = (copies, size) => $"{copies} identical copies, {size} each:",
        CopiedFolderLine = (copies, files, size) => $"Copied folder: {copies} identical copies, {files:N0} files and {size} each. One tick takes the whole copy; its folders go too once they are empty:",
        DiagnosticsHeading = "When something goes wrong",
        DiagnosticsNote = "Cetox keeps a diagnostic log on this PC: what it looked at, what it decided and why, and any error, for the last 7 days. It never leaves this PC by itself. Copy it to send it to whoever helps you: paths are shortened, and file names, your user name and the PC name are hidden in the copy.",
        CopyDiagnostics = "Copy diagnostic log",
        DiagnosticsEmpty = "The diagnostic log is empty.",
        DiagnosticsCopyTitle = v => $"Cetox {v} diagnostic log (paths shortened, names hidden)",
        DiagnosticsCopied = lines => $"Copied {lines:N0} {(lines == 1 ? "line" : "lines")}: paths shortened, file names and your names hidden. Check it before you send it.",
        FolderFiles = n => $"{n:N0} {(n == 1 ? "file" : "files")}",
        CopyIsMainFolder = "never removed: it is or holds one of your main folders",
        EmptyFolder = "empty folder",
        CopiedFolderResult = (folder, done, total, emptied, notEmptied, why) =>
            $"Copied folder {folder}: {done:N0} of {total:N0} files removed"
            + (emptied > 0 ? $", and {emptied:N0} empty {(emptied == 1 ? "folder" : "folders")}" : "") + "."
            + (why.Length > 0 ? $" Not removed: {why}. Those files and their folders stay." : "")
            + (notEmptied > 0 ? $" {notEmptied:N0} empty {(notEmptied == 1 ? "folder" : "folders")} could not be removed (see Show which)." : ""),
        YourFilesNote = "Your own files are not ticked: tick each one you want to remove. For duplicates, one copy always stays.",
        LeftoversNoPermanent = "Folders left by uninstalled apps go to the holding area (kept at least 30 days) or the Recycle Bin, never straight to permanent deletion.",
        ReviewTickSome = "Tick the files you want to remove.",
        AdminSeparate = "Places that need administrator rights are cleaned on their own: Windows' own files in one step, program leftovers in another. Untick the others, then review again.",
        DriversWhy = "Old drivers are removed with Windows' own call, one package at a time; Windows keeps the newer version.",
        ActDrivers = n => $"Remove {n} old driver{(n == 1 ? "" : "s")} (Windows will ask)",
        DriversRestart = "Windows asks for a restart to finish removing some drivers.",
        DriverLine = (size, name, provider, date, inf) => $"{size,10}   {name} · {provider} · {date} ({inf})",
        AdminLeftoversNoRoom = "The Recycle Bin is too small for all of these. Tick fewer folders after emptying the Recycle Bin, or make it bigger; leftovers are never deleted for good.",
        AdminLeftoversWhy = "Program leftovers only go to the Recycle Bin, so you can put a folder back if it still belonged to something.",
        ActAdminRecycle = size => $"Move {size} to the Recycle Bin (Windows will ask)",
        AdminListing = "Windows asks for administrator rights to list these files (on a standard account: an administrator's name and password). Cetox never sees a password.",
        AdminDeclined = "You said no at Windows' prompt. Nothing was changed.",
        AdminFailed = why => $"The administrator step did not finish: {why}. Nothing else was changed.",
        AdminWayWhy = "Windows' own files are only deleted for good, as Windows' own Disk Cleanup does. Moving them elsewhere first could be misused to reach other files.",
        ActAdmin = size => $"Delete {size} for good (Windows will ask)",
        AdminWaiting = "Waiting for Windows' prompt, then deleting. Cetox never sees a password.",
        AdminReportIntro = "If nobody can give an administrator's name and password, copy this report and send it to your IT department.",
        AdminReportTitle = "Cleaning that needs an administrator (from Cetox):",
        AdminReportHow = "An administrator can remove these with Windows' own Disk Cleanup (\"Clean up system files\") or with Cetox on an administrator account.",
        AdminReportOlder = "files not changed for at least a day",
        ReportCopied = "The report is copied. Paste it into a message to IT.",
        OpenStorageSettings = "Open Windows' storage settings",
        OpenStorageName = "Open Windows' storage settings: choose Temporary files, then Previous Windows installation(s)",
        KeptCopyTicked = "You ticked the copy of a duplicate that stays. Untick it, or choose \"Keep this one\" on another copy.",
        KeptCopyTickedShort = "One copy of each duplicate must stay",
        SaveList = "Save list as text…",
        ListSaved = file => $"List saved: {file}",
        WayHeading = "How to remove them",
        WayHolding = (drive, freed, days) => freed.Length == 0
            ? $"Holding area on drive {drive} — the files are on {drive} already, so this frees no space until they are removed for good; you can restore everything for {days} days."
            : $"Holding area on drive {drive} — the space on {freed} comes free now, and you can restore everything for {days} days.",
        WayHoldingNone = "Holding area: no other fixed drive has room for this batch.",
        WayRecycle = "Recycle Bin: you can restore from Windows' Recycle Bin; the space comes free when the bin is emptied.",
        WayRecycleNone = "Recycle Bin: it has no room for this batch, so Windows would delete part of it for good.",
        WayPermanent = "Delete permanently: the space comes free now; there is no way back.",
        WhyNoOtherDrive = "This PC has no other fixed drive for a holding area, so the Recycle Bin is pre-selected.",
        WhyOtherDrivesFull = size => $"No other fixed drive has {size} free and a reserve left, so the Recycle Bin is pre-selected.",
        WhyNothingFits = "Neither a holding area nor the Recycle Bin can take this batch. Choose a way yourself, or tick fewer places.",
        RememberWay = "Remember my choice (holding area or Recycle Bin)",
        HoldingDriveLabel = "Drive for the holding area",
        AppOpenNote = app => $"{app} is open: files it is using will be left alone. Close it first to clean more.",
        ActHolding = (size, drive) => $"Move {size} to the holding area on {drive}",
        ActRecycle = size => $"Move {size} to the Recycle Bin",
        ActPermanent = size => $"Delete {size} permanently",
        ActChoose = "Choose a way first",
        Back = "Back",
        Working = (done, total) => $"Working: {done:N0} of {total:N0} files…",
        ResultHeading = "Done",
        ResultHeld = (n, size, drive) => $"Moved {n:N0} files ({size}) to the holding area on drive {drive}.",
        ResultRecycled = (n, size) => $"In the Recycle Bin: {n:N0} files, {size}. To undo, open the Recycle Bin and choose Restore.",
        ResultDeleted = (n, size) => $"Deleted: {n:N0} files, {size}.",
        ResultLeft = (o, n) => o switch
        {
            Cetox.Core.Actions.Outcome.SkippedChanged => $"Changed since the review, left alone: {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedInUse => $"In use by another program, left alone: {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedGuard => $"Refused by Cetox's own safety check, left alone: {n:N0}. This should not happen: please send the report.",
            Cetox.Core.Actions.Outcome.SkippedNoRoom => $"The holding drive became full, left alone: {n:N0}",
            Cetox.Core.Actions.Outcome.Stopped => $"Not reached before Stop, left alone: {n:N0}",
            Cetox.Core.Actions.Outcome.SkippedGone => $"Already gone (removed by their own program meanwhile): {n:N0}",
            _ => $"Windows refused, left alone: {n:N0}",
        },
        FreedMeasured = (drive, delta) => delta >= 0
            ? $"{drive} has {SizeFormat.Bytes(delta)} more free space now (measured)."
            : $"Free space on {drive} went down by {SizeFormat.Bytes(-delta)} while Cetox worked (other programs write to the disk too).",
        ShowWhich = "Show which",
        HideWhich = "Hide the list",
        RestoreBatch = "Restore this batch",
        LogIncomplete = "The closing line of the action log could not be written; the full list was written before the first file.",
        NotStartedLog = "Nothing was removed: Cetox could not write its action log first. Is the disk full?",
        HoldingListNotSaved = drive => $"Cetox could not save its list of this batch. The files are safe in the holding area on drive {drive}; Cetox sets the list right the next time it starts.",
        UndoNotFound = "Cetox could not find this batch in the holding area any more. See Holding area below.",
        UpdateInProgress = "Cetox is downloading an update and restarts when it is done. Clean up after that.",
        OtherWindowWorking = "Cetox is already working on files (in this window or another one). Try again in a moment.",
        CloseWhileWorking = "Cetox is working on files. Press Stop, wait for the result, then close Cetox.",
        RecycleMaybePermanent = n => $"Windows may have deleted up to {n:N0} of these files permanently instead of putting them in the Recycle Bin: the bin gained fewer files than Cetox handed it.",
        NotStartedHolding = drive => $"Nothing was removed: Cetox could not prepare the holding area on {drive}.",
        HoldingHeading = "Holding area",
        HoldingEmpty = "Nothing is in the holding area.",
        HoldingBatchLine = (made, drive, files, size) => $"{made.ToLocalTime():d MMM, HH:mm} · {drive} · {files:N0} files · {size}",
        Restore = "Restore",
        RemoveNow = "Remove now",
        RemoveConfirm = (files, size) => $"Remove {files:N0} files ({size}) for good?",
        RemoveYes = "Remove for good",
        Keep = "Keep",
        RestoreConflictLabel = "When a new file has the same name",
        RestoreKeepBoth = "Keep both (restored copy renamed)",
        RestoreSkip = "Leave that file held",
        RestoredResult = (done, left) => left == 0 ? $"Restored: {done:N0} files." : $"Restored: {done:N0} files. Still held: {left:N0} (see the reasons in the log).",
        RemovedResult = (done, left) => left == 0 ? $"Removed for good: {done:N0} files." : $"Removed for good: {done:N0} files. Still held: {left:N0}.",
        ExpiredCard = (batches, size, days) => $"{(batches == 1 ? "1 batch" : $"{batches} batches")} in the holding area {(batches == 1 ? "is" : "are")} older than {days} days ({size}).",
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
        LogLine = (time, what, files, outcome) => $"{time.ToLocalTime():d MMM yyyy, HH:mm} · {what} · {files:N0} files · {outcome}",
        Reconciled = (time, done, left) => $"Cetox stopped during a cleaning on {time.ToLocalTime():d MMM, HH:mm}: {done:N0} files were removed, {left:N0} were left alone. The log has the details.",
        HoldingDaysLabel = "Keep files in the holding area for",
        HoldingDaysChoice = d => d == 1 ? "1 day" : $"{d} days",
        FindingHeldTitle = batches => batches == 1 ? "1 batch in the holding area is due" : $"{batches} batches in the holding area are due",
        FindingHeldDetail = (size, days) => $"Kept for {days} days: {size}. Review them on Clean up and remove them with one click.",
        FindingDropTitle = (drive, lost) => $"{drive} lost {lost} of free space in a week",
        FindingDropDetail = "At this pace the drive fills up soon. A scan shows what grew.",
        HistoryHeading = drive => $"Free space on {drive}, last 30 days",
        HistoryEmpty = "Cetox notes free space each day it runs; the chart fills from the second day.",
        HistoryToday = free => $"Today: {free} free (updated after every scan).",
        CleanupReportNotLooked = "What could be cleaned: not looked at since Cetox was opened (Clean up, then Look).",
        HistoryBar = (day, free) => $"{day:d MMM}: {free} free",
        GrewHeading = since => $"What grew since the scan of {since:d MMM, HH:mm}",
        GrewNothing = "No folder grew by 100 MB or more since the last scan.",
        GrewFirstHeading = "What grew",
        GrewFirstScan = "First scan of this folder. Scan it again another day to see which folders grew.",
        GrewLine = (path, delta) => $"+{delta}   {path}",
        WarningsHeading = "Space warnings",
        WarnLevelLabel = "Warn me when a drive has less free space than",
        WarnLevelChoice = p => $"{p}%",
        CheckAtSignIn = "Check free space when I sign in",
        CheckAtSignInNote = "Cetox then starts briefly at sign-in, notes the free space and opens only when a drive is below your level. It appears in your startup apps, and unticking removes it.",
        WatchStartupName = "Cetox PC space check",
        IfRemoved = "If removed: ",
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

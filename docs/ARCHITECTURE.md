# Architecture

Cetox PC is one Windows desktop program in three layers. Each layer may only use the layers below it.

| Layer | Project | What it holds | May use |
| --- | --- | --- | --- |
| Window | `src/Cetox.App` (WPF) | Pages, theme (`Theme/`), command line, updater (Velopack) | Windows, Core |
| Windows readers | `src/Cetox.Windows` | Registry, drives, startup list, running processes, Windows status (WMI, event logs, TPM, join), opt-in network check, settings file, self-test | Core |
| Core | `src/Cetox.Core` (net10.0) | Space scanner, report builder, Overview findings, status rules (`Status/`), Windows support dates, startup/usage calculations, size format, all screen texts | .NET only |

Rule of thumb: anything that can be tested without Windows lives in Core and has unit tests there.

## Main parts

- **Space scanner** (`Core/Space/SpaceScanner.cs`): walks a folder with an explicit stack, never follows junctions or
  symbolic links, counts unreadable folders and goes on, counts cloud-only (OneDrive) files apart, keeps the 100
  biggest files, adds sizes up from the leaves. Stopping marks the result incomplete.
- **Report** (`Core/Reports/HealthReport.cs`): plain text for a chat or a ticket. The user folder is shown as
  `%USERPROFILE%` (`PathPrivacy`); no PC name, no user name.
- **Startup** (`Windows/StartupProbe.cs`): Run keys of the user and the PC (64- and 32-bit) and both Startup folders;
  on/off from `StartupApproved`. Store apps (`StoreStartupProbe.cs`, read only: Windows has no official switch for other programs) and
  scheduled tasks with a sign-in trigger (`ScheduledTasks.cs`, Windows' Task Scheduler interface; rules in `Core/Startup/SignInTask.cs`;
  `\Microsoft\Windows` is left out). `StartupReading.Unread` names what could not be read. One line about known programs: `Core/Startup/StartupHelp.cs`.
- **Map** (`Core/Space/SpaceMap.cs`, `App/SpaceMapView.xaml`): the same tree as the list, drawn one folder at a time.
- **Running apps** (`Windows/ProcessProbe.cs`): two samples one second apart, grouped by program; memory is private memory.
- **Settings** (`Windows/AppSettings.cs`): `%APPDATA%\Cetox\settings.json`, written atomically (temp file, then rename),
  unknown keys kept, a broken file set aside instead of lost.
- **Updates** (`App/Updater.cs`): Velopack, from the newest GitHub release of the repository CI names at build time. One question to a
  fixed address (`App/LatestReleaseSource.cs`), at most 20 seconds in all (`Core/Updates/UpdateFlow.cs`). Asks
  once at first start whether to check at start; never updates without a click. Velopack keeps its own log and
  packages under `%LOCALAPPDATA%\Cetox`; they stay on the PC and are never part of the report. Updates are not
  code-signed yet, so their integrity rests on the GitHub account.
- **Texts** (`Core/Texts.cs`): every word on screen, one `TextSet` per language (English now, Arabic later).
- **Theme** (`App/Theme/`): `Tokens.xaml` (sizes, spacing, fonts, icons), `Styles.xaml` (how every element looks),
  and one colour file per mode (`Light`, `Dark`, `HighContrast`, same keys, checked by a test). Windows' app mode picks
  light or dark; high contrast always wins; `--theme light|dark` forces one (tests). Pages never write a colour.
- **Glass** (`App/Glass.cs`, rule in `Core/Look/GlassRule.cs`, D-039; owner 2026-12-10, answer A): two layers
  **inside the window**: at the bottom Cetox's own soft background (`Backdrop` grid in `MainWindow.xaml`: a base colour
  and three soft colour clouds, keys `BackdropBase`, `Backdrop1..3`), on top the see-through menu, page, cards and
  tiles (`SidebarGlass`, `PaperGlass`, `CardGlass`, swapped in for `Sidebar`, `Paper`, `CardFace`; owner 2026-12-10:
  the whole window glassy). Popups, drop-down lists and the report box keep the solid `Card` colour. Nothing shows the
  desktop and Windows' Mica is not used: the window is opaque, the look is the same on every PC, Windows 10 included,
  and the contrast test checks every text colour on every glass stack over the base and each cloud. Solid (background layer hidden, solid sidebar) with high contrast (also when switched on while Cetox is
  open), with transparency effects off in Windows, or with `--solid`; re-checked on every Windows settings change.
  The window keeps **Windows' own title bar** (caption buttons, snap layouts, keyboard and screen-reader names); on
  Windows 11 it takes the mode's solid sidebar colour (`DWMWA_CAPTION_COLOR`) and dark title text in Dark
  (`DWMWA_USE_IMMERSIVE_DARK_MODE`); on Windows 10 it stays Windows' default. A custom title bar was not chosen: it
  needs our own caption buttons and hit-testing, loses Windows' snap layouts and costs accessibility work. The
  window's UI Automation item status says `glass` or `solid` (UI test).
- **Overview findings** (`Core/Overview/Findings.cs`): at most three "Worth a look" cards, most serious first, facts only.
- **Windows status** (`Core/Status/`, `Windows/StatusProbe.cs`): facts read without admin rights (null = not known),
  turned into lines by pure rules (tested without Windows). Recorded problems: a short list of event-log entries that
  mean a real problem, grouped, with error codes; never the raw message (it can hold names). Lines that name the
  company (domain, organisation, VPN) are marked private and reports leave their text out.
- **Readers with a limit** (`Core/Status/LimitedReaders.cs`): a source of Windows that hangs becomes "not known" after 20 seconds and is not asked twice.
- **Network** (`Windows/NetworkProbe.cs`): opt-in; one name lookup and Microsoft's connectivity test page.
- **Cleanup** (`Core/Cleanup/`, `Windows/CleanupProbe.cs`): a catalog of places (paths with tokens and "*"), each with
  a group and a risk level; measured like the space scanner (no links followed, cloud-only files skipped). Special
  readers: Recycle Bin, OneDrive local copies, old downloads, big old files, duplicates (size → hash of 64 KB → hash
  of the file), possible leftovers. 0.3 only measures.
- **Space history** (`Core/Watch/`, `Windows/HistoryStore.cs`): `%LOCALAPPDATA%\Cetox\history.json` (format version 1):
  one free-space point per drive per day (the newest 400 days of each) and folder sizes of the last 10 finished scans per folder.
  `--watch` (opt-in, one HKCU Run value) records and opens the window only below the user's warning level.

- **Safe cleaning, 0.5** (`Core/Actions/`, `Windows/FileActions.cs`, `RecycleBin.cs`, `HoldingStore.cs`, `Protection.cs`,
  `App/Pages/CleanupPage`; plan `docs/reviews/2026-12-10-plan-0.5.md`). Decisions in Core, tested with fake file
  operations; file operations in Windows, tested on real files on the runner's C: and D:.
  - *Plan* (`PlanBuilder`): every file of the ticked places, walked like the Look; only Safe catalog places (Q34 A).
    The review list is the plan; the runner never enumerates anything itself. The action button sets `Confirmed`.
  - *Guard* (`SafetyGuard`, list from `Protection.Guard()`): independent of the catalog. A file must lie strictly
    inside its place; the place may not be a drive root, the profile or AppData; neither may be in or above a
    protected folder (known folders found the way Windows keeps them, OneDrive, Windows and program folders, Cetox's
    own folders, every holding area). Paths are checked as text ("..", UNC, device paths, streams, 8.3 names refused).
  - *Runner* (`ActionRunner`): log line with the whole list first (no line, no action); per file: Stop, guard, "still
    the same file", the way, two 200 ms retries when in use; every file ends with one `Outcome`; closing log line.
  - *File operations* (`FileActions`): `CreateFile` exclusive (share 0) with `FILE_FLAG_OPEN_REPARSE_POINT`; size,
    times, link count read with `GetFileInformationByHandle`; the file's real place checked with
    `GetFinalPathNameByHandle` (a junction on the way or a substituted drive is refused); delete with
    `SetFileInformationByHandle` (`FileDispositionInfoEx`, read-only allowed; classic `FileDispositionInfo` on older
    Windows) on that handle. Holding: copy to `.cetox-partial` while hashing, flush, read back and compare SHA-256,
    set times, rename written through (`MoveFileEx`), then delete the original through its handle (`MoveChecked`,
    also used to restore, where it also compares with the fingerprint noted at holding). Only a partial copy the
    call made itself is ever deleted. Files with hard links are left alone.
  - *Recycle Bin* (`ShellRecycleBin`): `SHFileOperation` with allow-undo and `FOF_WANTNUKEWARNING`, owned by the
    Cetox window, so Windows asks in front of Cetox before any permanent delete; room checked beforehand from the
    bin's own settings (else 5 % of the drive) and the "no Recycle Bin" group policy; the bin's item count is compared
    before and after a batch and a shortfall is told to the user.
  - *Holding area* (`HoldingStore`, review 0.5 B1/B2): held files in `X:\Cetox Holding\<account SID>\<batch>\files\<C\…>`
    on fixed, non-USB NTFS drives other than the Windows drive (Q35 A). The account folder is made with protected
    permissions (account, SYSTEM, Administrators); before every use: NTFS, no link on the way, owner is the account
    (or Administrators/SYSTEM). Cetox's own list per batch, with a SHA-256 per file, is
    `%LOCALAPPDATA%\Cetox\holding\<batch>.json` (atomic, three tries) and is the only list trusted; `manifest.json`
    next to the files is a copy for people, never read. Held places are worked out from the batch folder and the
    original path; a batch whose drive letter changed is looked for on the other fixed drives. Restore with keep-both
    or skip; removal and the expired list (Q36 A) only on the user's click; each needs its log line first.
  - *Very large cleanings* (`Core/Actions/HoldingParts.cs`, HLD-12): a list stays below 64 MB, so `HoldingStore.Run` splits a plan into parts: ordinary batches with
    an extra `Group` (the plan's id). All lists and "started" lines are written before the first file moves. `Batches()` joins the parts (`Parts`), and restore,
    removal, log and recovery walk them. Folder dates shared by two parts are brought in line at the end (`ShareDates`).
  - *Crash recovery* (`HoldingStore.Reconcile`, at start under the lock): unfinished batches, lists left "holding",
    cut-off restores and removals are worked out from the log and the disk. A partial copy is deleted while its
    source exists, renamed into place when the source is gone and the copy is complete.
  - *One window at a time* (`ActionLock`): a file opened without sharing in `%LOCALAPPDATA%\Cetox`; batches,
    restores, removals and recovery take it. The window does not close while Cetox works on files.
  - *Log* (`ActionLogFile`): `%LOCALAPPDATA%\Cetox\actions.log`, JSON lines, flushed per line. Past 1 MB it is put aside
    as `actions.log.1`, `.2`, … (highest = newest; 40 MB in all), never with an unfinished batch in it: an antivirus program reads the
    whole file for every line (ACT-10). Full paths on this PC only, never in the report (Q37 A). A second copy in `%LOCALAPPDATA%\Cetox
    history` follows in the background, because uninstalling and Setup over an existing Cetox empty the first folder;
    `KeepHistory` brings the lines back at start, before recovery. The copy never decides whether an action may run.
  - *Review words* (`Core/Actions/ReviewWords.cs`, D-068): the holding area's line and the warning card. What changes
    the user's choice gets the card (`WarnCardStyle`); explanations stay ordinary text.
  - *Pre-selection* (`WayChooser`, D-040/D-044): holding area if a drive has room for the batch plus 1 GB; else the
    Recycle Bin with the reason; else nothing. Never "delete permanently"; "remember my choice" never remembers it.
- **Administrator helper** (`Windows/AdminHelper.cs`, rules in `Core/Actions/AdminCatalog.cs`): Cetox's own program file,
  started with Windows' prompt, no window. `--admin-clean` lists the administrator places, then waits on the same private pipe
  for the plan (one prompt; `AdminSession` on the window's side; closing the pipe ends it, 30 minutes at most).
  `AdminProtocol.Check` accepts only files of its own list, unchanged, still in a fixed place and not in use.
  `--admin-startup` and `--admin-drivers` do one job each, every entry looked up again. The window checks that the program
  on the pipe is the one it started. The helper writes nothing: its log lines go through the pipe and must be written first.
- **Folding in the review** (`ReviewRow.Parent`, `Inside`, `Open`; D-076): the files of a copied or leftover folder are rows of the
  review that are left off the screen while their folder is closed. Everything that must hold all files (the plan, "Save list") uses the
  rows, never what is on screen.
- **Folder dates** (`FolderDate` in the holding list): the dates before the batch and the changed date right after it; a restore puts
  the old ones back only where that second date is still there.
- **Where the time goes** (`Core/Diagnostics/PartTimes`): one line per batch and restore in the diagnostic log.
- **One walk per look** (`Core/Cleanup/SharedWalk`): old downloads, big old files, duplicates and OneDrive read the user's
  folders from one walk. The review walks again; the duplicate result is reused only while nothing changed.
- **What leaves the PC** (`AppState.Hidden`, `DiagnosticMask`): every copy of a log or crash record is hidden one way.
  Reports hide folder and server names too when "hide names" is ticked.
- **Battery** (`Windows/BatteryReader.cs`): capacity from Windows' battery device interface.
- **Colour mode** (`Core/Look/ThemeRule.cs`, `App.RefreshTheme`, `ThemeSwitch`): high contrast, then `--theme`, then
  the user's System/Light/Dark, then Windows. Re-worked out on every Windows settings change; the colour file is
  swapped while open and `ThemeChanged` lets the glass, the title-bar icon and pages with coloured rows follow.
- **Title-bar icon** (`App/TitleIcon.cs`): only the window's small icon (`WM_SETICON`, `ICON_SMALL`) is the coconut of
  the mode, made at the window's DPI; the big icon (taskbar, Alt+Tab) stays the exe's tile.

- **Reasons** (`Core/Actions/Reasons.cs`): why a file stayed is a key in the code and the log ("hard-links"); its words stand in `Texts.cs`
  (`ReasonWords`). Sentences in logs of 0.15 and older are shown as they are.
- **What the Clean up page says and decides** (`Core/Actions/ResultLines.cs`, `WayJudgement`, `Core/Throttled.cs`): rules in Core with tests; the
  page has one view of places that moves to the open category's tab (`CleanupTabs`), a side panel, and `FitSide` for narrow windows; it is three files (`CleanupPage.xaml.cs` look and review, `.Admin.cs`, `.Holding.cs`).
- **Error codes** (`Core/Errors/ErrorCodes.cs`, words in `Texts.ErrorCodeWords`): reads the code out of what was typed; a list inside Cetox,
  nothing goes online; a code that is not in the list is called unknown.
- **Hardware advice** (`Core/Hardware/HardwareAdvisor.cs`): pure rules. Memory from days measured while Cetox is open or by the sign-in check
  (`SpaceHistory.Memory`), drives from `StatusProbe.ReadDrivesForAdviceAsync`. Shown on Windows status and in both reports.
- **Size of duplicates** (`Core/Cleanup/DuplicateSizes.cs`): chosen on Clean up. A result found by another size is taken off the page until the next look.
- **This PC or the Example PC** (`Windows/PcReaders.cs`): the pages read through one set of readers chosen once at start. The invented
  Example PC (`ExamplePc.cs`, website pictures) has a log that takes no line, so no action can run there.
- **Diagnostic log** (`Core/Diagnostics/`): one file per day, seven days, on this PC; copied only by a click and hidden then.
- **Crash record** (`Windows/CrashLog.cs`), **one window per account** (`Windows/SingleInstance.cs`), **where the window opens**
  (`Core/Watch/WindowPlace.cs`, `App/WindowPlacing.cs`).
- **Room for the log on a full drive** (`Windows/LogReserve.cs`): a small file given up when the log cannot be written.
- **Closing apps** (`Windows/AppCloser.cs`), **startup switch** (`Windows/StartupSwitch.cs`), **Windows' animations and tips**
  (`Windows/WindowsSwitches.cs`): Windows' own switches, each with a log line first and Undo.
- **Old drivers** (`Core/Actions/OldDrivers.cs`, `Windows/DriverStore.cs`), **leftovers of removed programs** (`Windows/ProgramLeftovers.cs`).
- **Drives the page may act on** (`Windows/LocalDisk.cs`): network and substituted drives are named, not looked at.
- **PDF report** (`Windows/Reports/`, built from `Core/Reports/ReportOutline.cs`, the same sections as the text).

## Tests

A test names the requirement it proves (`NEV-05`); `node tools/list-untested.mjs` lists entries no test names.
`tools/break-rules.mjs` breaks one safety rule at a time and expects a test to fail.

| Kind | Where | Runs |
| --- | --- | --- |
| Unit | `tests/Cetox.Core.Tests` | every push |
| Windows readers, settings, self-test | `tests/Cetox.Windows.Tests` | every push (Windows runner) |
| Performance (50,000 generated files) | `PerformanceTests.cs`, `Category=Performance` | every push, alone |
| End to end: report and self-test of the published exe | `ci.yml` | every push |
| Pages in light and dark, glass and `--solid`, screenshots, accessibility (Axe.Windows fails the build), behaviour checks | `tests/Cetox.UiTests` | every push |
| Text contrast of the colour files (4.5 : 1, see-through colours composited, gradients at every stop) | `LookTests.cs` | every push |
| Real drive scan (C:\ of the runner, ~1.2 M files) | `ci.yml` | main and manual runs |

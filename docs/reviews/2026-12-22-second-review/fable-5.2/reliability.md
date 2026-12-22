Model: Fable 5.2 (claude-fable-5-2)

# Reliability on real Windows PCs — Cetox PC 0.11.0 (commit d44ab63)

## 1. What I looked at, and how

I read the code paths that meet a real PC, not the pure rules: start and command line (`src/Cetox.App/Program.cs`,
`App.xaml.cs`, `MainWindow.xaml.cs`, `AppState.cs`, `Updater.cs`, `Core/Updates/UpdateFlow.cs`), everything that
stores state (`AppSettings.cs`, `HistoryStore.cs`, `CrashLog.cs`, `ActionLock.cs`, `HoldingStore.cs` with the action
log, `Core/Diagnostics/DiagnosticLog.cs`), the probes (`StatusProbe.cs`, `WindowsProbe.cs`, `ProcessProbe.cs`,
`NetworkProbe.cs`, `StartupProbe.cs`, `StartupSwitch.cs`, `WindowsSwitches.cs`, `DriverStore.cs`, `CleanupProbe.cs`,
`Protection.cs`), the file work (`FileActions.cs`, `RecycleBin.cs`, `AdminHelper.cs`, `Core/Actions/SafetyGuard.cs`,
`ActionRunner.cs`), the scanner and measurer, the status rules, the pages' threading and error handling (by grep and
by reading the Clean up, Space and main-window code), `app.manifest`, `ci.yml` and the green CI log.
**Measured** (a copy of `Cetox.Core` built in my own folder, .NET 10, Linux): the scanner keeps about **595 bytes per
folder** (300,000 folders / 1.2 M files: 170 MB kept, 352 MB peak); the "started" log line of a 100,000-file batch is
**11.9 MB**. **Checked outside the repository:** Velopack's own documentation on uninstalling and on preserved files.
**Could not check:** anything that needs Windows (no run of the app, no Windows 10, no standard account, no managed
PC, no other display scaling, no real update). Every claim about what Windows or Velopack does at run time is tagged
**I** and has a test. I did not read other reviewers' reports or `docs/reviews/2026-12-21*`.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| R-01 | Uninstalling Cetox deletes the only list of the holding area; held files are orphaned | High | M | F (code, Velopack docs) |
| R-02 | "Update and restart" can end Cetox in the middle of a batch | Medium | S | F code / I effect |
| R-03 | On a full C: nothing can be cleaned: the log line must be written first | Medium | M | F (11.9 MB measured) |
| R-04 | Status page says "fine" when a reader failed or timed out | Medium | S | F |
| R-05 | A blocked administrator prompt ends in "Something went wrong" and a stuck review | Medium | S | F code / I trigger |
| R-06 | With Desktop/Documents in OneDrive, the Look counts files the review can never offer | Medium | M | F code / I effect |
| R-07 | Space scan keeps ~600 bytes per folder for the whole session | Medium | M | F (measured) |
| R-08 | The sign-in check rarely runs on PCs that sleep, never snoozes, and judges by percent only | Medium | M | F code / I effect |
| R-09 | No test meets a real PC: CI is one Windows Server image; the self-test checks five readers | Medium | M | F |
| R-10 | Unsigned program: Smart App Control and company allow-lists can block install and update | Medium | L | I |
| R-11 | Windows shutting down during a batch meets a message box, not a stop | Low | S | F code / I effect |
| R-12 | An error during start leaves a process without a window | Low | S | F code / I trigger |
| R-13 | Settings file read on the window's thread many times; slow with a redirected AppData | Low | S | F code / I effect |
| R-14 | Moved Downloads folder not found; a mapped network home drive is offered, then refused | Low | S | F code / I effect |
| R-15 | Two windows overwrite each other's space history | Low | S | F |
| R-16 | English sentences take the PC's calendar and number format | Low | S | F |
| R-17 | Small probe assumptions: BitLocker reads "C:", update titles in English, hot-fix dates | Low | S | F / I |
| R-18 | Documents describe an older state (no logs, history in %APPDATA%) | Low | S | F |

## 3. The findings

### R-01 Uninstalling Cetox deletes the only list of the holding area (High, M)

- **F** The installer package id is `Cetox` (`.github/workflows/ci.yml:119`, `vpk pack --packId Cetox`), so Velopack
  installs into `%LOCALAPPDATA%\Cetox`.
- **F** Cetox keeps its own data in that same folder: the holding lists (`HoldingStore.cs:45-46`, `…\Cetox\holding`),
  the action log (`HoldingStore.cs:633-634`), the space history (`HistoryStore.cs:18-20`), crash log, diagnostics.
- **F** Those lists are the only ones trusted: `HoldingStore.cs:16-19` "That list is the only one Cetox trusts. The
  "manifest.json" next to the held files is a copy for people and is never read."
- **F** Velopack's documentation says the uninstaller removes the whole install directory and that anything stored
  inside it is lost; only data outside it (for example `%APPDATA%\<id>`) survives. The uninstall hook only removes the
  sign-in check (`Program.cs:21-23`).
- **When:** the user uninstalls (or uninstalls and installs again, the usual advice after any trouble) while batches
  are held. **I** The same may happen when `Setup.exe` is run over an existing installation, and on company PCs that
  delete the local profile at sign-out; neither could be checked here.
- **Effect:** the held files stay in `X:\Cetox Holding\<account>\<batch>\files\…` but Cetox no longer shows them:
  no Restore, no "expired" card, the space is never given back, and the action log that said what went where is gone
  too. Nothing is deleted, and the files can be copied back by hand, but the user is not told where they are. The
  website's promise "everything can be restored for as long as you choose" (`website/index.html:328`) is then false.
- **R** (1) Keep the holding lists and the action log outside the install folder (a separate per-PC folder such as
  `%LOCALAPPDATA%\Cetox data`, with a one-time move at start). (2) Independently, at start look on the holding drives
  for batch folders of this account that have no list, and show them as "found, not listed" with their size and an
  "Open folder" button; adopting them from `manifest.json` is a data-safety decision for that reviewer. (3) Say in the
  holding card and the user guide where the files physically are.
- **Test:** hold a batch, uninstall, install again: the batch must still be listed and restorable. Repeat with
  running `Setup.exe` over the installed version.

### R-02 "Update and restart" can end Cetox in the middle of a batch (Medium, S)

- **F** `MainWindow.xaml.cs:230-244` (`OnBannerYes`) calls `DownloadAndRestartAsync` with no look at
  `App.State.Busy`; `Updater.cs:88` then calls `Manager.ApplyUpdatesAndRestart(_info)`. The only guard for running
  work is in `OnClosing` (`MainWindow.xaml.cs:263-271`), which a restart by the updater does not pass through.
- **When:** the update banner is open (check at start), the user starts a cleaning, restore or removal and presses
  "Update and restart" while it runs, or presses it first and starts a batch during the download.
- **Effect (I):** Cetox ends between two files. The next start reconciles from the log and the disk, so no loss is
  expected, but the user sees "Cetox stopped during a cleaning" caused by Cetox itself.
- **R** Disable the banner's button (with a line why) while `Busy > 0`, and refuse to start a batch while a download
  runs. **Test:** UI test with `--test-update` plus a slow sandbox batch: the button must be off.

### R-03 On a full C: nothing can be cleaned (Medium, M)

- **F** `ActionRunner.cs:75-79`: no "started" line, no action. `ActionLogFile.Append` (`HoldingStore.cs:636-654`)
  writes to `%LOCALAPPDATA%\Cetox\actions.log`, on C:. The line names every file: **11.9 MB for 100,000 files**
  (measured), about 1.6 MB for the 13,330 files of the website picture.
- **When:** C: has less free space than that line (a drive at 0 bytes is the classic case this product exists for).
- **Effect:** "Nothing was removed: Cetox could not write its action log first. Is the disk full?"
  (`Texts.cs:1056`). Honest, but a dead end: even moving temp files to a holding area on D: is refused. Restores and
  removals from the holding area are refused the same way (`HoldingStore.cs:315`, `:373`).
- **R** Keep a small reserve file next to the log (for example 16 MB, made at first start) and give it up when a
  write fails for lack of space; or, for a holding batch, write the first line on the holding drive. Add the case to
  the Windows tests with a small virtual drive (the runner can make a VHD) or a fake log that reports "full".

### R-04 Status page says "fine" when a reader failed or timed out (Medium, S)

- **F** `StatusProbe.cs:25,27`: on a time-out (20 s) or any error the hardware reader answers
  `new HardwareFacts([], null, [])` and the event reader an empty list. `Query` (`StatusProbe.cs:363-374`) also turns
  every WMI failure into an empty list.
- **F** `StatusChecks.cs:126-127` turns "no devices" into `CheckState.Fine` with "No device reports a problem."
  (`Texts.cs:783`); `StatusPage.xaml.cs:94-95` turns "no events" into Fine with "Windows recorded none of the
  problems Cetox looks for." (`Texts.cs:745`). Disks and antivirus do it right (empty = "could not read").
- **When:** a damaged WMI store, a hung Windows Update or event-log service, a slow disk at start (the Overview
  starts the reading while the PC is still busy; up to 500 events per log are formatted one by one).
- **Effect:** a green line and a clean report for IT about something Cetox did not read. This breaks the code's own
  rule "Null always means could not be read, never no" (`StatusChecks.cs:16`).
- **R** Make both facts nullable (null = not read) and show "could not read"; let `Query` tell "failed" from
  "nothing found". Tests: the pure rules with null facts.

### R-05 A blocked administrator prompt ends in "Something went wrong" (Medium, S)

- **F** `AdminHelper.cs:372` catches only `NativeErrorCode == 1223` (the user said no). Any other
  `Win32Exception` from `Process.Start` with `runas` leaves `Session`, and `CleanupPage.xaml.cs:538`
  (`await AdminBridge.ListAsync(...)` inside `async void OnReview`) has no `try` around it. The batch path does catch
  (`CleanupPage.xaml.cs:999`), and so the two differ.
- **When (I):** PCs where the organisation switches elevation prompts off for standard accounts or blocks the
  program for elevation; these are the colleagues' PCs.
- **Effect:** the last-resort box "Something went wrong … Please copy this message into your bug report"
  (`App.xaml.cs:58-64`), and the review stays on "listing".
- **R** Catch `Win32Exception` in `Session` and return a plain reason ("Windows did not allow the administrator
  prompt on this PC"), then show the note for IT as after a "No". **Test:** on a standard account with the policy
  "User Account Control: behaviour of the elevation prompt for standard users = automatically deny".

### R-06 With Desktop/Documents in OneDrive, the Look counts files the review can never offer (Medium, M)

- **F** The Look measures big old files and duplicates in the user's folders wherever Windows keeps them
  (`CleanupProbe.cs:94-102`, `:164-177`). The guard protects every OneDrive folder for all files, ticked or not
  (`Protection.cs:39`, `SafetyGuard.cs:38-42`), and the planner drops what the guard refuses
  (`YourFilesPlanner.cs:38-41`, `:49`).
- **When:** OneDrive backup of Desktop, Documents and Pictures is on (offered by Windows 11 setup, standard on many
  company PCs).
- **Effect (I):** the "Your files" tile and the report show gigabytes of big old files and duplicates; the review
  then lists few or none of them and does not say why for big old files (duplicates get "never removed: in
  OneDrive…", `Texts.cs:971`). The user reads this as a fault.
- **R** Measure with the same rule as the review (leave out what the guard would refuse), or show the part in
  OneDrive as its own line "in OneDrive: Cetox does not remove these". **Test:** Windows test with a sandbox whose
  Documents lies under the sandbox OneDrive folder: Look total = review total.

### R-07 Space scan keeps ~600 bytes per folder for the whole session (Medium, M)

- **F** Every folder becomes a `SpaceNode` with its name and its full path as two strings
  (`SpaceScanner.cs:10-15`), plus the visit list (`:105`); the result stays in `AppState.LastScan` until the next scan.
- **F** Measured: 300,000 folders → 170 MB kept, 352 MB peak (595 bytes per folder). **I** A developer's or a large
  data drive with 2 million folders needs about 1.2 GB; CI's real-drive scan (157 GB, `ci-log.txt`) is far smaller.
- **Effect:** on a 4–8 GB PC Cetox itself becomes the heavy program, or the scan ends with "out of memory" on the
  status line (`SpacePage.xaml.cs:86-90` catches it, so no crash).
- **R** Drop the stored full path (build it from the parents when asked), free the visit list before returning, and
  keep only folders above a small size below a certain depth. Add a memory figure to the performance test.

### R-08 The sign-in check: rarely runs, never snoozes, percent only (Medium, M)

- **F** The check is one Run value started at sign-in (`HistoryStore.cs:83-108`); nothing runs after sleep or
  hibernate. Free-space points are otherwise only written when the window opens or a scan ends (`AppState.cs:108-121`).
- **I** A laptop that is closed and opened but restarted once a month gets about one point a month: the 30-day chart
  and the "dropped 5 GB in 7 days" card (`SpaceHistory.cs:118-125`) have nothing to work with, and the warning comes
  weeks late. The box is called "Check free space when I sign in" (`Texts.cs:1108`), which is true but will be
  understood as "watches my drive".
- **F** Below the level the window opens at every sign-in with no "not again this week" and no line saying why it
  opened (`App.xaml.cs:109-120`).
- **F** The rule is percent only (`SpaceHistory.cs:136`): a 2 TB drive with 150 GB free is "below 10 %" and gets
  "Windows can slow down or misbehave when its drive is this full" (`Texts.cs:550`), which is not true there.
- **F** A portable copy that is deleted leaves its Run value behind (only the installer's uninstall removes it).
- **R** Product question 1 below. Technically: add an absolute floor to the warning (for example below 10 % **and**
  below 30 GB, or below 5 GB whatever the percent), a "remind me in 7 days" choice, and one line in the window when
  the check opened it.

### R-09 No test meets a real PC (Medium, M)

- **F** CI runs on one image, Windows Server 2025 24H2 (`ci-log.txt`: "Image: windows-2025-vs2026"), English, one
  administrator account, 100 % scaling, no OneDrive, no antivirus product in Security Center, no battery, no TPM
  owner, no policy. Windows 10 (NFR-01) is never run, although the code has Windows 10 branches
  (`FileActions.cs:327-330` classic delete, `Glass.cs` caption colour, `WindowsSwitches.cs:152`).
- **F** The in-product self-test has five checks, all readers (`SelfTest.cs:20-37`). It does not test what breaks on
  other PCs: writing settings and the action log, taking the action lock, whether a holding drive is usable and why
  not, the known folders and OneDrive roots found, WMI namespaces and event logs readable, the program's own place.
- **R** (1) Grow the self-test into the "works on this PC?" probe for colleagues: one line per item above, each with
  the reason, nothing personal (drive letters and yes/no only), still read-only apart from one probe file in Cetox's
  own folder. (2) Before 1.0, one written pass on: Windows 10 22H2; a standard account; a PC with OneDrive backup of
  Documents; 150 % scaling on a 1366×768 or 1920×1080 laptop; a non-English Windows with a non-ASCII user name; a PC
  with one drive only. (3) A second CI job with `windows-2022` costs nothing and catches API differences of the
  Windows 10 generation.

### R-10 Unsigned program: Smart App Control and company allow-lists (Medium, L)

- **F** `docs/ARCHITECTURE.md`: "Updates are not code-signed yet". The program installs per user under
  `%LOCALAPPDATA%` and its helper is started from there with the administrator prompt.
- **I** Windows 11 with Smart App Control on, and company PCs with AppLocker or App Control rules, refuse unsigned
  programs from the user profile; SmartScreen warns on every download. "For colleagues first" means exactly these PCs.
  Cetox cannot detect or explain this itself: it simply does not start, or an update fails to apply.
- **R** Product question 2. Until signed: say it plainly on the download page and in the README, with what the user
  will see. **Test:** install on a Windows 11 PC with Smart App Control on, and on one managed PC.

### R-11 Windows shutting down during a batch (Low, S)

- **F** `MainWindow.xaml.cs:263-271` answers every close with `e.Cancel = true` and a modal message box; there is no
  handler for the session ending (grep: no `SessionEnding`).
- **I** At shutdown or sign-out Windows shows "this app is preventing shutdown"; the user chooses "shut down anyway"
  and Cetox is ended mid-file. Reconcile at the next start covers it.
- **R** On session end: press Stop for the user (cancel the token), give Windows the reason text
  (`ShutdownBlockReasonCreate`), no message box.

### R-12 An error during start leaves a process without a window (Low, S)

- **F** `OnStartup` is `async void` (`App.xaml.cs:41`); errors go to the dispatcher handler, which shows a box and
  marks them handled (`App.xaml.cs:58-64`); `App.xaml:4` has `ShutdownMode="OnMainWindowClose"`. Unprotected calls
  before the window exists: `WindowsProbe.AppsUseDarkMode` (`WindowsProbe.cs:62-66`), `DriveInfo.GetDrives()`
  (`WindowsProbe.cs:87`), `History.Record` on a history file with `"Points": null` (`SpaceHistory.cs:50`).
- **I** After the box, no window was ever made, so Cetox keeps running unseen; with `--watch` one more at each sign-in.
- **R** Wrap the part of `OnStartup` before `main.Show()` in a `try` that logs, tells the user and calls `Shutdown(2)`.

### R-13 Settings file read on the window's thread (Low, S)

- **F** `AppState.cs:44` and `:105`: `HoldingDays` and `WarnPercent` load `settings.json` on every call; they are
  called per drive row and per redraw (`OverviewPage.xaml.cs:104,128`, `SpacePage.xaml.cs:155`,
  `CleanupPage.xaml.cs:791,1181`). The file is in roaming AppData (`AppSettings.cs:40-41`).
- **I** With AppData redirected to a file server (company PCs) each call is a network read on the window's thread;
  off the network each waits for a time-out. **R** Load once, keep in memory, write through `Save`.

### R-14 Moved Downloads; mapped network home drive (Low, S)

- **F** "Old downloads" and the user-folder list use `{UserProfile}\Downloads` as text
  (`CleanupCatalog.cs:122`, `CleanupProbe.cs:101`), while the guard asks Windows for the real folder
  (`Protection.cs:17`). A Downloads folder moved to D: is not looked at; an old empty one is.
- **F** Network paths written as `\\server\…` are left out (`CleanupMeasurer.cs:327`), a mapped letter (`H:\Documents`)
  is not. **I** Its files are measured and offered; at the action each is refused with "its real place is not the
  listed one" (`FileActions.cs:309`), which nobody will understand.
- **R** Use the known folder for Downloads; leave out roots on drives that are not fixed, and say so on the tile.

### R-15 Two windows overwrite each other's space history (Low, S)

- **F** Each window loads the history once (`AppState.cs:102`) and saves its whole copy (`AppState.cs:108-121`); the
  save is atomic but last writer wins. A scan recorded by window A is lost when window B saves later. The lock file
  covers only file actions (`ActionLock.cs`). **R** Load again just before changing and saving, or one window only.

### R-16 English sentences take the PC's calendar and number format (Low, S)

- **F** Texts format with the PC's culture (`Texts.cs:646` `{time.ToLocalTime():d MMM yyyy, HH:mm}`, `:N0`
  everywhere), sizes with the invariant one (`SystemFacts.cs:49`). No code sets a culture.
- **Effect:** on a German PC "1.234 files, 476.9 GB" (the dot means two things in one line); on an Arabic (Saudi) or
  Thai PC the log and holding lines carry Hijri or Buddhist years and local month names inside English sentences,
  also in what the user pastes for IT. Identifiers and file names are safe (all invariant: checked).
- **R** Until a language is translated, format with the language of the text (English); when Arabic arrives, with
  that text set's culture and the Gregorian calendar.

### R-17 Small probe assumptions (Low, S)

- **F** `StatusProbe.cs:44` asks BitLocker for `"C:"`, not for the Windows drive (the rest of the code asks Windows
  where it is, `CleanupProbe.cs:87`).
- **F / I** `StatusChecks.cs:269-274` filters Defender updates by English words; the definition updates carry a KB
  number that is found in every language, the "Antimalware Platform" update does not, so on a non-English Windows it
  can count as "last update installed" and hide months without Windows updates.
- **I** `StatusProbe.cs:172` parses the hot-fix date with the invariant culture; a day-first text such as
  "09.12.2026" would be read as September. It is only the fallback when the update history cannot be read.
- **F** A reader that passes its 20 s limit keeps its thread (`StatusProbe.cs:34-36`); every "Check again" on a PC
  with a hung service adds up to five.

### R-18 Documents describe an older state (Low, S)

- **F** `docs/TESTING.md:211-212`: "keeps its one setting in `%APPDATA%\Cetox\settings.json`. It writes no logs."
  Today there are an action log, a crash log, a diagnostic log, the history and the holding lists.
  `docs/ARCHITECTURE.md` and `SpaceHistory.cs:21` place the history in `%APPDATA%`; the code uses
  `%LOCALAPPDATA%` (`HistoryStore.cs:18-20`). **R** One "what Cetox keeps on this PC, and where" table; it is also
  the base for R-01.

### For other reviewers (one line each)

- Performance: `ci-log.txt` "PERF hold 20000 files: 27.1 s; restore: 353.8 s", restoring is 13 times slower than holding.
- Security: the administrator helper is the program file in the user's own profile, started elevated (`AdminHelper.cs:353-370`).
- Data safety: `DriverStore.InUse` returns an empty set when Windows refuses the device list (`DriverStore.cs:54`), and every older package then counts as unused.
- Data safety: a Recycle Bin question from the hidden elevated helper has no owner window (`AdminHelper.cs:118`, `ShellRecycleBin(IntPtr.Zero)`).

## 4. What works well — keep it

- Every stored file is written to a temporary file, flushed and renamed, and an unreadable file blocks saving
  instead of being replaced by an empty one (`AppSettings.cs`, `HistoryStore.cs`, `HoldingStore.cs:599-622`).
- Power cut and crash are designed for, not hoped for: log line first, reconcile at start under the lock, a holding
  drive that is not reachable is left for the next start (`HoldingStore.cs:458-528`).
- Each probe fails alone and has a time limit (`StatusProbe.cs:16-39`); pages catch, say what happened and stay open.
- The standard-account case is thought through end to end (D-056): pipe owner check, the Recycle Bin of the other
  account refused before any prompt (`AdminHelper.cs:33-53`, `:101-109`, `CleanupPage.xaml.cs:529`).
- Paths of 260 characters and more, 8.3 names, substituted drives and junctions on the way are handled or refused
  with a reason (`FileActions.cs:149-150`, `:302-318`).
- Machine-read names and ids use the invariant culture throughout (batch ids, log file names, crash marker).
- Cloud-only files are never opened, links never followed, removable and USB disks never used for holding.
- Per-monitor DPI awareness is declared and the window never opens larger than the work area
  (`app.manifest:20`, `MainWindow.xaml.cs:21-26`).

## 5. Product questions for the owner

1. **Free-space watch on PCs that sleep instead of signing out (R-08).**
   A. (recommended) Keep "at sign-in" only, but add an honest line under the box ("checks once at each sign-in; a PC
   that only sleeps is checked when you open Cetox"), a size floor so big drives do not warn falsely, and "remind me
   in 7 days". Cost: small. B. Add an opt-in daily check through Windows' Task Scheduler. Cost: medium, and it is
   background work the product rules are strict about. C. Leave as it is. Cost: none; the warning stays late on laptops.
2. **Code signing before sharing with colleagues (R-10).**
   A. (recommended) Apply for a free signing service for open-source projects and sign installer, program and
   updates; until then state the warnings plainly on the download page. Cost: an application and CI work, no money.
   B. Publish through the Microsoft Store (signed by the Store). Cost: packaging work, Store rules, another update
   path. C. Stay unsigned for 1.0 and document it. Cost: some colleagues cannot install it at all.
3. **Held files after uninstalling (R-01).**
   A. (recommended) Lists move out of the install folder, so a reinstall finds every batch again; uninstall leaves
   the held files and the lists in place. Cost: medium. B. Additionally offer "restore or remove everything held"
   inside Cetox before uninstalling (the uninstaller itself cannot ask). Cost: small on top of A. C. Only document
   where the files are. Cost: small; the promise "can be restored" stays broken after an uninstall.

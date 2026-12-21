# Reliability on real Windows PCs (R-) — Cetox PC 0.11.0, commit d44ab63

## 1. What I looked at, and how

Read-only review of the frozen commit. Read in full: `src/Cetox.App/{Program,App.xaml,AppState,MainWindow.xaml,Updater,Glass}.cs`,
`app.manifest`, `App.xaml`, the three `.csproj` files, `src/Cetox.Windows/{WindowsProbe,StatusProbe,ProcessProbe,StartupProbe,
CleanupProbe,Protection,AppSettings,HistoryStore,ActionLock,CrashLog,AdminHelper,RecycleBin,NetworkProbe,DriverStore,SelfTest}.cs`,
`src/Cetox.Core/{Space/SpaceScanner,Cleanup/CleanupMeasurer,Actions/ActionLog,Updates/UpdateFlow,Watch/SpaceHistory,
Diagnostics/DiagnosticLog,Reports/PathPrivacy}.cs`; in part: `HoldingStore.cs` (head, Check/CanHold, Batches, Restore, Remove,
ActionLogFile), `FileActions.cs` (open and real-place check), `SafetyGuard.cs`, `CleanupPage.xaml.cs` (look, review, act, restore),
`RecordedProblems.cs`, `StatusChecks.cs`, `Texts.cs` (formats), `.github/workflows/ci.yml`, `docs/ARCHITECTURE.md`, `PITFALLS.md`,
`STATUS.md`, `SECURITY.md`, `TESTING.md` (end). Greps over `src/` for: single instance, culture/format calls, `Busy`,
`SessionEnding`, timers, `C:` literals, uninstall, roll-back, folder enumeration in the holding store. CI log
(`/tmp/review/ci-log.txt`) for test counts and timings. Velopack's own documentation for what uninstall removes.
**Not checked:** nothing was run (no Windows here); every "what would happen" on a real PC is reasoning from the code and is
tagged **I** unless the code or the log proves it. Velopack internals (whether applying an update ends other Cetox processes)
were not verified. Deletion-safety logic itself (guard, handle checks) belongs to the data-safety reviewer and is only touched
where a PC condition changes its result.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| R-01 | Uninstalling Cetox deletes its only trusted list of held files and the action log; the held files stay on the other drive with no way back through Cetox | High | M | F |
| R-02 | On a completely full Windows drive Cetox cannot clean at all: the action log and the holding list are written to that same drive first | Medium | M | I |
| R-03 | "Update now" is not blocked while a batch, restore or removal runs | Medium | S | F |
| R-04 | Dates and numbers follow Windows' regional format inside English sentences (Hijri or Buddhist dates, mixed separators) | Medium | S | F |
| R-05 | User folders on a mapped network drive or a substituted drive are walked and hashed, then every file is refused with a misleading reason | Medium | S | F/I |
| R-06 | Restoring or removing a held batch cannot be stopped and the window cannot be closed meanwhile; CI: 20,000 files take 354 s | Medium | M | F |
| R-07 | Install → update → uninstall is never run automatically; "roll-back" does not exist yet | Medium | M | F |
| R-08 | No single-instance rule: two windows share settings and history with last-writer-wins; `--watch` can open a second window | Medium | S | F |
| R-09 | A moved Downloads folder is not looked at (found by name, not as Windows' known folder) | Low | S | F |
| R-10 | An error at start before the window exists leaves an invisible Cetox process | Low | S | F/I |
| R-11 | A status reader that hangs is abandoned but keeps its thread; one odd error blanks its whole group | Low | S | F |
| R-12 | Windows shutdown or sign-out during a batch meets a message box instead of a clean stop | Low | S | I |
| R-13 | Peak memory on very large drives and file sets is not measured anywhere | Low | S | F/I |
| R-14 | Free-space history is only noted at start and after a scan; a Cetox left open for days notes nothing | Low | S | F |
| R-15 | Small non-English and unusual-PC gaps: BitLocker read for "C:" only, update-title filter in English, hot-fix date parsing, PDF font | Low | S | F/I |

### R-01 Uninstall orphans the holding area (High, M)
- **Evidence (F):** Cetox's own list per held batch is `%LOCALAPPDATA%\Cetox\holding\<batch>.json`
  (`HoldingStore.cs:46-47`), "the only one Cetox trusts"; `manifest.json` next to the files is "never read" (`:17-18`). The action
  log is `%LOCALAPPDATA%\Cetox\actions.log` (`HoldingStore.cs:633-634`); history, crash log and diagnostics are in the same folder
  (`HistoryStore.cs:20`, `CrashLog.cs:14-15`, `AppState.cs:125-126`). The installer's package id is `Cetox` (`ci.yml:119`) and the
  app is installed in `%LOCALAPPDATA%\Cetox` (`docs/TESTING.md:211`). Velopack's documentation: uninstall removes the entire
  install directory, including anything the app stored inside it. The uninstall hook only removes the sign-in value
  (`Program.cs:22`). No code lists the holding folder on disk to find batches without a list (grep `GetDirectories` /
  `EnumerateDirectories` in `HoldingStore.cs`: none; `Batches()` reads the index only, `:233-234`).
- **When:** the user holds files, then uninstalls (or uninstalls and reinstalls to "repair" something).
- **Effect:** the held files stay in `X:\Cetox Holding\<account>\<batch>\files\…` and keep taking space; after a reinstall the
  Clean up page shows an empty holding area, so "Restore" (the undo Cetox promises) is gone and nothing ever lists the batch
  for removal. The files are not lost (they can be copied back by hand), but an ordinary user will not find them. The space
  history and the action log are lost too.
- **Recommendation (R):** keep Cetox's data outside the install folder (for example `%LOCALAPPDATA%\Cetox PC Data`, local not
  roaming), with a one-time move at first start of the new version; and at start look for batch folders of this account that
  have no list and say so ("held files from an earlier installation: open folder / remove"). Decide with the owner what
  uninstall should do with held files (question 1).
- **Test:** automatic: a Windows test that makes a batch, deletes the index folder, makes a new `HoldingStore` and expects the
  batch to be reported as found-without-list. Manual (test PC): hold a few files, uninstall, reinstall, open Clean up.
- Docs overlap (one line for the docs reviewer): `docs/TESTING.md:211-212` still says Cetox "keeps its one setting" and
  "writes no logs"; both are outdated.

### R-02 A full Windows drive blocks the cleaning it needs (Medium, M)
- **Evidence:** the runner acts only after the opening log line is on disk; `ActionLogFile.Append` returns false on any
  `IOException` (`HoldingStore.cs:637-655`) and the user reads "Nothing was removed: Cetox could not write its action log
  first. Is the disk full?" (`Texts.cs:1056`). The opening line lists every planned file (`ActionLog.cs:36-38`), so it is
  megabytes for a big batch. The holding list is also written under `%LOCALAPPDATA%` before a holding batch starts
  (`CleanupPage.xaml.cs:937-938`). No reserve exists (grep `reserve`, `SetLength`: none) (F).
- **When:** the Windows drive has (almost) 0 bytes free: the very case the product is for (I: how often the last megabytes
  are really gone was not measured).
- **Effect:** every way (holding area, Recycle Bin, delete) is refused; the user must free space by hand before Cetox can
  help. The behaviour is safe and it is said in words, so not High.
- **Recommendation (R):** keep a small reserve file (for example 8 MB, made when there is plenty of room) in Cetox's data
  folder; when a log write fails for lack of space, delete the reserve, retry once, and make it again after a successful
  batch. Say on the result that the reserve was used.
- **Test:** automatic: unit test with a fake log that fails until the reserve is released; a Windows test on a small
  virtual disk if the runner allows one. Manual (test PC): fill the Windows drive with one big file to 0 bytes free, clean
  the Recycle Bin or temp files with Cetox, delete the big file.

### R-03 Update during a batch (Medium, S)
- **Evidence (F):** the update banner lives in the main window and its button calls `DownloadAndRestartAsync` with no check
  of `App.State.Busy` or the action lock (`MainWindow.xaml.cs:230-244`); `Busy` is read only in `OnClosing` (`:263-271`).
  `ApplyAndRestart` ends the process (`Updater.cs:85-89`). The check at start can show the banner seconds after a batch began.
- **Effect:** Cetox restarts in the middle of a batch, restore or removal. Recovery at the next start sets it right by
  design, so no file is lost, but the user sees "Cetox stopped during a cleaning" for something Cetox did itself. A second
  window or the administrator helper may be ended too (I, not verified in Velopack).
- **Recommendation (R):** before downloading, take `ActionLock`; if it is held (this or another window), say "finish the
  cleaning first" and keep the banner. Release it only if the update is refused.
- **Test:** automatic: UI test with `--test-update` during the sandbox cleaning expects the refusal text; a unit test of the
  rule in `UpdateFlow` (a "busy" callback).

### R-04 Regional formats inside English text (Medium, S)
- **Evidence (F):** texts format with the current culture: `{time.ToLocalTime():d MMM yyyy, HH:mm}` (`Texts.cs:646, 1065,
  1087, 1088`), `{n:N0}` in about 40 texts (for example `:576-577, 1034-1038`), `{seconds:0.0}` (`:577`),
  `ToString("d", CurrentCulture)` (`SpacePage.xaml.cs:128`). Sizes use the invariant culture (`SystemFacts.cs:41-49`). No code
  sets the culture (grep `CurrentCulture =`, `DefaultThreadCurrentCulture`: only in a test). The team already met this class
  for file names (`DiagnosticLog.cs:120-122`, tested with `th-TH` and `ar-SA` in `DiagnosticLogTests.cs:80-81`).
- **When:** Windows' regional format is not English: Arabic (Saudi Arabia) uses the Hijri calendar by default, Thai the
  Buddhist year, German and French other separators (I for the exact output; the calendars are .NET defaults).
- **Effect:** log and holding lines show a Hijri date with Arabic month names inside an English sentence; "18.600 files
  (1.5 GB)" mixes two conventions in one line. Readable, but it looks broken and a pasted log is ambiguous for support.
- **Recommendation (R):** give each `TextSet` its own format culture and use it for every date and number (English text →
  one fixed English format); switch to the user's region only together with a translated language. Owner question 2.
- **Test:** automatic: a unit test that runs every text function under `de-DE`, `ar-SA`, `th-TH`, `fa-IR` and expects the
  same output as under `en-GB`.

### R-05 Mapped network and substituted drives (Medium, S)
- **Evidence:** the duplicate and big-file walks leave out only roots that start with `\\` (`CleanupMeasurer.cs:327`); user
  folders come from Windows (`CleanupProbe.cs:94-102`), so Documents redirected to a mapped drive such as `H:\` is walked and
  up to 20 GB of it is read for hashing (`:152`) (F). When acting, the real place of such a file is a `\\?\UNC\…` path and is
  refused (`FileActions.cs:309`); the result is filed as "Changed since the review, left alone" (`ActionRunner.cs:175`,
  `Texts.cs:1041`) (F). Company PCs with a network home drive are common (I).
- **Effect:** a slow look that loads the file server, a review list full of files Cetox will refuse one by one, and a reason
  that is not the true one. Nothing is deleted wrongly.
- **Recommendation (R):** leave out roots whose drive is not a fixed local disk (`DriveType.Network`, a substituted drive)
  with one line "not looked at: network folder", the same rule the holding area already uses; give the real-place refusal
  its own outcome text.
- **Test:** automatic: a Windows test that maps a drive letter to a folder with `DefineDosDevice` and expects the root to be
  left out and named. Manual: on a PC with a network home drive, run "Look" and read the time and the note.

### R-06 Restore and removal cannot be stopped (Medium, M)
- **Evidence (F):** `HoldingStore.Restore` and `Remove` take no cancellation token (`HoldingStore.cs:311, 363`); the page
  raises `Busy` for them (`CleanupPage.xaml.cs:1058-1060`) and the window refuses to close while `Busy > 0`
  (`MainWindow.xaml.cs:265-269`, text "Press Stop…" although there is no Stop here). CI log: "PERF hold 20000 files: 27.1 s;
  restore: 353.8 s" on the runner's SSD.
- **Effect:** on a slow disk a big restore runs for many minutes (I: tens of minutes on a hard disk); the user can only wait
  or end Cetox in Task Manager, which recovery then has to repair.
- **Recommendation (R):** pass a stop token into `Restore`/`Remove` (files not reached stay held and listed), show the same
  Stop button as for a batch. The 13× gap between holding and restoring is for the performance reviewer.
- **Test:** automatic: a Windows test that stops a restore after N files and expects the rest still held and restorable.

### R-07 The installer path has no automatic test; roll-back is missing (Medium, M)
- **Evidence (F):** CI packs with `vpk pack` and stops (`ci.yml:109-120`); `Cetox-win-Setup.exe` is never run, no update is
  applied, no uninstall is checked. `Updater` asks only for newer versions (`Updater.cs:66, 71`), so the "older version"
  branch (`UpdateFlow.cs:41, 52`) is reached only by the fake feed in tests. The roadmap promises "update and roll-back" for
  1.0 (`docs/design/roadmap.md:19`); grep finds no roll-back code. `STATUS.md` lists nothing about it under "Not yet in place".
- **Effect:** a broken update (hooks, the sign-in value, the data folder of R-01) would first be seen on users' PCs; a bad
  release cannot be undone from inside Cetox.
- **Recommendation (R):** a CI step on main: install the previous release silently, update it to the fresh package from a
  local folder feed (a test-only switch, gated like `--sandbox`), run `--selftest`, uninstall, and assert what is left on
  disk and in the Run key. Decide what roll-back means for 1.0 (question 3).
- **Test:** the CI step above; manual until then: the owner's update from the previous version is the only check.

### R-08 Two Cetox windows (Medium, S)
- **Evidence (F):** no mutex or instance check (grep). File work is guarded by `ActionLock` (`ActionLock.cs:14-25`), which is
  the important part. Not guarded: the history is loaded once per process and saved whole (`AppState.cs:98-102, 108-121`), so
  the window that saves last wins; settings are read-change-write (`App.xaml.cs:250-258`, `MainWindow.xaml.cs:252-259`);
  `--watch` at sign-in opens its own window even when Cetox is open (`App.xaml.cs:108-126`).
- **Effect:** a scan's "what grew" snapshot or a day's point can disappear; two windows show different holding lists until
  refreshed; an update or uninstall with a second window open is untested.
- **Recommendation (R):** one instance per account: a named mutex; a second start brings the first window to the front
  (and passes `--scan`). `--watch` with a window already open only records and ends.
- **Test:** automatic: UI test starts the exe twice and expects one window. Manual: none needed after that.

### R-09 Moved Downloads folder (Low, S)
- **Evidence (F):** `Path.Join(UserProfile, "Downloads")` (`CleanupProbe.cs:101`) and the catalog path
  `{UserProfile}\Downloads` (`CleanupCatalog.cs:122`); the guard reads Downloads the right way, by its known-folder id
  (`Protection.cs:17`).
- **Effect:** on a PC where Downloads was moved to another drive (common with a small SSD) "Old downloads", big old files and
  duplicates miss it; nothing unsafe.
- **Recommendation (R):** use `Protection.KnownFolder` for Downloads in both places (a `{Downloads}` token).
- **Test:** unit test of the token; manual: move Downloads in its Properties → Location, run "Look".

### R-10 Invisible process after a start error (Low, S)
- **Evidence:** `ShutdownMode="OnMainWindowClose"` (`App.xaml:4`); the dispatcher handler marks every error handled and
  shows a box (`App.xaml.cs:58-64`); `OnStartup` is `async void` and does unguarded work before the window exists, for
  example `DriveInfo.GetDrives()` outside the try (`WindowsProbe.cs:87`), page constructors (F). With no main window the
  process never ends after the box is closed (I).
- **Effect:** at sign-in (`--watch`) a message box with no window behind it, then a hidden `Cetox.exe` until sign-out that can
  block an update or uninstall. Rare.
- **Recommendation (R):** in the handler, when no main window is shown yet, write the crash record and `Shutdown(2)`; in
  `--watch` mode never show a box.
- **Test:** automatic: a test-only switch (gated by `CETOX_UI_TEST`) that throws during start; the test expects the process
  to end with code 2 within seconds.

### R-11 Hung or odd status readers (Low, S)
- **Evidence (F):** `Limited` returns "not known" after 20 s but the reader's task keeps running (`StatusProbe.cs:32-39`);
  every "Refresh" starts five new ones (`:21-30`). The security group is one reader (`:44`), so an unexpected exception type
  in one part (the COM calls catch a fixed list, `:89, 167`) makes TPM, Secure Boot, BitLocker, antivirus and firewall all
  "not known" (caught at `:38`).
- **Effect:** on a PC with a broken WMI or a blocked Windows Update service, each refresh parks more threads (slow leak with
  the app open for long); one failing part hides four good ones.
- **Recommendation (R):** remember a reader that is still running and do not start it again; wrap each part of a group in
  its own "not known".
- **Test:** unit test with a reader that never returns (two refreshes → one running) and a part that throws.

### R-12 Shutdown or sign-out during a batch (Low, S)
- **Evidence:** no `SessionEnding` handler (grep); `OnClosing` cancels and shows a modal box while `Busy > 0`
  (`MainWindow.xaml.cs:263-271`) (F). At session end WPF closes the window anyway; the box then holds up the shutdown screen
  until Windows ends Cetox (I).
- **Effect:** the batch is cut wherever it is; recovery repairs it at the next start (by design). A clean stop at a file
  boundary would avoid the recovery path altogether.
- **Recommendation (R):** on `SessionEnding`: press Stop for the running work, give Windows a reason text
  (`ShutdownBlockReasonCreate`), no message box.
- **Test:** manual (test PC): start a large holding batch, sign out, sign in, read the Clean up page and the action log.

### R-13 Memory on very large drives (Low, S)
- **Evidence:** every folder keeps its name and full path and is listed twice (`SpaceScanner.cs:10-18, 105`); the duplicate
  search keeps every file path of the user folders in several collections (`CleanupMeasurer.cs:167-170, 217-238`) (F). CI
  measures time only: 1,236,860 files in 215,789 folders in 325.9 s (log); no peak memory anywhere. Estimate: 0.3–0.5 KB per
  folder, so a drive with 1 million folders needs 300–500 MB; 2 million files under Documents about 1 GB in the duplicate
  search (I). An out-of-memory error is caught and shown (`SpacePage.xaml.cs:86-89`, `CleanupPage.xaml.cs:220-223`) (F).
- **Recommendation (R):** print peak working set in the real-drive CI step and fail above a limit; keep paths relative to
  the parent in `SpaceNode`.
- **Test:** the CI line; manual: the owner scans his largest drive with Task Manager open.

### R-14 Long uptime (Low, S)
- **Evidence (F):** `RecordDrives` runs at start and after a scan only (`App.xaml.cs:112, 123`, `AppState.cs:119`); no timer
  in the app (grep). Points dated in the future (wrong PC clock once) are never pruned (`SpaceHistory.cs:54`).
- **Effect:** gaps in the 30-day chart for users who leave Cetox open; a stray future point distorts "dropped in 7 days".
- **Recommendation (R):** note the drives when the Overview is shown on a new day; drop points later than today.
- **Test:** unit tests on `SpaceHistory` with a clock.

### R-15 Small non-English and unusual-PC gaps (Low, S)
- BitLocker is read for `"C:"` (`StatusProbe.cs:44`) while the rest of the code works out the Windows drive
  (`App.xaml.cs:114`) (F): wrong or "not known" where Windows is not on C:.
- Definition updates are filtered by English title words plus one KB number (`StatusChecks.cs:269-274`) (F); on a localised
  Windows a Defender platform update can count as "last update installed" and hide months without a real update (I).
- The hot-fix fallback parses `InstalledOn` with the invariant culture (`StatusProbe.cs:172-173`) (F); a day-first string is
  read month-first or dropped (I).
- The PDF report uses Segoe UI only (`PdfReport.cs:188`) (F); file names in Chinese, Japanese or Korean would print as
  boxes (I).
- **Recommendation (R):** Windows drive for BitLocker; filter by KB numbers of the Defender updates; `TryParseExact` with the
  known forms; a font fallback or a note. **Test:** unit tests for the title filter and the date; one Windows test that
  holds, restores and reports a file with a non-Latin name.

## 3. Conditions asked for: what the code does today and how to test it

| Condition | Today (file:line) | Result | Test |
| --- | --- | --- | --- |
| Windows 10, older Windows 11 | target `net10.0-windows10.0.17763.0`, manifest lists Windows 10/11 (`app.manifest:14`); caption colour only from build 22000 (`Glass.cs:88-98`); classic delete call as fall-back (ARCHITECTURE "File operations"); fonts fall back to Segoe UI (`Tokens.xaml:6-8`) | Looks right (I); never run on Windows 10 in CI (`windows-latest` only) | Manual: one install and the 5-step checklist on a Windows 10 22H2 PC before 1.0 |
| Standard account | helper runs as the administrator who typed the password; pipe owner checked; leftovers refused for another account's bin (`AdminHelper.cs:33-52, 105-109`); `CanElevate` (`:198-204`) | Designed for; tested on the test PC only (`STATUS.md` "Not yet in place") | Keep the manual step; CI cannot do Windows' prompt for another account |
| Company PC: policies | policy wins for firewall (`StatusProbe.cs:119-122`), "no Recycle Bin" policy read (`RecycleBin.cs:74-83`), Run-key refusal reported (`SignInCheck.Set`, `HistoryStore.cs:101-113`) | Good | Windows tests exist for parts; manual on one managed PC |
| Antivirus, Controlled Folder Access, Smart App Control | unsigned, per-user install in `%LOCALAPPDATA%` (`SECURITY.md:26`); a refused delete becomes "Windows refused" per file | Blocked installs are outside the code's reach (question 4); refused files are reported, not forced (I) | Manual: switch Controlled Folder Access on, clean a duplicate in Documents, expect "Windows refused" and no crash |
| OneDrive Known Folder Move, redirected folders | guard reads known folders from Windows (`Protection.cs:54-59`), OneDrive roots protected (`:39`), cloud-only files skipped (`CleanupMeasurer.cs:120`, `SpaceScanner.cs:145`) | Good for OneDrive; R-05 for network redirection, R-09 for Downloads | See R-05, R-09 |
| Roaming profile | settings roam (`AppSettings.cs:41`), history is local on purpose (`HistoryStore.cs:19-20`) | Good | none needed |
| Non-English Windows, non-ASCII names | paths are never matched by display name; logs UTF-8; masks use Unicode letter classes (`DiagnosticLog.cs:160-162`) | R-04, R-15 | See R-04, R-15 |
| Several drives, removable, network | only fixed ready drives listed (`WindowsProbe.cs:87-98`); holding only on fixed non-USB NTFS (`Protection.cs:63-81`); a batch is found again after a letter change (`HoldingStore.cs:231-232`) | Good; R-05 | Windows tests exist for the holding rules |
| Millions of files, slow disk | explicit stack, Stop honoured per folder (`SpaceScanner.cs:102-112`), 20 GB hash limit (`CleanupMeasurer.cs:152`) | Works; R-13 (memory), R-06 (restore) | CI real-drive scan exists; add memory |
| Low memory | out-of-memory caught on the Space and Clean up pages | Message, no crash (I) | Manual only |
| Full disk (L-04) | settings and history: temp file then rename, false on failure (`AppSettings.cs:69-99`, `HistoryStore.cs:47-67`); diagnostic and crash logs swallow (`DiagnosticLog.cs:47-66`, `CrashLog.cs:25-41`) | Survives; R-02 | See R-02 |
| Sleep, hibernate, power loss | log line first, per-file outcomes, `Reconcile` at start under the lock (`App.xaml.cs:145-158`) | Good by design (data-safety reviewer owns the detail) | Windows tests for `Reconcile` exist; manual pull-the-plug once on the test PC |
| Two Cetox windows | `ActionLock` for file work only | R-08, R-03 | See R-08 |
| Closed during a scan or batch | scan: process ends, nothing written; batch: close refused (`MainWindow.xaml.cs:263-271`) | Good; R-06, R-12 | UI test for the refusal would be cheap |
| High DPI, 150 % | `PerMonitorV2` (`app.manifest:19`), window clamped to the work area (`MainWindow.xaml.cs:22-26`), title icon at the window's DPI | Looks right (I); UI tests run at 100 % on 1024×768 only | Manual: 150 % and a second monitor at another scale; screenshots of each page |
| Long uptime | no timers, pages reload on demand | R-11, R-14 | See there |
| `--watch` at sign-in | records, opens only when the Windows drive is below the level (`App.xaml.cs:108-120`); the value is repaired when the exe moved (`:108`) and removed on uninstall (`Program.cs:22`) | Good; R-08, R-10 | Windows test for `SignInCheck` exists; add the R-10 test |
| Update, roll-back | only on a click, checked download (`Updater.cs:12-17`) | R-03, R-07 | See R-07 |
| First run, uninstall, reinstall | first-run question (`MainWindow.xaml.cs:129-133`); settings in Roaming survive uninstall | R-01 | See R-01 |
| Event log and WMI that time out or throw | 15 s WMI option, 20 s per reader, missing logs skipped (`StatusProbe.cs:18, 288-304, 367`) | Good; R-11 | Unit test with slow fakes |

## 4. What works well — keep it
- Every probe answers "not known" instead of failing, with a time limit per reader; the status page cannot hang the window.
- Settings and history: temp file, flush, rename, "read failed → never save over it", broken file set aside.
- File work is serialised across windows by a lock file that Windows releases however Cetox ends, and recovery runs under it.
- Windows facts are read where Windows keeps them (known-folder ids, registry views, volume ids), not by English folder names.
- Standard-account elevation was thought through (other account's Recycle Bin, pipe owner) instead of assumed away.
- Crash record plus "closed unexpectedly" banner, and a diagnostic log that never throws and is masked before it leaves the PC.
- Per-monitor DPI awareness, a window that never opens larger than the screen, Windows' own title bar kept.
- A real-drive scan (1.2 million files) in CI on main, not only generated data.

## 5. Product questions for the owner
1. **What should uninstall do with held files?** (a) (recommended) Keep them and Cetox's lists outside the install folder, so
   a reinstall shows them again; the uninstall page of the user guide says where they are. Cost: a one-time move of the data
   folder. (b) Leave as is and document the folder. Cost: none; the undo promise ends at uninstall.
2. **Dates and numbers while the app is English only:** (a) (recommended) one fixed English format everywhere, regional
   formats arrive with each translation. (b) Follow Windows' region now. Cost: mixed-language lines on some PCs.
3. **What does "roll-back" mean for 1.0?** (a) (recommended) "Install the previous version" on About, offered only after an
   update, with its own confirmation (the code path for an older offer exists). (b) A documented manual step: download the
   older installer. Cost: none, weaker promise.
4. **Company PCs that block unsigned programs from the user folder:** (a) (recommended) accept for the colleagues round and
   list it as a known limit with the portable zip as the fall-back to try. (b) Revisit code signing before sharing wider
   (depends on the licence decision D-049).

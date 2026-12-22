Model: Opus 5.6 (claude-opus-5-6)

# Reliability on real Windows PCs: Cetox PC 0.11.0 (commit d44ab63)

**What I looked at.** All of `src/Cetox.Windows`, the window shell and the Clean up, Space, Overview, Status, Startup,
Windows and About pages, and the Core parts they rest on (scanner, measurer, plan, runner, log, holding list, history,
status rules, updates). I read `ci.yml`, the CI log and the review notes up to 0.11. I read the public source of
Velopack at the tag the app uses (1.2.161: uninstall, install, apply and start-up code). I ran small checks against a
copy of `Cetox.Core` for R-02, R-03, R-13 and R-14. **Not checked:** nothing ran on Windows. Every statement about how
Windows itself reacts is marked **I** and has a test. I opened no 2026-12-21 review.

## Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| R-01 | Uninstalling, or running Setup again, erases the lists of held files, the log and the history | High | M | F |
| R-02 | A status source that times out or is refused is shown as "Fine" | High | S | F |
| R-03 | A very large holding batch saves a list Cetox then refuses to read: Undo is gone | High | S | F |
| R-04 | "Update and restart" ends Cetox in the middle of a batch, in every window | Medium | S | F |
| R-05 | On a completely full C: Cetox can remove nothing | Medium | M | F/I |
| R-06 | Windows' prompt blocked by policy or antivirus: unexpected-error box, page stuck | Medium | S | F/I |
| R-07 | Restore and "Remove for good" cannot be stopped, and restore is slow | Medium | M | F |
| R-08 | Shutdown and sleep are not handled during work | Medium | M | F/I |
| R-09 | A Downloads folder moved to another drive is not found | Medium | S | F |
| R-10 | Dead network paths can freeze the window or a review | Medium | S | F/I |
| R-11 | There is no roll-back, although 1.0 promises one | Medium | M | F |
| R-12 | The real-PC conditions have no test, automatic or listed | Medium | M | F |
| R-13 | A log line cut by a power cut also spoils the next line | Low | S | F |
| R-14 | Recovery records files on an unplugged drive as "removed" | Low | S | F |
| R-15 | An error before the window opens leaves an invisible Cetox running | Low | S | I |
| R-16 | Sign-in check: wrong tick, repointed by a portable copy; two windows overwrite history | Low | S | F |
| R-17 | "Last update installed" can look too fresh | Low | S | F/I |
| R-18 | Smaller gaps (four) | Low | S | F/I |

## Details

### R-01 Uninstalling, or running Setup again, erases the lists of held files (High)
- **F** The package id is `Cetox` (`ci.yml:119`), so Velopack installs into `%LOCALAPPDATA%\Cetox`. Cetox keeps its own data
  in that same folder: holding lists (`HoldingStore.cs:46`), `actions.log` (`:634`), history (`HistoryStore.cs:20`),
  crash log and diagnostics.
- **F** Velopack's uninstall empties the whole install folder (`uninstall.rs`: `remove_dir_contents(&root_path)`). Cetox's
  uninstall hook only removes the sign-in check (`Program.cs:22`).
- **F** Running `Setup.exe` over an existing install, once the user accepts Velopack's repair question, renames that folder,
  installs fresh and then deletes the renamed one (`install.rs`). A normal in-app update replaces only the `current`
  sub-folder, so it is safe.
- **F** The lists are "the only one Cetox trusts"; the `manifest.json` beside the held files is never read
  (`HoldingStore.cs:16-18`).
- **Effect:** a colleague downloads the newest Setup and runs it, or reinstalls to fix a problem. The Holding area then says
  "Nothing is in the holding area" while gigabytes of their files still sit in `X:\Cetox Holding`. Restore and expiry no
  longer work. The files are not deleted, but a user will think they are. A profile whose local part is wiped at sign-out
  (some company PCs) gives the same result (**I**). The 0.5 review accepted this loss only for "after reinstalling Windows".
- **R** (1) Move Cetox's data to its own folder, for example `%LOCALAPPDATA%\Cetox PC Data`, with a one-time move at first
  start, and add it to the protected folders (`Protection.cs:46`). (2) When a holding folder has no list, show "Found held files
  from an earlier Cetox" and offer "Show folder", or a checked re-adoption. (3) Say in the uninstall notes and user guide
  that held files stay.
- **Test:** hold a batch; run the same Setup again; open Clean up. Repeat with uninstall and install.

### R-02 A status source that times out or is refused is shown as "Fine" (High)
- **F** Each reader has 20 seconds, then its "unknown" value is used. For event logs and devices that value is an **empty
  list** (`StatusProbe.cs:25,27`). A failed WMI query (`:370-373`) or a log that cannot be read (`:301`) also gives an empty list.
- **F** An empty list means healthy: devices → `CheckState.Fine`, "No device reports a problem" (`StatusChecks.cs:126-127`);
  events → a "Fine" row, "Windows recorded none of the problems Cetox looks for" (`StatusPage.xaml.cs:94-95`).
- **F** Reproduced in Core with all facts unknown: twelve lines come out, ten "Unknown" and the Devices line "Fine".
- **F** The five event entries are all or nothing: a timeout throws away logs already read. Nothing is written to the
  diagnostic log for a timeout.
- **When:** slow disk, large event logs, damaged WMI, a security product that blocks WMI. These are the PCs Cetox is for.
- **Effect:** a PC with blue screens can get a green "none". For an honest tool this is the worst kind of error.
- **R** Return "not read" separately from "none" (nullable list, or a flag per log). Show "Cetox could not read this" and keep
  what was read before the limit. Log each timeout. Add Core tests for both lines.
- **Test:** stop the "Windows Management Instrumentation" service, or set `ReaderLimit` to 1 ms in a test build.

### R-03 A very large holding batch saves a list Cetox then refuses to read (High, rare)
- **F** `HoldingManifest.MaxBytes` is 64 MiB (`Holding.cs:28`). It is enforced on reading (`HoldingStore.cs:255`,
  `Holding.cs:72`), never on writing: `Begin` checks only `Problem()` (`:212`) and `Finish` writes whatever it has.
- **F** Measured with the real classes: 140,000 files with a typical browser-cache path give 61.0 MiB (readable); 150,000 were
  over the limit and **not read back**. Non-Latin letters are written as six-character codes, so a folder with Arabic names passes
  60,000 files (60.1 MiB) and fails at 80,000 (80.2 MiB).
- **Effect:** the files move, the result card says they are held, then the batch is missing from the list and Undo says it cannot find it.
  The files stay on the disk without any way back inside Cetox.
- **R** Refuse in `Begin` when the list would be too large, before the first file moves, or better split it into several batches.
  Write compact JSON with plain letters. Add one test at the limit.
- **Test:** hold 150,000 small generated files, then look for the batch.

### R-04 "Update and restart" ends Cetox in the middle of a batch (Medium)
- **F** Closing the window is blocked while files are worked on (`MainWindow.xaml.cs:263-270`), but the update button does not check
  `App.State.Busy` or take the action lock (`:230-246`, `Updater.cs:48-58`). The banner stays clickable during a batch.
- **F** Velopack then calls `Process.Exit(0)`, and its updater kills every process running from the install folder. So a
  **second Cetox window** in a batch is killed too, although `ActionLock` protects it from everything else.
- **Effect:** recovery at the next start sorts out held files, but the user gets no result card. During an administrator batch the
  window that writes the log is gone.
- **F** Also: pressing the button hides the banner at once and nothing is shown while about 73 MB download (`:232`; size from the CI log).
- **F** Velopack's auto-apply at start is left on (`Program.cs:21-23`; its default is true). A downloaded update that could not be applied is installed
  at the next start, even at `--watch` sign-in.
- **R** Take `ActionLock` before downloading and hold it until exit; if it is taken, say "Cetox is working on files". Show "Downloading…". Call
  `SetAutoApplyOnStartup(false)`, or say in `SECURITY.md` that an approved update may finish at the next start.
- **Test:** start a 20,000-file batch in window A and press Update in A; repeat with Update in window B.

### R-05 On a completely full C: Cetox can remove nothing (Medium)
- **F** Every removal first writes a log line with the whole file list to `%LOCALAPPDATA%` (`ActionRunner.cs:75`); if it fails, nothing is
  touched. The line is 2.46 MB for 20,000 files and 12.3 MB for 100,000 (measured). A holding batch also needs its list on C:.
- **Effect (I):** with 0 bytes free the user reads "could not write its action log first. Is the disk full?" and has no next step.
  Refusing is right for safety, but a full disk is the main reason to open Cetox.
- **R** Keep a reserve file (for example 32 MB) that Cetox frees when the log cannot be written, then tries once more. Until then, let the message say what
  to do: untick places, or empty the Recycle Bin in Windows first.
- **Test:** a small virtual disk holding a test profile, filled to 0 bytes.

### R-06 Windows' prompt blocked by policy or antivirus (Medium)
- **F** Starting the helper handles only error 1223, "the user said no" (`AdminHelper.cs:372`). Other start errors are thrown on.
- **F** In `ReviewAdmin` the call has no `try` (`CleanupPage.xaml.cs:538`), and `OnReview` awaits it outside its own (`:352`). The page stays on
  "listing" behind the general error box. `StartupPage.Change` has only a `finally` (`:118-131`), so the result of this user's entries, already
  changed, is not shown either. The batch itself is covered (`:999`).
- **When (I):** company PCs that deny elevation for standard users, AppLocker, or antivirus that blocks the start.
- **R** Turn every `Win32Exception` in `Session` into a returned problem text, and offer the existing note for IT, as for "No".
- **Test:** set the policy "Automatically deny elevation requests" for standard users, then review Windows temporary files.

### R-07 Restore and "Remove for good" cannot be stopped, and restore is slow (Medium)
- **F** `Restore` and `Remove` take no stop signal (`HoldingStore.cs:311,363`) and no Stop button is shown for them. The window refuses to close and
  says "Press **Stop**, wait for the result" (`Texts.cs:1060`).
- **F** CI measured 27.1 s to hold 20,000 files and **353.8 s to restore them**, about 13 times slower. The runner's C: disk is known to be
  slow, so the ratio on a real PC may differ (**I**).
- **Effect:** a large restore on a hard disk could take very long; the user's only way out is Task Manager.
- **R** Pass a stop signal and check it between files (files not reached simply stay held). Measure where restore spends its time;
  the per-file flush on C: is the first suspect (**I**).
- **Test:** restore 20,000 files on a hard disk and try to stop or close.

### R-08 Shutdown and sleep are not handled during work (Medium)
- **F** No code reacts to session end, asks Windows to wait or keeps the PC awake (no match in `src` for `SessionEnding`,
  `ShutdownBlock` or `SetThreadExecutionState`).
- **I** At sign-out, WPF closes the window and `OnClosing` opens a message box (`MainWindow.xaml.cs:268`). That box waits for a click while
  Windows wants to end the session, so the user sees "this app is preventing shutdown" with no reason, or Cetox is ended mid-file.
- **I** On battery the PC can go to sleep in a long look, hash or holding batch. The work should continue after waking; it only takes longer.
- **R** On session end press Stop by itself, show no box, and give Windows a reason text while the current file finishes. Keep the PC awake
  only while a batch or restore runs.
- **Test:** sign out in a large batch; sleep and wake in a holding batch and compare the result card.

### R-09 A Downloads folder moved to another drive is not found (Medium)
- **F** `UserFolders()` and the catalog use `{UserProfile}\Downloads` (`CleanupProbe.cs:101`, `CleanupCatalog.cs:122`). The safety list
  asks Windows for the real place (`Protection.cs:17`), so the two disagree. The other user folders are read correctly.
- **Effect:** people with a small C: often move Downloads to D:. Old downloads, big old files and duplicates then miss it without saying so.
- **R** Use the same known-folder call in both places.
- **Test:** Downloads → Properties → Location → D:, then Look.

### R-10 Dead network paths can freeze the window or a review (Medium)
- **F** `Protection.Drives` asks **every** drive `IsReady` before looking at its type (`Protection.cs:71-72`). `WindowsProbe.ReadDrives`
  does it in the right order (`:91`).
- **F** The Overview's constructor and the Startup page read the startup list on the window's own thread (`OverviewPage.xaml.cs:87`,
  `StartupPage.xaml.cs:64`). For each entry that means `File.Exists` and version info, also for `\\server\…` programs.
- **I** With the VPN off, each unreachable path can take many seconds: a white window at start, or a review stuck on "listing".
- **F** Duplicates skip `\\server` folders (`CleanupMeasurer.cs:327`), but a folder redirected through a **mapped letter** passes, and up to 20 GB
  could be read over the network.
- **R** Check the drive type first; read the startup list in the background; skip version info for network paths; skip network drive letters.
- **Test:** map a drive and add a Run entry on a server, disconnect, start Cetox.

### R-11 There is no roll-back (Medium)
- **F** The roadmap promises "update and roll-back" for 1.0 (`roadmap.md:19`). The updater asks only for newer versions (`Updater.cs:66-71`); the
  "older version" question exists but this code never switches on the option that would offer one.
- **F** The manual way, running an older Setup, hits R-01. A history file in a newer format is set aside, not converted (`HistoryStore.cs:33-34`).
- **R** For 1.0, fix R-01 first, then document "install the older Setup" as the roll-back and test it once per release.

### R-12 The real-PC conditions have no test, automatic or listed (Medium)
- **F** CI is one Windows Server 2025 machine with an administrator account. No test file or folder uses a non-Latin name, and no test sets 125 % or 150 %
  scaling. The 0.5 review already listed a full disk, a power cut, Windows 10 and 150 % as not automated; they still are.
- **R** Automatic and cheap: run the file tests in a folder with Arabic, German and emoji names; run Core tests under `de-DE`, `ar-SA` and `th-TH` (one log
  test does this already); test the unknown-status lines. By hand before 1.0: one Windows 10 PC, one company laptop, one standard account
  with a non-Latin name, 150 % on a 1366 × 768 screen.

### R-13 A cut log line also spoils the next one (Low)
- **F** `Append` never checks whether the file ends with a line break (`HoldingStore.cs:645-648`). Reproduced: a cut "started" line followed by a
  complete one gives 0 unfinished batches instead of 1. The existing test has the cut line on a line of its own.
- **Effect:** a crash in that next batch is not reported at start. For holding batches the separate list still catches it.
- **R** Write a line break first when the last byte is not one.

### R-14 Recovery records files on an unplugged drive as "removed" (Low)
- **F** Recovery treats "file not there" as done (`ActionLog.cs:148-152`). The check that the drive can be reached exists only for the holding drive
  (`HoldingStore.cs:467-472`). Reproduced: result "Done / removed before Cetox stopped" for every file.
- **R** If the drive of the original is missing, leave the batch open for the next start, as for the holding drive.

### R-15 An error before the window opens leaves an invisible Cetox (Low)
- **F** The error handler marks every error as handled (`App.xaml.cs:60`), and the app ends only when its main window closes (`App.xaml`).
- **I** An unexpected error between start and `main.Show()` (`:66-127`) shows a box and then leaves a process without a window, possibly at every
  sign-in with `--watch`. I found no certain trigger.
- **R** If no window exists yet, end with an exit code after the message.

### R-16 Sign-in check and two windows (Low)
- **F** About shows the check as on when the Run value exists (`HistoryStore.cs:85`), even if it was turned off in Task Manager or on Cetox's own Startup page.
- **F** Any started copy points the check at itself (`App.xaml.cs:108`): a portable copy opened once from a USB stick takes it over, and it stops working when
  the stick is gone.
- **F** History is loaded once per window and saved whole (`AppState.cs:102,111-120`), so the last window to save drops what the other one added.
  A window left open for days adds no daily point unless a scan runs.
- **R** Read Windows' on/off value too; repair only if the old target is missing; load the history again before saving.

### R-17 "Last update installed" can look too fresh (Low)
- **F** Antivirus platform updates are left out by English title only (`StatusChecks.cs:269-274`); definitions also by KB number.
- **I** On a German or French Windows the platform update (KB4052623) then counts as a Windows update, and so may Store app updates in any language.
  Months of failed updates could be hidden.
- **R** Add the KB number, and leave out Store titles with the pattern already used for failed updates (`RecordedProblems.cs:98`).

### R-18 Smaller gaps (Low)
- **F** BitLocker is always read for `C:` (`StatusProbe.cs:44`), also when Windows is on another drive.
- **F** Windows 10 before 20H2 has no `DisplayVersion`, so its support shows as "unknown" instead of ended (`StatusChecks.cs:178`). 26H2 is not in the table and also shows as unknown.
- **I** An external Thunderbolt disk is not "USB" (`Protection.cs:93`), so it can be pre-selected for holding and then leave with its owner.
- **F/I** The Recycle Bin call gets the plain path (`RecycleBin.cs:26`). Paths over 260 characters should fail there with a bare code; they are reported, not lost.

## Condition by condition

| Condition | Today | How to test |
| --- | --- | --- |
| Windows 10, older 11 | Target is build 17763; older delete call and default title bar as fallbacks; old versions "unknown" (R-18) | Windows 10 22H2 virtual machine, 0.10 and 0.11 checklists |
| Standard account | Windows' prompt with another account's password; leftovers refused with a reason | On the owner's list already |
| Company policy, antivirus | "No Recycle Bin" policy and locked tips respected; blocked prompt R-06 | Policies on a test machine |
| OneDrive folder move | Documents in OneDrive protected, online-only files never opened | Turn on folder backup, Look, Review |
| Redirected folders, roaming | `\\server` folders skipped; history local; R-01, R-10 | Redirect Documents to a share |
| Non-English Windows | Folders found by Windows' own ids; ids and log dates culture-free; Windows' reasons appear in its language inside English text; R-17 | German and Arabic Windows |
| Non-Latin names | Unicode calls everywhere; list size R-03; no test (R-12) | Account with an Arabic name |
| Several, removable, network drives | Only fixed drives listed; new drive letter of a batch found again; R-09, R-10, R-14 | Swap letters, unplug in recovery |
| Very large or slow disk | CI: 1.24 million files in 326 s; Stop works between folders | Hard disk with 3 million files |
| Low memory | A failed scan ends with a message; the folder tree and duplicate list stay in memory | 4 GB virtual machine |
| Full disk | Settings and lists written safely; R-05, R-13 | Small virtual disk |
| Sleep, shutdown, power cut | Copy checked and written through before the original goes; R-08, R-13 | Cut power of a virtual machine in a batch |
| Two windows | One works on files at a time; R-04, R-16 | Two windows, one batch |
| Closed in a scan or batch | Scan simply ends; batch blocks closing; R-07 | Close during each |
| High DPI | Per-monitor setting; window never larger than the free area | 150 % on 1366 × 768, move between screens |
| Long uptime | Shown, with advice after 7 days; history gap R-16 | Leave open for 3 days |
| `--watch` | Opens only for the Windows drive below the level; R-04, R-16 | Sign in above and below the level |
| Update, roll-back | Never without a click at check; R-04, R-11 | Update in a batch; install older Setup |
| Reinstall, uninstall | Settings in `%APPDATA%` and held files stay; lists, log, history go (R-01) | Setup twice; uninstall and install |
| Event log, WMI trouble | 20 s limit, page never hangs; R-02 | Stop the WMI service |

## What works well: keep it
- **Crash-safe moving:** copy, flush, compare, written-through rename, and only then the original goes, through the same open handle.
- **Recovery waits** when the holding drive cannot be reached instead of guessing.
- **Settings and history** are written atomically; an unreadable file is never overwritten with an empty one.
- **Every status source has its own limit**, so one broken service cannot hang the page. Only the wording is wrong (R-02).
- **Cloud-only files are never opened**, and links are not followed.
- **A held batch is found again** when its drive letter changes.
- **Culture-free ids and log dates**, with a test for other calendars.
- **In-app updates touch only the program folder**, so lists and log survive them.

## Product questions for the owner
1. **Held files when Cetox is uninstalled?** A (recommended): they stay, Cetox's lists live in a separate folder that also stays, and a new install finds
   them again; cost: a small data folder remains. B: the uninstaller asks first; cost: more work, and a slow restore inside an uninstall.
2. **What does "roll-back" mean for 1.0?** A (recommended): a documented older Setup, tested once per release; cost: a manual step for the user. B: a button in Cetox;
   cost: about one version of work.
3. **Keep the PC awake during a batch or restore?** A (recommended): yes, only while files are being moved. B: no; the work pauses when the PC sleeps.

## For other reviewers
- Data safety: R-01, R-03, R-13 and R-14 touch the holding area and log. Also, OneDrive is protected from environment variables only
  (`Protection.cs:39`), while the Look reads every account from the registry (`CleanupProbe.cs:137`): a second work account may be unprotected.
- Documentation: `TESTING.md:211-212` still says Cetox "writes no logs" and keeps "one setting".

# Cetox 0.1 cold code review (branch v0.1, commit 1b7fae8)

Scope: src/, tests/, .github/workflows/ci.yml, tools/*.mjs. Read only; nothing built (WPF cannot build here).
Worst first. "Inference" means I reasoned it out but did not run it on Windows.

## Data safety (point 1): no finding
The app writes in only four places: settings (`AppSettings.cs:56,61`), the self-test's own GUID folder, which it deletes
afterwards (`SelfTest.cs:64-81`), CLI output files at paths the caller gives (`App.xaml.cs:36,41`) and Velopack's own
install/update folders. Nothing deletes or changes user data. The scanner only lists folders (`SpaceScanner.cs:173-185`).

## Findings

1. HIGH: Every reparse point counts as a link. OneDrive and compressed system files show up as 0 bytes.
   `SpaceScanner.cs:179` sets IsLink when there is any ReparsePoint attribute. `:131` then does not walk into such folders, and
   `:133-138` counts such files with no size. The cloud-only branch at `:139` never runs for them, because `:133` is checked first.
   OneDrive Files On-Demand folders and files are cloud-filter reparse points, so the whole OneDrive tree shows as
   "link not followed" with 0 bytes, including files that are stored locally. CompactOS/WOF-compressed system files and
   dedup files are reparse points too. Inference: please confirm on the test PC's OneDrive folder.
   Fix: read the reparse tag (FindFirstFileEx dwReserved0 or GetFileInformationByHandleEx). Treat only
   IO_REPARSE_TAG_MOUNT_POINT and IO_REPARSE_TAG_SYMLINK as links. Count all other reparse files by size, cloud-only or not.
   Add a test that uses a WOF/compressed file or a mock entry.

2. MEDIUM: No global exception handler, and fire-and-forget tasks fail without a message.
   `grep DispatcherUnhandled|UnhandledException|UnobservedTask src` finds nothing. These paths are not covered:
   - `SpacePage.xaml.cs:44,55` `_ = ScanAsync(..)`. `:77` catches only IO/UA/Arg exceptions. `NotSupportedException` from
     `Path.GetFullPath` (`SpaceScanner.cs:84`, for example a path with ':') or OutOfMemory on a huge drive is lost. The status
     line then stays on "scanning" for good.
   - `RunningPage.xaml.cs:34,37` `_ = MeasureAsync()` has no catch at all (`:44-58`). Any error leaves "Measuring…" on screen,
     which breaks the "never fail silently" rule.
   - `SpacePage.xaml.cs:122` `Process.Start` throws Win32Exception (Explorer failure, very long path). It sits in a click
     handler, so the app crashes.
   - `AppSettings.cs:39-40` catches only IOException when it renames a broken file. UnauthorizedAccessException (read-only
     file, AV lock) escapes from `Load()`, which is called in the AboutPage constructor (`AboutPage.xaml.cs:22`) and in
     `MainWindow.xaml.cs:49` (async void Loaded). The window crashes at start.
   - `App.xaml.cs:45`: in CLI mode only IO/UA/Arg are caught. Any other exception in async void OnStartup crashes without
     exit code 2.
   Fix: add DispatcherUnhandledException + TaskScheduler.UnobservedTaskException handlers that show a message and keep the
   window open. Give each `_ =` task a try/catch that writes to the status line. Widen the catches at `AppSettings.cs:40` and
   `SpacePage.xaml.cs:122`.

3. MEDIUM: Report privacy. Masking covers only the exact %USERPROFILE% prefix.
   `PathPrivacy.cs:9-17` and `HealthReport.cs:62,65` print the top-10 folder paths and file paths of the biggest files.
   These leak through:
   (a) The employer: OneDrive for Business folders are named "OneDrive - <Company>" and stay visible after the
       %USERPROFILE% prefix.
   (b) Personal file names in "Biggest files" (for example "Passport_<name>.pdf", "<name> wedding.mp4").
   (c) Other user profiles (C:\Users\<other>), profiles on another drive, 8.3 short paths (C:\Users\JOHNSM~1), and the
       domain suffix in the profile name.
   The privacy test `CoreTests.cs:137-142` passes null for the scan, startup and running data, so it checks almost nothing.
   Fix: also mask `C:\Users\<any>` → `%USERS%\…` and rename "OneDrive - X" to "OneDrive (work)". Consider showing only the
   file type and size for the biggest files, or mask file names in the report (P-001: let the user choose). Test with a filled-in scan.

4. MEDIUM: CI token is too broad and a release can end half-published.
   `ci.yml:14-15` gives `contents: write` to every job and event, including pull_request runs from branches in the repository. Third-party code
   runs with it: `dotnet tool install vpk` at `:94`, and NuGet restore. The actions are pinned by tag, not by SHA (`:34,41`).
   `ci.yml:17-19` `cancel-in-progress: true` also applies to main. A push during `vpk upload` (`:106`) cancels the run halfway.
   The rerun then sees that the release exists (`:105`) and skips it, so a release with missing assets stays live and is
   the update feed.
   Fix: `permissions: contents: read` at the top and write only for a separate release job. Set
   `cancel-in-progress: ${{ github.ref != 'refs/heads/main' }}`. Check that the release has all expected assets, not just that it exists.

5. MEDIUM: Antivirus heuristic: Cetox opens every process for memory reading.
   `ProcessProbe.cs:58` `p.MainModule` calls EnumProcessModules, which needs PROCESS_VM_READ on every running process,
   antivirus and EDR services included. A "health tool" that tries to read other processes' memory is a classic
   behaviour-detection trigger (L-01). It also runs the first sample on the UI thread (`ProcessProbe.cs:17`, before the first await).
   Fix: get the image path with QueryFullProcessImageName (PROCESS_QUERY_LIMITED_INFORMATION). Wrap the whole
   MeasureAsync in Task.Run.

6. MEDIUM: Overlapping scans leave the wrong UI state and Stop stays disabled.
   `SpacePage.xaml.cs:63-85`: starting a scan while one is running (Overview "Scan C:", `MainWindow.xaml.cs:33-37`, or
   "Choose folder") cancels the old one. The old task then shows its partial result (`:74-75`). Its `finally` (`:83-84`)
   turns Scan back on and Stop off while the new scan is still running, so a 7-minute C:\ scan cannot be stopped. The
   cancelled result also overwrites `App.State.LastScan`.
   Fix: keep the CTS in a local variable. After the await, return without touching the UI unless it is still `_cancel`.
   Dispose the old CTS.

7. LOW-MEDIUM: Pressing Enter restarts a full scan.
   `SpacePage.xaml:12` `IsDefault="True"` on Scan. TreeView and ListView do not handle Enter, so Enter on a selected
   folder or file (the natural keyboard action) throws away the results and starts scanning again.
   Fix: remove IsDefault, or limit Enter to the ComboBox.

8. LOW: Settings data can be lost when the file is locked.
   `AppSettings.cs:43-46` returns empty settings on IOException. `SaveChoice`/`OnAutoChanged`
   (`MainWindow.xaml.cs:98-101`, `AboutPage.xaml.cs:36-38`) then save them, which drops `Extra` keys from a newer version
   and the other choices. The temporary file name is fixed (`:52`), so two windows can race on it. There is no flush to disk
   before the rename (power loss can leave a 0-byte file).
   Fix: when Load fails because of IO, refuse to save (return false). Use a unique temporary name. Use FileStream.Flush(true) before Move.

9. LOW: Reading version info can download cloud files.
   `StartupProbe.cs:84` and `ProcessProbe.cs:60` call `FileVersionInfo.GetVersionInfo`. On a OneDrive online-only exe this
   downloads the file, so "only looks" is not strictly true. Fix: skip files whose attributes are RecallOnDataAccess/Offline.

10. LOW: Accessibility of list rows.
    `RunningPage.xaml:13`, `StartupPage.xaml:11`, `SpacePage.xaml:55` ListViews have no item AutomationProperties.Name.
    Screen readers read the record's ToString ("Row { App = …, Count = … }"), which uses English property names that do not come
    from Texts. `SpacePage.xaml:56-60`: the biggest-files list has no folder column, so the folder shows only through Open.
    Fix: set ItemContainerStyle AutomationProperties.Name to a spoken text from Texts, as the tree does (`SpacePage.xaml:30`).

11. LOW: Update error text and Velopack files.
    `Updater.cs:39,55` puts `ex.Message` on screen. That is fine, but Velopack's own log and packages folder live under
    %LocalAppData%\Cetox (outside %APPDATA%\Cetox) and hold full paths with the user name (inference, Velopack default).
    No token is in the app (`Updater.cs:60` `accessToken: null`), and failures are caught (`:36-40,53-56`). Updates are not
    code-signed, so integrity depends only on the GitHub account. Fix: write this down in the docs, and keep the log out of anything
    the "Copy report" button sends.

12. LOW: Missing tests for the risky parts.
    There is no test for: reparse/cloud attributes (finding 1), Settings Load when the file is read-only or locked (finding 2/8),
    overlapping scans (finding 6), a filled-in report privacy test (finding 3), or `ProcessProbe` with a process that exits
    between samples. The CI check `ci.yml:64` `grep -qi "$USERNAME"` would always match if USERNAME were empty
    (the step fails by mistake, not a leak). Also grep for the machine name and for `C:\Users\` without masking.

## Checked and fine
- Junctions/symlinks are not followed (test `SpaceScannerTests.cs:56`). The explicit stack avoids stack overflow. Unreadable folders are counted and the scan goes on.
- Missing registry keys are null-checked (`StartupProbe.cs:36-37`, `WindowsProbe.cs:20`). Processes that exit while
  being read are caught (`ProcessProbe.cs:45-48`). CPU deltas are clamped (`AppUsage.cs:31`).
- No cmd/PowerShell is started. Publishing is not single-file (`Cetox.App.csproj:11-15`). asInvoker manifest. No-scripts and privacy checks run in CI first.
- A release happens only on a push to main with a version without a suffix (`ci.yml:99,104`). Dev packs get the run number.

## Outcome (Project Lead, 2026-12-08)
Fixed in 0.1.0: 1 (only junctions and symbolic links are links), 2 (error handler, every task ends on the status line),
3 a and c (other user names, "OneDrive - <work>" masked; filled-in report test), 4 (read-only token, separate
release job, no cancelling on main, release files checked), 5 (limited process query, off the window thread),
6 (only the newest scan updates the screen), 7 (Enter no longer rescans), 8 (locked file never overwritten, unique
temporary file, flushed to disk), 9 (cloud-only programs not opened), 10 (spoken row names), 12 (tests added; CI
privacy check also covers the PC name and fails when a name is unknown).
Open: 3 b (file names in the report: owner question Q20), 11 (Velopack's own log under %LOCALAPPDATA%\Cetox stays on
the PC and is never part of the report; noted in ARCHITECTURE).

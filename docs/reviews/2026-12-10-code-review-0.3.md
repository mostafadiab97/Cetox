# Cold code review — Cetox 0.3 (c05ba7d..84d1b23, src + tests)

Scope: Cleanup (catalog, measurer, probe, page), space history and --watch, RecordedProblems/Findings, report privacy,
tests. Read only; nothing was built (no build output written into the repository). Worst first.

## High

1. **"What grew" never works for a drive scan.** `SpaceHistory.Record(scan)` drops any scan whose `Root.Incomplete`
   is true (src/Cetox.Core/Watch/SpaceHistory.cs:59), but `SpaceScanner` marks the root Incomplete for *every*
   unreadable folder, not only when stopped (src/Cetox.Core/Space/SpaceScanner.cs:122, :218-231). A C:\ scan always
   hits unreadable folders (System Volume Information, Config.Msi, ...), so the "Scan drive" action that the new
   drop/low-space cards offer (Findings.cs drop card, `d.Name + "\\"`) never stores a snapshot, and the history row
   stays empty. Test `A_stopped_scan_is_not_kept` (WatchTests.cs:81) only covers cancel.
   Fix: skip on `scan.Cancelled` only (unreadable folders are 0 in both scans, so the difference is still honest);
   add a test with one unreadable subfolder.

2. **A history file that cannot be read once is overwritten with an empty history.** `HistoryStore.Load` swallows
   IOException/UnauthorizedAccessException and returns a new empty `SpaceHistory` (src/Cetox.Windows/HistoryStore.cs:34-37);
   `AppState.RecordDrives` then saves it over the good file (src/Cetox.App/AppState.cs `RecordDrives` -> `_historyStore.Save`).
   An antivirus scan or the --watch instance at sign-in holding the file while the user opens Cetox wipes up to 400 days.
   `SettingsStore` already learned this (`ReadFailed`, test `A_locked_file_is_not_overwritten_with_empty_choices`,
   ProbeTests.cs:112), HistoryStore did not. Fix: same `ReadFailed` flag; refuse `Save` after a failed read; copy the test.

## Medium

3. **History in Roaming AppData mixes PCs and roams folder names.** `HistoryStore.ForCurrentUser` uses
   `SpecialFolder.ApplicationData` (HistoryStore.cs:19). With roaming profiles (common in companies) "C:" readings
   of two PCs interleave in `Points` (keyed by drive letter only, SpaceHistory.cs:50) -> false "free space dropped"
   cards (`Dropped`, :110-117), and snapshot roots/folder names (with the user name, `ScanSnapshot.Root`) are copied
   to the company profile server. Fix: keep history.json in `LocalApplicationData\Cetox` (it is a per-PC cache).

4. **Leftovers heuristic flags folders in use.** "Untouched" = newest `LastWriteTime` of files (CleanupMeasurer.cs:187-189);
   extracted/installed content keeps archive times: npm sets every packed file to 1985-10-26, so
   `%APPDATA%\npm` (global packages) is always "untouched", and "npm" never matches the "Node.js" uninstall name;
   `%LOCALAPPDATA%\Arduino15` (boards/toolchains in use) fails the two-way substring match against "Arduino IDE"
   (:185) and is also counted again under embedded-tool-caches (CleanupCatalog.cs:66) -> double in the CheckFirst tile.
   Same for `ms-playwright`, toolchains, SDKs. Before 0.5 deletes anything this would be a data-loss path.
   Fix: use max(LastWrite, Creation) of files and folders; add npm/Arduino15/ms-playwright to `KeptFolders`;
   exclude catalog paths from leftovers.

5. **Duplicate finder can read tens of GB and cannot be stopped mid-file.** No time/byte budget; same-size files
   with an identical first 64 KB (fixed-size VHDX/ISO/VM images share headers) are hashed whole
   (CleanupMeasurer.cs:127-128); `cancel` is checked only between files (:139), so Stop waits for a whole 50 GB read;
   every open triggers an antivirus scan and floods the file cache. Redirected user folders on a UNC share
   (`UserFolders`, CleanupProbe.cs:73-80) are walked and hashed over the network. Fix: check `cancel` in the read
   loop, hash a middle and last block before the whole file, cap total bytes hashed, skip UNC roots.

6. **Overlapping roots/items double count "your files".** If one user folder lies inside another (Pictures/Music
   redirected into Documents), `Distinct` (CleanupMeasurer.cs:117) keeps both and the same file is listed twice,
   hashes equal -> reported as its own duplicate. Also an old big file in Downloads counts in old-downloads,
   big-old-files and duplicates; `CleanupSummary.ByRisk` (CleanupCatalog.cs:122-123) sums all three into the
   "Your files" tile. Fix: drop roots nested in another root and de-duplicate paths; compute tile totals from a
   set of distinct files (or label the tile "places overlap").

7. **Disk errors of an unplugged USB stick are still "a problem".** Removable is decided from the disks present now
   (RecordedProblems.cs `Refine`, DiskError branch); a stick removed before the reading gives `disk == null` and keeps
   `DiskError` -> `CheckState.Problem`. Disk numbers are also reused after plugging, so a past USB error can be named
   after a built-in disk. Fix: when the number is not a present non-removable disk, downgrade to DiskWarning and
   name it "a disk not connected now"; test it (StatusTests only covers the present-removable case).

8. **Sign-in entry outlives the program and never repairs itself.** `SignInCheck.Set` stores
   `Environment.ProcessPath` (AboutPage.xaml.cs:63, HistoryStore.cs:89); `IsOn` only tests that the value exists
   (:79-81). Velopack uninstall has no hook (Program.cs:12 `VelopackApp.Build().Run()`), so the Run value is left
   pointing at a deleted exe (the kind of broken entry Cetox itself should report); a portable copy moved later
   breaks it too. The `current\Cetox.exe` path survives updates, so updates are fine. Fix:
   `WithBeforeUninstallFastCallback(_ => SignInCheck.Set(false, ""))`, and at start rewrite the value when it
   differs from the current exe path. Note: unsigned exe + HKCU Run is a known heuristic trait; keep it opt-in and visible.

9. **--watch opens the full window at every sign-in for a full external backup drive.** `ReadDrives` keeps
   `DriveType.Fixed` (WindowsProbe.cs:73), which includes USB hard disks; `App.xaml.cs` --watch block opens when any
   is below the level. Fix: watch only the system drive by default (or let the user choose drives).

## Low

10. Catalog risk words: `{LocalAppData}\Spotify\Data` is "Safe" (CleanupCatalog.cs:59) but may hold Premium offline
    downloads (re-download cost) -> CheckFirst. `.m2\repository` and `STM32Cube\Repository` (:64,:66) are described as
    "downloaded again by the next build", untrue for `mvn install`ed own artifacts and for CubeMX packs that
    projects reference -> say so in the text or rate YourFiles.
11. Roots are followed when they are links: `Walk` checks `IsLink` only for children (CleanupMeasurer.cs:85), and
    `Expand`/`SafeSubfolders`/`Leftovers` return junctions (CleanupCatalog.cs:110, CleanupMeasurer.cs:180). The legacy
    `LocalAppData\Application Data` junction (points to LocalAppData) is stopped only by its deny ACL. Fix: skip a root
    when `SpaceScanner.IsLink(root, true)`.
12. `Grew` treats a folder missing from the earlier snapshot as 0 (SpaceHistory.cs:94), but it may only have been
    under `SnapshotMin` (50 MB): 40 -> 160 MB shows "+160 MB". Fix: `Before = SnapshotMin` lower bound, or label "new".
13. Snapshots are capped per root (10) but the number of roots is not (SpaceHistory.cs:57-63); every folder ever
    scanned stays. Fix: keep the 20 most recent roots.
14. A stopped Cleanup look is stored and reported as if complete (CleanupPage.xaml.cs:89 in `finally`); the report
    section has no "stopped" note. Fix: keep a `Complete` flag and print it.
15. Report privacy: "hide file names" hides only the last segment (HealthReport.cs:78), so folder names
    (`Documents\Customer X\...`) of old downloads/big files/duplicates stay; Store LOB package names
    (`Contoso.Expenses`) appear as `AppUpdateFailed` subjects (RecordedProblems.cs StoreApp). Consistent with the
    0.2 biggest-files rule, but worth a decision.
16. Recycle Bin struct (CleanupProbe.cs:181-187): 24 bytes, correct for win-x64/arm64 (natural alignment); shellapi.h
    packs it to 1 on x86 (20 bytes). Fine while the only RID is win-x64 (Cetox.App.csproj:13); add a comment.
17. Misplaced doc comment: the "Opens the folder ..." summary now sits on `HistoryBar` (SpacePage.xaml.cs, before
    `public sealed record HistoryBar`).

## Tests missing or weak

- `The_sign_in_check_...` (ProbeTests.cs:94-109) writes the real HKCU Run value; if it was on before, the finally
  block leaves it deleted (only `if (!was)` restores). Save and restore the old string value.
- No test for: a scan with an unreadable folder kept in history (#1); locked history.json (#2); leftovers with old
  mtimes but recent creation (#4); cancel during one big hash (#5); nested roots (#6); unplugged removable disk (#7);
  Walk not following a junction root (#11, Windows test project); cloud-only attribute skip in `Walk` (fake attributes
  through the `include` hook or a small seam).

## Outcome (Project Lead, 2026-12-10)
Fixed in 0.3.0: 1, 2, 3 (history in LocalAppData), 4, 5 (Stop inside files, three cheap block checks, 20 GB budget,
no network shares), 6 (nested roots; the "Your files" tile says lists may overlap), 7, 8 (uninstall hook, repair on
start), 9 (sign-in check opens only for the Windows drive), 10 (Spotify own item "check first"; Maven/STM32Cube words),
11, 12, 13, 14, 16, 17, and the sign-in test restores the runner's own value. Tests added.
Open: 15 (folder names stay in the report with "hide file names", like the 0.2 rule and Q30; owner may decide).

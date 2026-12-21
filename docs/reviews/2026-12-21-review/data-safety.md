# Data safety review — Cetox PC 0.11.0 (commit d44ab63)

## 1. What I looked at, and how

Read in full: `src/Cetox.Core/Actions/*` (Models, SafetyGuard, Holding, ActionRunner, ActionLog, Planning,
AdminCatalog, OldDrivers), `src/Cetox.Core/Cleanup/*` (catalog, measurer, temp rules), `src/Cetox.Windows/`
FileActions, HoldingStore (with ActionLogFile), RecycleBin, ActionLock, Protection, YourFilesPlanner, CleanupProbe,
ProgramLeftovers, AdminHelper (helper and bridge), FileFacts, the start of DriverStore, and `src/Cetox.App/`
CleanupPage.xaml.cs, ReviewRow, AppState, the recovery part of App.xaml.cs, the closing guard of MainWindow, Updater.
I followed each path by hand (review → plan → runner → file operation → log → holding list → restore / remove /
recovery at start) and matched every risky path to a test by name in `tests/Cetox.Core.Tests` and
`tests/Cetox.Windows.Tests`, then checked the CI log (862 core tests and 82 Windows tests passed, none skipped; the
runner has a second fixed drive, so the cross-drive tests really ran).

Not checked: nothing was run (no Windows here). Claims about Windows' behaviour (Recycle Bin warning flags, cloud
placeholders, access to `C:\Windows\Temp` from a standard account, a 100 % full disk) are inferences from the code
and the documented API behaviour, tagged **I**. XAML was not read; the UI tests were only skimmed for names.

Overall: the core is strong. I found **no way for a file that was never listed at a review to be removed, and no way
for a restore to overwrite a file**. The findings are about failures that are not told, log gaps, what a restore
does not bring back, and a few missing tests.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| D-01 | "Update now" restarts Cetox in the middle of a batch, restore or removal | Medium | S | F |
| D-02 | Held batches on a drive that cannot be reached are invisible; the page says "Nothing is in the holding area" | Medium | S | F |
| D-03 | Held batches are removed for good (one by one, or all expired ones) without their files ever being listed again | Medium | M | F |
| D-04 | A held file loses its permissions, encryption and extra streams; an encrypted C: file can land on an unencrypted drive | Medium | M | F / I |
| D-05 | A completely full Windows drive blocks every way of cleaning (no room for the log line or the holding list) | Medium | S | I |
| D-06 | Failures that are written to the log but never shown: recovery failed, holding leftovers, list not saved after a restore | Medium | S | F |
| D-07 | Old drivers: only the intention is logged, never the outcome; the in-app log does not show driver removals at all | Medium | S | F |
| D-08 | "Leftovers of removed programs" does not know Store apps or portable apps: live data can be called a leftover | Medium | M | I |
| D-09 | Missing tests for risky paths (cloud-only files, log rotation, real disk-full, Recycle Bin edge cases, update during work) | Medium | M | F |
| D-10 | The copy of a duplicate that stays is checked only by "exists and same size" just before the other copy goes | Low | S | F |
| D-11 | Recovery after a window crash during an administrator batch can log "removed" for files it cannot see | Low | S | I |
| D-12 | Action log keeps only the last one or two big batches (20 MB, one older file), and the app reads only the current file | Low | S | F |
| D-13 | Stop does not work inside one big file, nor during restore, removal or the administrator batch | Low | M | F |
| D-14 | Holding-area text promises space on the Windows drive even when the files are on another drive or on the holding drive itself | Low | S | F |
| D-15 | A file that became cloud-only after the review is downloaded and then moved; other sync folders (iCloud, Dropbox, Google Drive) are not treated like OneDrive | Low | M | I |
| D-16 | A held file whose fingerprint could not be read during recovery can never be restored from the app | Low | S | F |
| D-17 | Temp or AppData reached through a junction: every file is left alone with a reason that reads like "changed" | Low | S | I |

### D-01 "Update now" restarts Cetox in the middle of a batch (Medium, S, F)
- Evidence: `src/Cetox.App/MainWindow.xaml.cs:239` calls `Updater.DownloadAndRestartAsync`, which ends in
  `Manager.ApplyUpdatesAndRestart(_info)` (`Updater.cs:85-88`). Neither looks at `App.State.Busy`; only the window's
  close button does (`MainWindow.xaml.cs:263-270`).
- When: the update banner is up (it is checked at start) and the user presses its Yes while a cleaning, a restore, a
  removal or the administrator helper is working.
- Effect: Cetox is ended in the middle of a file copy. Nothing is lost (the next start works it out from the disk,
  test `After_a_stop_in_the_middle_the_batch_is_worked_out_from_the_disk`), but the result screen is lost, an
  administrator batch ends as "not known whether removed", and Cetox itself causes the crash case it otherwise guards.
- **R:** refuse (or queue) the update while `Busy > 0`, with the same sentence as the close guard; add a test.

### D-02 Held batches on an unreachable drive are invisible (Medium, S, F)
- Evidence: `HoldingStore.Batches()` keeps only lists that `Locate` finds on a connected, sound drive
  (`HoldingStore.cs:233-234, 266-277`); `CleanupPage.ShowHoldingAsync` then shows `HoldingEmpty` when the count is 0
  (`CleanupPage.xaml.cs:1176-1178`; text "Nothing is in the holding area.", `Texts.cs:1064`).
- When: the holding drive is locked (BitLocker not yet unlocked), unplugged, failed, or its account folder no longer
  passes `Check` (permissions changed by hand).
- Effect: the user is told nothing is held while gigabytes of their files are; the expiry card and Restore are gone
  too. A false statement, and no hint what to do. The lists stay in `%LOCALAPPDATA%\Cetox\holding`, so nothing is
  lost, and they come back when the drive does.
- **R:** return the unreachable batches as a separate list and show "N batches on drive D: cannot be reached now
  (drive locked or not connected)". Test with a list whose drive does not exist.

### D-03 Removing held batches for good never lists their files (Medium, M, F)
- Evidence: a held batch is one line (date, drive, count, size: `Texts.cs:1065`); "Remove now" asks
  "Remove N files (size) for good?" (`Texts.cs:1068`); the expired card says "N batches … older than D days (size)"
  with one button "Remove them" (`Texts.cs:1076-1077`, `CleanupPage.xaml.cs:1195-1207`). No view of the files exists;
  `HoldingStore.Restore(…, only: …)` can restore single files (`HoldingStore.cs:311`) but no screen uses it.
- When: every removal from the holding area, 7 or 30 days after the review where the user last saw the names.
- Effect: the project rule "nothing deleted that the user cannot see listed" holds only by memory at this last,
  permanent step. With several batches a user cannot tell which one holds the file they miss, and can only restore a
  whole batch.
- **R:** a "Show files" toggle per held batch (the list is already in memory as `HoldingManifest.Files`), and
  "Restore selected" using the existing `only` parameter. The expired card should name each batch line it will remove.

### D-04 What a held file loses (Medium, M, F for the code, I for the effect)
- Evidence: `FileActions.MoveChecked` copies the main data stream with a new `FileStream` (`FileActions.cs:180-198`),
  sets two times (`:203-204`) and four attribute bits (`:213-214`). Nothing copies the security descriptor, the EFS
  encryption state, alternate data streams (for example the "downloaded from the internet" mark) or the compression
  flag. Restore uses the same routine.
- When: the user's own files (big old files, duplicates, leftovers) go to the holding area and come back. For cache
  files it does not matter.
- Effect: (1) a restored file has the permissions of its folder, not its own, and has lost its streams; (2) **I:** on
  a PC where C: is encrypted and the second drive is not (common on work PCs), personal files sit in clear text on
  the other drive for 7–30 days; an EFS-encrypted file is held decrypted. The holding folder is closed to other
  accounts, but not to someone who takes the disk.
- **R:** short term: say it in the holding-area line when the holding drive is not BitLocker-protected and C: is, and
  document the limits. Later: copy streams and security (`BackupRead`/`BackupWrite` or `CopyFileEx` to the partial
  name, then the same hash check) for user-chosen files. No test covers any of this today.

### D-05 A full Windows drive blocks all cleaning (Medium, S, I)
- Evidence: the runner touches nothing unless the "started" line is on the disk (`ActionRunner.cs:75-79`,
  `HoldingStore.cs:636-655`); the line lists every file (about 2–3 MB for 20,000 files). A holding batch also needs
  its list saved in `%LOCALAPPDATA%\Cetox\holding` first (`HoldingStore.cs:207-213`). Both are on the Windows drive.
  No space is reserved anywhere.
- When: C: has less free space than the log line needs, which is exactly the day the product is needed most.
- Effect: "Nothing was removed: Cetox could not write its action log first. Is the disk full?" and no way forward
  inside Cetox. For the holding way the message is "could not prepare the holding area on D:" (`Texts.cs:1062`),
  which points at the wrong drive. Safe, but a dead end; tested only as a refusal
  (`No_log_no_action_for_example_on_a_full_disk`).
- **R:** keep a small reserve file next to the log (for example 8 MB, made at first start) and give it up when an
  append fails for lack of space; tell the user that this happened. Fix the holding message to name the real cause.

### D-06 Failures written to the log but never shown (Medium, S, F)
- Evidence:
  - `App.RecoverAsync` catches every error and only appends a `recovery-failed` note (`App.xaml.cs:145-157`);
    `LogSummary` shows only `finished`, `reconciled`, `startup-off`, `startup-on` (`CleanupPage.xaml.cs:1281`), so
    `recovery-failed`, `holding-leftovers`, `recycle-check`, `driver-remove`, `restore-started` never appear.
  - `HoldingStore.Restore` and `Remove` ignore the result of the closing `Append` and of `Keep`/`Write`
    (`HoldingStore.cs:355-356, 395-396, 412-416`).
- When: recovery throws at every start (a damaged list, an odd drive); a batch folder keeps a stray file after the
  batch is gone (`Drop` logs `holding-leftovers`, `HoldingStore.cs:448`); the holding list cannot be saved after a
  restore.
- Effect: recovery can fail at every start without a word; files left in a "Cetox Holding" folder after its batch
  left the list take space unseen; after an unsaved list the batch still shows files that were already restored, and
  restoring again reports them as failed ("the held copy is missing") for ever.
- **R:** show these note types in the in-app log, show a one-line notice when recovery failed, and return "list not
  saved" from Restore/Remove so the page can say so (as `Finish` already does for a batch).

### D-07 Old drivers: no outcome in the log (Medium, S, F)
- Evidence: the helper appends one `driver-remove` note with the names before it calls Windows
  (`AdminHelper.cs:157-159`); the outcomes go back over the pipe and only onto the result screen
  (`CleanupPage.xaml.cs:988-995`, a `BatchResult` with `LogComplete: true` that no log line backs). `LogSummary`
  does not show `driver-remove` lines.
- When: every removal of old drivers.
- Effect: the rule "log every deletion" is met only as an intention. After the result screen is closed there is no
  record of which packages were really removed, which failed and why; the PDF report's log part has nothing either.
- **R:** write a closing line with each package's outcome (the window can do it when the result arrives) and show
  both in the in-app log. Add a test next to `Replaced_unused_packages_are_offered…`.

### D-08 "Leftovers" can be live data (Medium, M, I)
- Evidence: a folder in AppData counts as left behind when its name matches no `DisplayName`/`Publisher` in the
  Uninstall registry keys and nothing in it changed for 180 days (`CleanupMeasurer.cs:384-411`,
  `CleanupProbe.InstalledNames`). Store (MSIX) apps and portable programs have no Uninstall entry; the kept-names list
  is a fixed list of about 45 names. Program Files uses the same name match plus used paths (`AdminCatalog.cs:48-63`).
- When: a Store-installed or portable program keeps data in `%AppData%\<name>` (game saves, a mail profile, a
  password tool's settings) and was not used for six months.
- Effect: the place is called "Possible leftovers of removed programs" although the program is installed. The
  safety net is good (user ticks each folder, holding area 30 days or Recycle Bin, never permanent, text says "a
  guess"), so the risk is a wrong claim and a late discovery after 30 days, not an immediate loss.
- **R:** add the installed package names (`Get-AppxPackage` equivalent: the documented PackageManager API or the
  `…\CurrentVersion\AppModel\Repository\Packages` keys) to the known names; never offer a folder that holds a file of
  a user-data kind (`*.sav`, `*.kdbx`, `*.pst`, `*.sqlite`, `*.db`) without saying so. Test with a fake Store entry.

### D-09 Missing tests for risky paths (Medium, M, F)
Covered well (keep): hold/restore byte for byte, conflict on restore, in use, changed since review, links and
junctions, hard links, long paths, read-only, power cut between rename and delete, cut-off restore and removal,
drive-letter change, list on the drive never read, wrong content not put back, account folder checks, one window at
a time, duplicates keep rules, copied folders and empty folders, full holding drive (fake), Stop (fake), no log no
action, admin allow-list.

Not covered (searched `tests/` for the words; nothing found):
- Cloud-only files are skipped by the walk (`CleanupMeasurer.cs:120`): no test sets `FileAttributes.Offline` (it can
  be set in a test) and none checks the action path for such a file.
- Action-log rotation (`HoldingStore.cs:643-644`): no test past 20 MB, none for "no rotation while a batch is open".
- The real Windows error mapping for a full drive (`FileActions.IsDiskFull`, `:336`) and for a partial copy removed
  after it: only the fake `ActKind.DiskFull` is tested (`A_full_holding_drive_stops_the_rest_untouched`).
- Recycle Bin: a path over 260 characters; a file larger than the bin (the `FOF_WANTNUKEWARNING` branch,
  `RecycleBin.cs:30-33`); the "bin gained fewer items" warning (`CleanupPage.xaml.cs:1033-1040`).
- The expired card: only `HoldingExpiry.Expired` is unit-tested; "removes exactly the listed batches" has no test.
- Restore when the original folder is gone or has become a link (the `SamePlace` check on the target,
  `FileActions.cs:185`), and restore with `only`.
- Leftovers with the Recycle Bin way and with no holding drive; `KeepDays` surviving recovery (`HoldingStore.cs:228`).
- Update or Windows shutdown while `Busy` (D-01).

### D-10 The copy that stays is checked by size only (Low, S, F)
- Evidence: `ActionRunner.cs:150-153` checks `Exists(keep)` and `SizeOf(keep) == f.Size`. The file to remove is
  checked by size and changed time (`FileActions.cs:276-277`), never by content.
- When: the review stays open and the copy that stays is changed without a size change (disk images, databases,
  mail stores, containers that keep their time stamp on purpose).
- Effect: the removed file is then the only copy of the old content. Rare; with the holding area or Recycle Bin it
  can be undone.
- **R:** carry the keeper's changed time in the plan and compare it too (the planner already has it in
  `DuplicateGroup.KeeperFile`); for the permanent way, consider hashing both again when the file is small enough.

### D-11 Recovery can log "removed" for files it cannot see (Low, S, I)
- Evidence: `ActionLogFormat.Reconcile` decides by `File.Exists` (`ActionLog.cs:143-153`, called at
  `HoldingStore.cs:480`). For Windows' own places a standard account cannot look inside (the code says so itself,
  `CleanupPage.xaml.cs:504-505`), and `File.Exists` answers false when access is denied.
- When: the Cetox window dies while the administrator helper runs (the helper then stops at its next log line), and
  the next start reconciles that "started" line.
- Effect: the log line says every file was "removed before Cetox stopped", although most were not touched.
- **R:** for places of `AdminCatalog`, write "not known" (as `AdminBridge.RunAsync` already does when the helper
  stops) instead of concluding from `File.Exists`.

### D-12 Short log history (Low, S, F)
- Evidence: past 20 MB the log is renamed to `actions.log.1`, replacing the previous one (`HoldingStore.cs:643-644`);
  `ReadAll` reads only `actions.log` (`:657-671`). A batch of 20,000 files writes about 5 MB.
- Effect: after a handful of large cache batches the record of earlier deletions is gone from the app and, one
  rotation later, from the disk. "Log every deletion" has no stated keeping time.
- **R:** decide a keeping time (product question 3), keep more files or compress, and let the in-app log read `.1`.

### D-13 Where Stop does nothing (Low, M, F)
- Evidence: the copy loop has no cancel check (`FileActions.cs:189-194`); `Restore` and `Remove` take no token
  (`HoldingStore.cs:311, 363`); the administrator batch hides Stop (`CleanupPage.xaml.cs:980`).
- Effect: Stop waits for a multi-gigabyte file to finish; a restore of 20,000 files cannot be stopped; the window
  cannot be closed meanwhile (by design). Safe, but it feels stuck.
- **R:** check the token between blocks of the copy (the partial copy is removed, the original untouched) and pass a
  token to Restore/Remove.

### D-14 Holding text promises space on the Windows drive (Low, S, F)
- Evidence: `Texts.cs:1018` always says "the space on {windowsDrive} comes free now"; the holding drive may be the
  drive the files are on (`Planning.cs:75-76` excludes only the Windows drive; user folders can be on D:).
- Effect: for files on D: held on D: nothing comes free anywhere, and the copy needs the space twice for a moment.
  The measured "freed" line afterwards is honest.
- **R:** name the drives the files are on; do not offer a holding drive for files that are on it (or say that it
  frees nothing).

### D-15 Cloud files after the review; other sync folders (Low, M, I)
- Evidence: the walk skips cloud-only files (`CleanupMeasurer.cs:120`), but `FileActions.Open` (`:249-298`) does not
  look at the offline/recall attributes; size and time of a file made online-only do not change. Only OneDrive is
  protected (`Protection.cs:39`, from environment variables); iCloud Photos lives inside Pictures, and other sync
  folders can lie inside Documents.
- Effect: a file made online-only between review and action is downloaded in full, then moved. A big old file or
  duplicate ticked inside another provider's folder is removed from the cloud and the other devices too, which the
  review does not say.
- **R:** treat a file that is cloud-only at action time as "changed since the review"; mark files under a
  registered sync root (Windows lists them under `…\Explorer\SyncRootManager`) in the review, or protect them like
  OneDrive (product question 2).

### D-16 A held file without a fingerprint cannot be restored (Low, S, F)
- Evidence: recovery fingerprints held files with `Fingerprint`, which returns null on any read error
  (`HoldingStore.cs:481, 579-587`); `Finish` stores the null (`:220`); `Restore` refuses such an entry for ever
  (`:328-334`).
- When: after a crash, a held file is locked (antivirus scan) at the moment recovery reads it.
- Effect: the file stays held and listed but "Restore" always fails for it; only removal works. The copy is still on
  the drive for a person to fetch by hand.
- **R:** leave such a batch in state "holding" so the next start tries again, instead of fixing a null fingerprint.

### D-17 Junctioned Temp or AppData (Low, S, I)
- Evidence: `Open` refuses a file whose real place differs from the listed path (`FileActions.cs:283-290`), which is
  right; the outcome is `SkippedChanged`.
- When: the user moved Temp, a browser profile or AppData to another drive with a junction above the place folder.
- Effect: the place is measured and listed, then every file is "left alone: changed", with the reason only in
  "Show which". Safe, but the size shown can never be freed and the words mislead.
- **R:** detect it when measuring (resolve the place folder once) and say "this folder is linked to another place;
  Cetox leaves it alone".

## 3. What works well — keep it

- **One list, one door:** the plan is exactly the reviewed list; the runner refuses an unconfirmed plan, re-runs the
  guard on every file, and gives every file exactly one outcome (`Every_file_has_one_outcome_and_nothing_unlisted_is_touched`).
- **Delete through the checked handle:** exclusive open without following links, size/time/real place read from that
  handle, delete through it; hard links and directories refused. This closes the usual race windows.
- **Copy, verify, rename written through, then delete:** with SHA-256 both ways; restore never overwrites
  (`CreateNew` plus a rename that cannot replace) and puts back only content whose fingerprint matches Cetox's own
  list, never the list on the drive.
- **Log first:** nothing starts without the full list on the disk; restore and removal do the same; recovery works
  from the disk, waits when the drive cannot be seen, and only deletes its own partial or identical copies.
- **The guard is independent of the catalog** (text rules, protected trees, personal folders only when ticked, 8.3
  names refused) and is tested against every Safe place on the real runner.
- **Duplicates:** one copy always stays, enforced in the page, in the plan check and again in the runner; copied
  folders remove only folders that are empty with a delete that cannot remove a full one.
- **Permanent is never pre-selected or remembered; leftovers can never go permanent** (page and runner).
- **Administrator helper:** fixed allow-list, plan hash on the command line, leftovers found again by the helper,
  log line acknowledged by the window before each step.

## 4. Product questions for the owner

1. **Removing held batches (D-03):** (a, recommended) add "Show files" and "Restore selected" to each held batch
   before 1.0; (b) keep count and size only. Cost of (a): about one small version.
2. **Other sync folders (D-15):** (a, recommended) mark files inside any sync folder in the review ("also removed
   from your cloud") and never pick them as the removable copy by default; (b) protect them fully like OneDrive;
   (c) leave as is.
3. **How long is the action log kept (D-12)?** (a, recommended) at least one year or 200 MB, whichever comes first;
   (b) as now, about the last one or two large batches.
4. **Holding area on an unencrypted drive (D-04):** (a, recommended) warn in the way chooser when C: is encrypted and
   the holding drive is not, and let the user choose; (b) do not offer such a drive; (c) leave as is.
5. **Leftovers and the Recycle Bin:** D-052 says "holding area only"; the plan text allowed the Recycle Bin "when no
   holding drive exists"; the page offers the Recycle Bin always. (a, recommended) keep the page as is and correct
   the decision text; (b) hide the Recycle Bin for leftovers when a holding drive exists.

Cross-area notes (one line each): **Security** — the Recycle Bin way checks through a handle but then deletes by
path (`FileActions.cs:77-85`), a small race for the user's own files only; **UI/UX** — the in-app log shows one line
per batch and no file names (D-03, D-06); **Reliability** — `ActionLogFile.ReadAll` returns an empty list on a read
error, which the rotation check then takes as "no open batch" (`HoldingStore.cs:643, 667-670`).

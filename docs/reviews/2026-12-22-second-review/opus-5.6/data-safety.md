Model: Opus 5.6 (claude-opus-5-6)

# Data safety review — Cetox PC 0.11.0 (commit d44ab63)

**What I looked at and how.** I read in full: `Core/Actions/*`, `Core/Cleanup/*`, `Core/Diagnostics/DiagnosticLog.cs`,
`Windows/{FileActions,HoldingStore,RecycleBin,Protection,ActionLock,YourFilesPlanner,ProgramLeftovers,CleanupProbe,AdminHelper,DriverStore,FileFacts}.cs`,
`App/Pages/{CleanupPage.xaml.cs,ReviewRow.cs}`, `App/AppState.cs`, and the start, close and update code. I read the main
tests for these paths and searched the test tree for paths with no test. I ran a private copy of `Cetox.Core` (since
deleted) to measure the size of the holding list and log, and to check the torn-line and "both files exist" cases. I
checked Windows' documentation on the Recycle Bin call and a public article on Outlook's attachment folder.
**Not checked:** nothing was run on Windows. Behaviour of Windows, Outlook, OneDrive or EFS (Windows' own file
encryption) is marked I (inference) and needs a test on the Windows runner. Tags: F = fact, I = inference, R = recommendation.

## Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| D-01 | Safe ways are judged on everything *offered*, not on what is ticked: "Delete permanently" can be the only way left | High | S | F |
| D-02 | A very large holding batch writes a list Cetox refuses to read: no restore, no removal, no message | High | S | F |
| D-03 | Recycle Bin call lets Windows take an unlisted "name_files" folder along with "name.htm" | High | S | F flag / I effect |
| D-04 | "Windows internet cache" is Safe, with no age limit, and includes Outlook's opened (and edited) attachments | High | S | F scope / I content |
| D-05 | The copy that stays is checked only by existence and size: the last copy of a content can be removed | High | S | F |
| D-06 | Files of a copied folder are never listed, although Cetox promises every file is | High | S | F |
| D-07 | After a crash, a held file whose original name exists again drops out of the list | Medium | M | F |
| D-08 | A held file that cannot be read once during recovery can never be restored by Cetox | Medium | S | F |
| D-09 | Damaged list or unreachable drive: held batches vanish from the screen without a word | Medium | S | F |
| D-10 | Driver removals have no outcome in the action log and never show in "Show log" | Medium | S | F |
| D-11 | Recovery logs "removed" for any file it cannot see | Medium | S | F / I |
| D-12 | After a cut-off log line, the next line is glued to it and lost | Medium | S | F |
| D-13 | The log keeps only a few big batches; older records disappear silently | Medium | M | F |
| D-14 | "Update and restart" can end Cetox in the middle of a batch | Medium | S | F |
| D-15 | Holding and restoring keep only the main content: extra streams, own permissions and encryption are lost | Medium | M | F code / I effect |
| D-16 | OneDrive protection relies on three environment variables, not on the accounts Cetox already reads | Medium | S | F / I |
| D-17 | "In use" and "installed" checks treat a failed read as "nothing found" | Medium | S | F |
| D-18 | Permanent deletion is pre-selected for admin places, against the stated promise | Medium | S | F |
| D-19 | Risky paths without a real test | Medium | M | F |
| D-20 | Restore and removal ignore a failed save of the list or the closing log line | Low | S | F |
| D-21 | Stop does not work inside a file; restore and removal have no Stop | Low | M | F |
| D-22 | Very long paths cannot go to the Recycle Bin; only a code is shown | Low | S | I |
| D-23 | Batch clean-up can delete a partial copy that recovery meant to keep | Low | S | F |
| D-24 | A crash late in a restore leaves the file both restored and held | Low | S | F |

### D-01 Safe ways are judged on everything offered, not on what is ticked (High, S)
- **Evidence (F):** `CleanupPage.xaml.cs:389` sums `_safe` **plus every offered file** (`yours.Files`). Lines 399–411
  use that sum to switch the holding area and the Recycle Bin on or off. `Recompute()` (739–762) runs on every tick but
  never works the ways out again. `WayPermanent` stays enabled.
- **When:** the user's own files are reviewed. Example: 120 GB of big old files are offered, D: has 60 GB free and the
  bin holds 25 GB. The user ticks one 600 MB file.
- **Effect:** both undoable ways are greyed out, and the reason shown is false ("it has no room for this batch",
  `Texts.cs:1021`). Only permanent deletion is left. The advice "tick fewer places" (`Texts.cs:1025`) does not help when
  one place is already too big. If leftovers are ticked, permanent is off too, so nothing can be done.
- **R:** work out the drives, bin room and pre-selection from `_planned` on each tick. Never move the choice to permanent
  by itself. Add a UI test: many files offered, one ticked, safe ways available.

### D-02 A very large holding batch writes a list Cetox refuses to read (High, S)
- **Evidence (F):** `HoldingManifest.MaxBytes` is 64 MB (`Holding.cs:28`). `Read` returns null above it
  (`HoldingStore.cs:255`), but `Write`, `Begin` and `Finish` (207–229, 591) never check the size. Measured with the real
  `ToJson()`: 450 bytes per file for Chrome cache paths, 683 for a sample with Arabic folder names. So the limit is about
  **149,000 files**, or about **98,000** with such Arabic paths. At 150,000 (Chrome) and 100,000 (Arabic) the list was not
  readable. The comment says 20,000 files are about 6 MB; I measured 8.6 MB. The plan has no file limit.
- **Effect:** the files move to D: and the result says success. Then "Restore this batch" says not found, the batch is not
  listed, it never expires, and recovery skips it (`Lists()`). The files still exist on D:, but only by hand.
- **R:** refuse or split before the first move: check the size in `Begin`, including the fingerprints added later, and
  read the list back after writing. Compact JSON without the derivable `Held` path would shrink it a lot. Add a
  200,000-entry unit test.

### D-03 The Recycle Bin call can take an unlisted folder along (High, S)
- **Evidence (F):** the flags in `RecycleBin.cs:27` do not include `FOF_NO_CONNECTED_ELEMENTS`. Microsoft describes that
  flag as "Do not move connected files as a group. Only move the specified files."
  ([SHFILEOPSTRUCT](https://learn.microsoft.com/windows/win32/api/shellapi/ns-shellapi-shfileopstructw)). Its
  [shell guide](https://learn.microsoft.com/da-dk/windows/win32/shell/manage) says "page.htm" and "page_files" are
  connected by default when moved or copied.
- **When (I):** the guide does not mention delete explicitly, so this must be confirmed on the runner. Likely cases: an
  old `x.htm` in Temp whose `x_files` folder was deliberately left alone as in use (Q49), a leftover app's help pages, a
  copied folder with a saved web page.
- **Effect:** files the user never saw listed go to the bin, and the log does not name them. Planned files in that folder
  would be reported as "already gone (removed by their own program)", which is untrue.
- **R:** add the flag (0x2000), plus a Windows test: recycle `a.htm`, assert `a_files\b.png` is still there.

### D-04 The "Safe" internet cache includes Outlook's attachment folder (High, S)
- **Evidence (F):** `CleanupCatalog.cs:79` takes all of `…\Windows\INetCache` with no age limit, no exclusion and risk
  Safe. The walk includes hidden files. The screen says removing it costs "Nothing: downloaded again when needed"
  (`Texts.cs:892`).
- **I:** classic Outlook opens attachments from a `Content.Outlook` sub-folder. Edits saved there change only that
  temporary copy, not the e-mail ([Slipstick](https://www.slipstick.com/outlook/securetemp-files-folder/); a reader there
  gives the INetCache location for Windows 10).
- **Effect:** a document edited straight from an e-mail, perhaps minutes ago, is included as "Safe" and removed once
  closed. It is in the list, but among thousands of cache files. With "permanent" it is gone.
- **R:** exclude `Content.Outlook` (and check the other `Content.*` folders), or list them apart as "Your files". Add an
  age limit and a catalog test naming this folder.

### D-05 The copy that stays is checked only by existence and size (High, S)
- **Evidence (F):** `ActionRunner.One` checks `files.Exists(keep)` and `SizeOf(kept) != f.Size`, nothing else.
  `FolderChoice`'s comment claims every file "is checked against its twin just before it goes". Also,
  `YourFilesPlanner.cs:53–57` reads the changed times **after** hashing (up to 20 GB of reading), so an edit in between is
  accepted as the reviewed state.
- **When:** either copy is changed without changing its size, after it was hashed: virtual disks, databases, encrypted
  containers, in-place tag edits. Unlikely per file, but such files are typical 10 MB+ duplicates.
- **Effect:** the removed file was the only one with that content, while the screen says "one copy always stays". With
  permanent deletion it is lost.
- **R:** take size and time before hashing and re-check after it. Just before acting, compare the kept copy's changed
  time. For permanent deletion, compare both contents again. Test a same-size edit; today's test
  (`A_duplicate_stays_when_the_copy_that_stays_was_edited_meanwhile`) exercises the size rule.

### D-06 Files of a copied folder are never listed (High, S)
- **Evidence (F):** `CleanupPage.xaml.cs:461–472` adds one row per copy: size, folder and "(N files)". No row or expander
  shows the names, and "Save list" writes the same rows (854). `docs/SECURITY.md` says "It never removes a file you have not
  seen listed and approved", and the website says "every file is listed before anything is removed" (`index.html:348`).
- **Effect:** a stated promise is false for this feature. Real risk is limited, because each file has a checked twin (D-05).
- **R:** let the row open to show its files, as leftover folders already do, and write them into "Save list". The single
  tick box can stay.

### D-07 After a crash, a held file whose original name exists again drops out of the list (Medium, M)
- **Evidence (F, confirmed by running Core):** `ActionLogFormat.Reconcile` (`ActionLog.cs:148`) says "Cetox stopped before
  this file" as soon as the original path exists, without looking at the held copy. `SettleDuplicate`
  (`HoldingStore.cs:532`) keeps a differing copy, but `Finish` then writes a list without it. The second recovery loop
  (495) has the same rule.
- **When:** crash or power cut during holding, or a list that could not be saved, and the app recreates the file before
  Cetox starts again. Common for caches (`data_0`, `index`).
- **Effect:** the old content stays on D:, unlisted, and Cetox cannot restore it. The log line is wrong.
- **R:** when both exist and differ, keep the entry as held; Restore already offers "keep both". Add that test.

### D-08 One failed read during recovery makes a file unrestorable (Medium, S)
- **Evidence (F):** `Fingerprint` returns null on any read error (`HoldingStore.cs:579–587`). `Finish` saves that null, and
  `Restore` refuses such an entry for good (328–333). Nothing computes it again. "Remove" still deletes it.
- **When:** recovery after a crash while an antivirus holds the file, or a brief disk error.
- **R:** retry, and leave the batch open for the next start if it still fails. Better: write each fingerprint to disk as
  the file is held, so recovery does not depend on reading it afterwards.

### D-09 Held batches can vanish from the screen without a word (Medium, S)
- **Evidence (F):** `Batches()` drops every batch that cannot be located (234), and `Lists()` skips damaged lists
  ("never fatal", 236–248). The page then says "Nothing is in the holding area" (`Texts.cs:1064`).
- **Effect:** the user believes the files are gone. The copy next to the held files (`manifest.json`) is never mentioned.
- **R:** show "1 batch is on a drive that is not connected" and "1 list is damaged; its files are in …".

### D-10 Driver removals have no outcome in the action log (Medium, S)
- **Evidence (F):** `AdminHelper.Drivers` writes one `driver-remove` line before acting and none after (157–159).
  `ActAdmin` sets `LogComplete: true` regardless (`CleanupPage.xaml.cs:995`). `LogSummary` shows only finished, reconciled
  and startup lines (1281). If the helper dies midway, the screen says it failed, though some drivers may be gone.
- **R:** write a closing line with each outcome, show it in the log, and say "not known" when the helper stops.

### D-11 Recovery logs "removed" for any file it cannot see (Medium, S)
- **Evidence (F):** `ActionLog.cs:148–152` turns "does not exist" into Done, "removed before Cetox stopped". `File.Exists`
  also answers no when a drive is missing or access is denied. For a holding batch with neither original nor held copy, it
  also claims a removal, although Cetox never deletes an original without a finished copy.
- **I:** after a crash during admin cleaning, a normal account may not see the remaining Windows files and would be told
  they were all removed. The helper may even still be working then.
- **R:** use three answers: there, gone, not known. For holding with neither copy, say "missing, not removed by Cetox".

### D-12 After a cut-off log line, the next line is lost (Medium, S)
- **Evidence (F, confirmed by running Core):** `ActionLogFile.Append` (`HoldingStore.cs:645`) never checks that the file ends
  with a line break. With a cut-off "finished" line followed by a good "reconciled" line, the parser drops both and the
  batch still counts as unfinished.
- **Effect:** `Append` returns true, but the record is unreadable. The crash message repeats at the next start. If the lost
  line is a "started" line, a crash in that batch is not recovered from the log.
- **R:** if the last byte is not a line break, write one first. Test it.

### D-13 The log keeps only a few big batches (Medium, M)
- **Evidence (F):** the limit is 20 MB plus one older file (629, 643–644). Measured for one 20,000-file holding batch:
  2.4 MB + 6.6 MB = 9 MB. So rotation comes after about three such batches, and the next rotation overwrites the older
  file. "Show log" reads only the current file. While a batch cannot be recovered (drive gone), rotation stops and every
  write over the limit re-reads the whole log.
- **Effect:** "what did Cetox delete last month?" may have no answer, and the visible log suddenly looks empty.
- **R:** keep one small file per batch plus a short index, or rotate by age. At least read `.1` too and say that older
  records were dropped.

### D-14 "Update and restart" can end Cetox mid-batch (Medium, S)
- **Evidence (F):** `MainWindow.xaml.cs:239` calls `DownloadAndRestartAsync`, which ends in `ApplyUpdatesAndRestart`
  (`Updater.cs:88`). Neither looks at `State.Busy`; only `OnClosing` does (265).
- **When:** the banner is pressed during a batch, or a batch starts while the update downloads.
- **I:** Velopack's restart ends the process without the close check. Recovery then runs, exposing D-07, D-08 and D-11.
- **R:** hold the action lock for the install step. If busy, say "after this cleaning".

### D-15 Holding keeps only a file's main content (Medium, M)
- **Evidence (F):** `MoveChecked` copies the main content, two times and four attributes (`FileActions.cs:186–214`). It does
  not look for extra NTFS streams, file-specific permissions or the encrypted attribute.
- **Effect (I):** a restored download loses Windows' "from the internet" mark. A file encrypted with EFS is stored on D: in
  readable form (inside the private account folder) and comes back unencrypted. Nothing tells the user.
- **R:** refuse encrypted files and files with unknown extra streams, with a reason. Carry over `Zone.Identifier`. The
  "byte for byte" test should cover streams.

### D-16 OneDrive protection relies on environment variables (Medium, S)
- **Evidence (F):** `Protection.cs:39` protects the folders in `OneDrive`, `OneDriveConsumer` and `OneDriveCommercial`.
  `CleanupProbe.OneDriveRoots()` reads every account's folder from the registry, but the guard does not use it.
- **When (I):** a second work account, or variables not set for this process, with Documents redirected into that folder.
- **Effect:** those files count as ordinary personal files. A ticked duplicate would be removed from the cloud and every
  other device, against "OneDrive never".
- **R:** add `OneDriveRoots()` to the guard. If OneDrive is set up but its folder is unknown, refuse.

### D-17 A failed read counts as "nothing found" (Medium, S)
- **Evidence (F):** `DriverStore.InUse()` returns an empty set when Windows' device list fails (54), so every replaced
  driver looks unused; the helper repeats the same check. `InstalledNames()` and `UsedPaths()` swallow registry errors, so
  more folders look like leftovers.
- **I:** `InUse` reads only each device's main driver INF. An old *extension* driver still in use may look unused.
- **R:** return "not known" on any failure and then offer nothing. Include extension drivers, or leave that class out.

### D-18 Permanent deletion is pre-selected for admin places (Medium, S)
- **Evidence (F):** `CleanupPage.xaml.cs:573` and `613` tick `WayPermanent`. D-044 and the website FAQ (`index.html:432`)
  say permanent deletion is never pre-selected. The reason for having only this way is sound and shown on screen.
- **R:** show a plain statement instead of a ticked choice, and correct the website. See Q1.

### D-19 Risky paths without a real test (Medium, M)
All F, from reading and searching `tests/`:
- **Recycle Bin arrival:** `Recycle_Bin_takes_the_file` only checks that the file left its place; a permanent delete would
  pass too. Check the bin's item count, or restore the file.
- **Real full drive:** only simulated (`A_full_holding_drive_stops_the_rest_untouched`). Use a small virtual disk.
- **Cloud-only files:** no test sets the cloud attributes, neither in the listing nor between review and action.
- **Also missing:** log rotation, a crash with a recreated original, choosing a way with many files offered, driver
  outcomes, long paths to the Recycle Bin, updating while busy.

### D-20 to D-24 (Low)
- **D-20 (F):** `Keep` ignores the result of `Write` (`HoldingStore.cs:415`), and `Restore`/`Remove` ignore the closing log
  line (356, 396). Restored files can stay listed as held, and nothing says so. **R:** return both results and show them.
- **D-21 (F):** the runner checks Stop only between files; `MoveChecked` takes no cancel signal. Restore and removal have no
  Stop, and the window refuses to close meanwhile. A 50 GB file means a long wait. **R:** allow cancelling during the copy;
  before the original is deleted this is safe.
- **D-22 (I):** `RecycleBin.cs:26` passes the plain path; this old call is not expected to handle paths of 260 characters
  or more. The file stays and a code is shown. **R:** say "path too long for the Recycle Bin" before the batch, or use
  `IFileOperation`.
- **D-23 (F):** if recovery cannot rename a complete partial copy (557–559 swallow the error) and nothing else is held,
  `Drop` deletes every `.cetox-partial` (438–440). It would be the only copy, after a very unlikely chain of faults.
  `Drop` also treats any held file named `manifest.json…` as its own. **R:** never delete a partial whose original is
  gone; match only the batch's top-level `manifest.json`.
- **D-24 (F):** recovery of a cut-off restore never compares the restored file with the held one (513–520). The file stays
  listed, and restoring again makes "name (restored)". **R:** use the same comparison as `SettleDuplicate`.

## What works well — keep it
- Checking and deleting through the same exclusive handle, with a real-location check, closes most link and swap tricks.
- Holding order is right: copy, flush, read back, compare, rename, and only then delete the original.
- The plan *is* the reviewed list, and nothing starts before its log line is written.
- The safety guard is independent of the catalog and strict about odd paths.
- The holding area is private per account, and Cetox trusts only its own list, with a fingerprint per file.
- Restore never overwrites, and recovery waits when a holding drive cannot be reached.
- The administrator helper takes only an approved, hashed plan and checks every file against its own fixed list.
- Empty-folder removal can only remove empty folders. Many tests use real files on two drives.

## Product questions for the owner
1. **Windows' own files can only be deleted for good. How should the screen show it?** A (recommended): a plain sentence, no
   pre-ticked choice, and the website says "except Windows' own files, after you approve". B: keep the ticked choice and
   change only the promise.
2. **How long should the record of removed files be kept?** A (recommended): one year, one small file per batch. B: until
   the user clears it. C: as now, by size, with a note when old records are dropped.
3. **Files encrypted by Windows or carrying extra hidden data:** A (recommended): leave them alone and say why. B: hold them
   after a warning.

## For other reviewers (one line each)
- UI/performance: "Show log" reads and parses the whole log on the window's thread (`CleanupPage.xaml.cs:1249–1296`).
- Reliability: restore and removal have no per-file safety net for unexpected errors, unlike the batch runner.

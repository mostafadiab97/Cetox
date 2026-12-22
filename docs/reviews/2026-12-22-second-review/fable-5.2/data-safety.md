Model: Fable 5.2 (claude-fable-5-2)

# Data safety review of Cetox PC 0.11.0 (commit d44ab63)

## 1. What I looked at and how

I read in full, line by line: `src/Cetox.Core/Actions/*` (models, safety guard, holding list, action log, runner,
planning, admin catalog, old drivers), `src/Cetox.Core/Cleanup/*` (catalog, measurer, temp rule),
`src/Cetox.Core/Diagnostics/DiagnosticLog.cs`, `src/Cetox.Windows/` (`FileActions`, `HoldingStore`, `RecycleBin`,
`AdminHelper`, `ProgramLeftovers`, `DriverStore`, `YourFilesPlanner`, `CleanupProbe`, `Protection`, `ActionLock`),
`src/Cetox.App/Pages/CleanupPage.xaml.cs`, `ReviewRow.cs`, `AppState.cs`, the start-up recovery in `App.xaml.cs`
and the close guard in `MainWindow.xaml.cs`. I read the rules and promises in `CLAUDE.md`,
`docs/design/requirements.md`, `docs/design/decisions.md`, `docs/SECURITY.md`, `docs/PITFALLS.md`, `docs/STATUS.md`
and the on-screen words in `Texts.cs`. I listed every test of the action paths (names in
`tests/Cetox.Core.Tests`, `tests/Cetox.Windows.Tests`, `tests/Cetox.UiTests`) and searched them for each risky
path. I read the test counts and timings in the CI log (862 + 82 + 23 tests; "hold 20000 files: 27.1 s; restore:
353.8 s"). I built a copy of `Cetox.Core` in `/tmp/review-fable/build/` and ran a small probe program against it
(results quoted as "measured" below).

**Not checked:** nothing could be run on Windows here. Everything about real Windows behaviour (the Recycle Bin,
NTFS streams and encryption, OneDrive, Velopack's uninstall, Outlook's folder) is read from the code plus general
knowledge and is tagged **I**. I did not read `docs/reviews/2026-12-21*` or other reviewers' reports.

Tags: **F** fact (read in code, log or measured), **I** inference, **R** recommendation.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| D-01 | A very large holding batch cannot be read back: it disappears from the holding area, no restore, no expiry | High | S | F (measured) / I (how often) |
| D-02 | "Windows internet cache" is marked Safe with "Nothing lost", but holds attachments opened and edited from Outlook | High | S | F (catalog) / I (Windows folder) |
| D-03 | Held batches on a drive that cannot be reached vanish silently; the page says "Nothing is in the holding area" | Medium | S | F |
| D-04 | Cetox's own lists of held batches and the action log live in the install folder: uninstalling removes them, the held files stay with no way back in the app | Medium | M | F (places) / I (installer) |
| D-05 | The copy of a duplicate that stays is checked only for "exists" and "same size" before the other copy goes | Medium | S | F (measured) |
| D-06 | Action log gaps: driver removal has no result line and is not shown; several note lines are never shown; older log is thrown away | Medium | S | F |
| D-07 | Holding and restore bring back content and times, but not permissions, extra data streams, encryption or compression | Medium | M | F (code) / I (effect) |
| D-08 | Big old files inside OneDrive-backed folders are counted by Look but silently never offered | Medium | S | F (code) / I (how common) |
| D-09 | Risky paths without a test | Medium | M | F |
| D-10 | Restore works only for a whole batch (FR-12 says "restore any item") | Low | M | F |
| D-11 | No Stop during restore, removal or the admin batch; Stop waits for the current file; the close message says "Press Stop" | Low | M | F |
| D-12 | One folder whose real name looks like a short name ("backup~1") stops a whole holding batch, with a message that blames the drive | Low | S | F (measured) |
| D-13 | AppData leftovers do not use the "still used by Windows" check that Program Files leftovers use | Low | S | F |
| D-14 | Old drivers: if Windows cannot list the devices, every older package counts as unused | Low | S | F (code) / I (how often) |
| D-15 | The guard knows OneDrive only from environment variables | Low | S | F |
| D-16 | Crash recovery edge cases write a wrong or incomplete record | Low | S | F / I |
| D-17 | Smaller points: holding text when files are not on C:, both copies ticked as big files, mapped network drives | Low | S | F / I |

## 3. The findings

### D-01 A very large holding batch cannot be read back (High)

**Evidence (F).** Cetox's own list of a batch is refused when it is larger than 64 MB:
`src/Cetox.Core/Actions/Holding.cs:28` `public const int MaxBytes = 64 << 20;`, `:72`
`if (text.Length > MaxBytes) return null;`, and `src/Cetox.Windows/HoldingStore.cs:255`
`if (!info.Exists || info.Length > HoldingManifest.MaxBytes) return null;`. Writing has no such limit:
`HoldingStore.Begin` (`:207-213`) and `Finish` (`:217-229`) write a list of any size and return true.
**Measured** with the real `HoldingManifest` and paths as long as a Chrome cache file: 20,000 files = 8.6 MB,
100,000 = 42.9 MB, **150,000 = 64.4 MB: `FromJson` returns null**. Longer paths reach the limit with fewer files.

**When.** One batch of about 150,000 files or more to the holding area (all Safe places ticked on a PC with several
browser profiles, big temp trees or leftover folders). The speed test stops at 20,000 files; the owner's 0.5.0 test
already had batches near that size (I for how often).

**Effect.** The batch runs and reports success, the files are on the other drive. After that `Batches()`
(`HoldingStore.cs:233-248`) skips the unreadable list: the batch is not in the holding list, "Restore this batch"
answers "Cetox could not find this batch in the holding area any more" (`CleanupPage.xaml.cs:1151-1155`), it never
expires and its space is never freed. The promise "you can restore everything for 7 days" is false for that batch.
The files can still be copied back by hand.

**R.** Remove the read limit for Cetox's own list (it is Cetox's private file), or split a big batch into several
lists before the first file moves; in any case refuse to start a batch whose list could not be read back (write,
read back, then begin). Add a test with 200,000 planned entries (Core only, fast).

### D-02 "Windows internet cache" is Safe with "Nothing lost", but can hold edited Outlook attachments (High)

**Evidence.** F: `src/Cetox.Core/Cleanup/CleanupCatalog.cs:79`
`new("internet-cache", …, CleanupRisk.Safe, [@"{LocalAppData}\Microsoft\Windows\INetCache"])`: the whole folder, no
age limit, no name filter; text `Texts.cs:892` "Nothing: downloaded again when needed." I: classic Outlook keeps
attachments opened from a mail in `INetCache\Content.Outlook\<random>\`; a user who opens an attachment, edits it
and presses Save has that work only there. Word and other Office programs keep working copies in
`INetCache\Content.Word` and `Content.MSO`.

**When.** A user with classic Outlook ticks this Safe place. The files appear in the review list among thousands of
cache files; only files open at that moment are skipped (in use).

**Effect.** Edited documents can be removed under the label "Safe / nothing lost". With the holding area they can
come back for 7 days; with "Delete permanently" they are gone.

**R.** Leave `Content.Outlook`, `Content.Word` and `Content.MSO` out of this place (a skip rule for named
sub-folders, like the temp rule), or give the place an age limit and the "check first" level. Please confirm on the
test PC that the folder exists there; add a catalog test "no Safe place contains Content.Outlook".

### D-03 Held batches on an unreachable drive vanish silently (Medium)

**Evidence (F).** `HoldingStore.cs:233-234`: `Lists().Where(…Held).Select(Locate).OfType<HoldingManifest>()`;
`Locate` (`:266-278`) returns null when no connected drive has the batch folder or the folder fails the safety
check. The page then shows `HoldingEmpty` = "Nothing is in the holding area." (`Texts.cs:1064`,
`CleanupPage.xaml.cs:1176-1178`). Recovery for an unfinished batch on such a drive waits for ever
(`HoldingStore.cs:471-472` `if (drive is null) continue;`), and while that "started" line stays open the log is
never rolled over (`:643`).

**When.** The holding drive is locked (BitLocker), missing, has a new letter on a USB bridge, or someone changed
the permissions of the account folder.

**Effect.** The user is told nothing is held while gigabytes are; no hint which drive to connect. An expired batch
there is never offered for removal.

**R.** List such batches as "on drive D:, not reachable now" with their size and date (no buttons), and say so on
the expired card. Test: a sound list for drive "Q:" appears as unreachable.

### D-04 Cetox's own lists and the action log are inside the install folder (Medium)

**Evidence.** F: the lists are in `%LOCALAPPDATA%\Cetox\holding` (`HoldingStore.cs:45-46`), the action log in
`%LOCALAPPDATA%\Cetox\actions.log` (`:633-634`), the diagnostic log in `%LOCALAPPDATA%\Cetox\diagnostics`
(`AppState.cs:125-126`). The installer id is `Cetox` (`.github/workflows/ci.yml:119` `vpk pack --packId Cetox`),
so the program is installed in `%LOCALAPPDATA%\Cetox` too. The copy of the list next to the held files "is never
read" (`HoldingStore.cs:17-18`). The only uninstall hook removes the sign-in check (`Program.cs:22`). I: Velopack
removes its whole folder on uninstall, and running Setup again may replace it.

**When.** The user uninstalls Cetox (or reinstalls it with Setup) while batches are held.

**Effect.** The held files stay on the other drive, but Cetox no longer knows them: no restore, no expiry, and the
record of every deletion is gone. `docs/TESTING.md:212` tells the tester to uninstall.

**R.** Keep the lists and the action log outside the install folder (for example `%LOCALAPPDATA%\Cetox Data`), and
on uninstall leave a short text file in each holding folder saying how to copy files back. Alternatively let Cetox
offer to adopt a batch it finds in this account's holding folder after the user confirms the list (the fingerprint
check then has to be made from the files). Please test on the test PC: hold a batch, uninstall, install, look.

### D-05 The copy that stays is checked only by existence and size (Medium)

**Evidence (F).** `src/Cetox.Core/Actions/ActionRunner.cs:150-153`: `!files.Exists(keep)` and
`files.SizeOf(kept) … != f.Size`. The file to remove is checked by size and changed time through its open handle;
the copy that stays is not checked for time or content, and `FileActions.SizeOf` follows links
(`FileActions.cs:60-64`). **Measured** with a stand-in for the file operations: kept copy with the same size but
other content and a newer time, outcome `Done`. The same holds for every file of a copied folder (its twin).
Covered by `A_duplicate_stays_when_the_copy_that_stays_was_edited_meanwhile` for a changed size only.

**When.** The review stays open while the kept copy is edited or replaced without changing its size (fixed-size
formats: databases, disk images, some pictures and save files), or the kept copy was swapped for a link.

**Effect.** "One copy always stays" (Q45 A) is then not true for the reviewed content: the only copy with the
content the user compared is removed. Permanent deletion makes it final.

**R.** Carry the kept copy's changed time in the plan (the planner has it: `DuplicateGroup.KeeperFile`, and
`FilesOf` for folders) and compare size, time and "not a link" just before acting; for "Delete permanently" hash the
kept copy again. Add the test case "same size, newer time".

### D-06 Action log gaps (Medium)

**Evidence (F).**
- Driver removal writes one line with the requested names before acting (`AdminHelper.cs:157`) and nothing after:
  which packages Windows really removed or refused is only in the window's result card, not in the log.
- The log shown in Cetox lists only `finished`, `reconciled`, `startup-off`, `startup-on`
  (`CleanupPage.xaml.cs:1281`). `driver-remove`, `recycle-check` (Windows may have deleted for good, `:945`),
  `holding-leftovers` (files left in a batch folder, `HoldingStore.cs:448`) and `recovery-failed`
  (`App.xaml.cs:156`) are written and never shown. The recovery note on screen says "The log has the details", but
  the shown log has one summary line per batch and no file names.
- Past 20 MB the log is renamed to `actions.log.1` over the previous one (`HoldingStore.cs:643-644`), and both the
  shown log and recovery read only the current file (`:657-665`). A batch of 20,000 files writes roughly 4 to 5 MB
  (I), so the record of deletions reaches back only a few large batches.

**Effect.** `docs/SECURITY.md` says "it logs every file it removes": true for files while the log is kept, not for
drivers' results, and not findable for the user inside Cetox.

**R.** Write a closing line for drivers with each outcome; show the note lines in the log view; keep more than one
old file (or roll by age), and say in the log view how far back it goes. Tests: a driver result line; a rollover
keeps the open batch and the old file.

### D-07 Restore brings back content and times only (Medium)

**Evidence (F).** `FileActions.MoveChecked` (`FileActions.cs:168-232`) reads the file's main data through the
handle, writes a new file, sets creation and write time and four attributes (`:213` read-only, hidden, system,
not-indexed). Nothing copies the file's own permissions, its extra data streams (for example the "came from the
internet" mark), encryption (EFS), compression or sparseness.

**When.** The user's own files (big old files, duplicates, leftover folders) go to the holding area and come back.
For cache files it does not matter.

**Effect (I).** A restored file takes the permissions of its folder; an encrypted file lies unencrypted in the
holding folder (protected by its permissions only) and comes back unencrypted; a downloaded program loses its
"from the internet" mark; a sparse file takes its full size on the holding drive. "You can restore everything" is
true for content, not for these properties.

**R.** Either copy streams, the security descriptor and the compressed/encrypted state (documented calls exist), or
leave such files alone with a clear reason ("has extra data Cetox cannot keep") and say in the holding text what a
restore brings back. Test: a file with an extra stream and its own permission entry, held and restored.

### D-08 Big old files in OneDrive-backed folders are counted but never offered (Medium)

**Evidence (F).** Look counts them: `CleanupProbe.cs:164-168` uses `UserFolders()` with no guard. Review drops
every file the guard refuses, without a word: `YourFilesPlanner.cs:38-41` ("never offer what would be refused
anyway") and `:47-49`. Everything below the OneDrive folder is refused (`Protection.cs:271`). Duplicates do show
such copies with a reason; big old files do not. Test `Files_in_a_protected_place_are_never_offered` confirms the
silent drop.

**When (I).** Desktop, Documents and Pictures are kept in OneDrive, which Windows 11 sets up by default with a
Microsoft account and most companies do.

**Effect.** Look says "Big files: 12 GB", Review lists nothing or far less, and nothing explains why.

**R.** Show such files in the review as "in OneDrive: Cetox never removes these" (as for duplicates), and let Look
show the removable amount apart from the protected amount.

### D-09 Risky paths without a test (Medium)

Named tests exist for most paths (see section 4). Missing (F, searched in `tests/`):
- **Real full target disk**: only the stand-in test `A_full_holding_drive_stops_the_rest_untouched`; the Windows
  mapping `IsDiskFull` (`FileActions.cs:336`) and "restore to a full C:" are never exercised.
- **Cloud-only files**: no test sets the offline or recall attributes; the skip in `CleanupMeasurer.Walk`
  (`:120`) is untested.
- **Log rollover** (`ActionLogFile.Append`, 20 MB): no test.
- **Expired list**: `HoldingExpiry.Expired` is tested; the click (`OnExpiredRemove`, "exactly the listed
  batches") and the 30-day minimum through `HoldingStore.Finish`/`KeepDays` are not.
- **Admin helper stops mid-batch** (`AdminBridge.RunAsync`, the "admin-helper-stopped" line): no test.
- **Batch far above 20,000 files** (D-01), **kept copy with the same size** (D-05).
- **Restore of chosen files** (`only`), the code exists and is never called (D-10).
- **Stop from the screen** and **restore conflict from the screen**: only below the window.
- The cross-drive tests return early without a second drive (`if (HoldDrive is null) return;`); CI asserts it has
  one, a developer PC shows them green without running them. R: mark them as skipped there.

### D-10 Restore only for a whole batch (Low)

F: the only callers pass no selection (`CleanupPage.xaml.cs:1160`, `:1220`); `HoldingStore.Restore(…, only, …)`
(`:311`) is unused and untested. FR-12 says "restore any item". To get one file back from a cache batch the user
restores all of it (CI: 20,000 files took 353.8 s to restore). R: a per-file choice in the held batch, or change the
requirement; see question 4.

### D-11 Stop is missing where work is long (Low)

F: restore and removal run without a stop token (`CleanupPage.xaml.cs:1049-1061`); the admin batch hides Stop
(`:980`); in a normal batch Stop is looked at only between files (`ActionRunner.cs:147`), and the copy loop of one
file has no check (`FileActions.cs:189-194`), so a 20 GB file must finish first while the bar counts files. The
window cannot be closed meanwhile and its message says "Press Stop" (`Texts.cs:1060`). R: a stop token for
restore/removal (between files) and inside the copy loop (the partial copy is removed, the original untouched),
progress by bytes for big files, and a close message that fits.

### D-12 One odd folder name stops a whole holding batch (Low)

F, **measured**: a file under a folder really named like a short name (`…\Temp\backup~1\a.tmp`, `IMG~2`) is
refused by the guard ("not a full, plain Windows path", `SafetyGuard.cs:79`), which is fine for that file. But the
holding list refuses the whole batch for it (`Holding.cs:57`, `HoldingStore.cs:212`), so nothing starts and the
user reads "Cetox could not prepare the holding area on D:". R: take such files out of the list at Begin (they end
as "refused" in the result) and name the real reason.

### D-13 AppData leftovers skip the "still used" check (Low)

F: `CleanupMeasurer.Leftovers` (`CleanupMeasurer.cs:384-412`) compares folder names with installed names only.
Program Files leftovers also check install locations, uninstallers, services, startup entries and running programs
(`ProgramLeftovers.cs:160`, `UsedPaths`). A program installed per user under AppData with another folder name, not
used for six months, is offered as a leftover. It is unticked, "check first" and never deleted for good, so the
harm is small. R: use the same check for AppData.

### D-14 Old drivers: in-use list fails open (Low)

F: `DriverStore.InUse` returns an empty set when Windows cannot list the devices (`DriverStore.cs:53-54`), and a
device whose property cannot be read is skipped (`:61`). Then every older package looks unused, in the review and
again in the helper. I: such a failure is rare, but removal is final. R: return "unknown" and offer no driver.

### D-15 OneDrive protection from environment variables only (Low)

F: `Protection.cs:271` reads `OneDrive`, `OneDriveConsumer`, `OneDriveCommercial`; the measurer already knows
every account's folder from the registry (`CleanupProbe.OneDriveRoots`, `:132-148`). A second work account, or a
Cetox started without these variables, leaves a OneDrive folder protected only as "personal" (ticked files can go).
R: add the registry folders to the guard; test that both sources are used.

### D-16 Crash recovery edge cases (Low)

- I: if the Cetox window dies during an admin batch, the next start works the batch out with `File.Exists` from the
  normal account (`HoldingStore.cs:480`). Inside Windows' folders a normal account often cannot see files, so files
  still there are recorded as "removed before Cetox stopped". R: for admin places write "not known".
- F: a batch whose closing log line failed is worked out again at start and its list rewritten without the removed
  empty folders (`HoldingStore.cs:482`, no `Folders`), so a later restore does not make them again.
- F: a held copy whose original was changed by its program before the next start stays in the batch folder unlisted;
  it is only mentioned in a log line that is never shown (D-06).

### D-17 Smaller points (Low)

- F/I: the holding text always says "the space on C: comes free now" (`Texts.cs:1018`). For the user's files on
  another drive it is not true, and when they are on the holding drive itself each file is copied within that drive
  and frees nothing until the batch is removed. R: word it per drive, or offer the Recycle Bin first there.
- F: two copies of a duplicate can both go when each is ticked as a "big old file" (no kept copy is named then;
  `RemovesAKeptCopy` only sees named ones, `Planning.cs:229-234`). R: warn when every copy of a found set is ticked.
- I: files on a mapped network drive are offered, then every one is left with "its real place is not the listed
  one" (`FileActions.cs:309`). R: do not offer them, or say "network drive".
- F: leftovers of removed programs may go to the Recycle Bin (`Texts.cs:990`), D-052/Q46 A says holding area only,
  30 days; the bin gives no 30 days. See question 2.

**For other reviewers (one line each):** texts: outcome reasons and log notes shown on screen are English literals
in code (`ActionRunner.cs:151`, `HoldingStore.cs:356`); cleanup: Downloads is taken as `%USERPROFILE%\Downloads`,
not Windows' own setting (`CleanupProbe.cs:101`); performance: restore is 13 times slower than hold on CI
(353.8 s against 27.1 s for 20,000 files).

## 4. What works well: keep it

- **One narrow door for every removal.** Exclusive open without following links, size and time read through the
  handle, real place compared with the listed one, delete through the same handle (`FileActions.Open`,
  `MarkDeleted`). Tested: `Links_are_never_followed`, `A_file_reached_through_a_linked_folder_is_refused_by_its_real_place`,
  `A_file_changed_after_the_review_is_left_alone`, `A_file_open_in_another_program_is_left_alone`,
  `A_file_with_hard_links_is_left_alone…`, `Files_with_paths_over_260_characters_are_held_restored_and_deleted`.
- **Copy, check, rename, then delete** with a partial name, a read-back hash and a written-through rename; restore
  uses the same path and puts back only the fingerprinted content, never over a file
  (`A_held_copy_with_other_content_is_not_put_back`, `Restoring_over_a_new_file_keeps_both_or_skips`,
  `A_file_that_already_has_the_partial_name_is_never_deleted`).
- **No log, no action**, and every file ends with exactly one outcome (`No_log_no_action_for_example_on_a_full_disk`,
  `Every_file_has_one_outcome_and_nothing_unlisted_is_touched`, `An_unexpected_error_stops_the_rest_of_the_batch`).
- **Crash recovery from the disk**, under the lock, waiting when the drive is away, deleting only its own partial
  copies (`After_a_power_cut_between_rename_and_delete…`, `A_crash_between_rename_and_delete…`,
  `A_cut_off_restore_is_worked_out_at_start…`, `Recovery_waits_when_the_holding_drive_cannot_be_reached`).
- **The guard does not trust the catalog**, and Cetox trusts only its own private list, never the copy on the
  drive (`A_list_lying_on_the_drive_is_never_read`, `A_crafted_or_damaged_list_is_refused`,
  `An_account_folder_that_is_a_link_is_refused`).
- **The plan is the reviewed list**: Safe files all listed, own files unticked, "permanent" never pre-selected or
  remembered, a plan that removes a kept copy refused twice (page and runner).
- **Empty folders only**: removed with the delete that works on an empty folder, only if part of the copy, listed
  for restore (`Only_empty_folders_of_the_copy_go_and_anything_new_keeps_its_folder`).
- **The admin helper** accepts only the hashed, approved plan inside a built-in list and finds leftovers and
  drivers again itself (`One_file_outside_the_list_refuses_the_whole_plan`, the three UI helper tests).

## 5. Product questions for the owner

1. **Windows internet cache (D-02).** A (recommended): keep it Safe but never touch the Outlook and Office
   sub-folders. Cost: small code change, a little less space freed. B: move the whole place to "check first" (not
   cleanable today). C: leave as is and change the words to say that opened attachments may be in it.
2. **Leftovers and the Recycle Bin (D-17).** A (recommended): keep what is built (holding area first, Recycle Bin
   when no holding drive exists, never permanent) and record it as a change to Q46 A. B: holding area only, as
   decided; on a PC with one drive leftovers then cannot be removed.
3. **Uninstall with files in the holding area (D-04).** A (recommended): Cetox's lists and log move outside the
   install folder and survive an uninstall; a text file in the holding folder explains manual restore. B: at
   uninstall, ask to restore or remove held batches first. C: leave as is and document it.
4. **Restore single files (D-10).** A (recommended): for 1.0, a per-file choice inside a held batch for the
   user's own files; cache batches stay whole. B: whole batches only, and FR-12 is reworded.

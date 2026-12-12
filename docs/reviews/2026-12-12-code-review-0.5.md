# Cold code review: Cetox 0.5.0 (origin/main..d1663da, src + tests + CI)

This is the helper review on the frozen commit. Two reviewers did it, neither of whom had seen the work (L-15). It was
a read-only review, because the reviewers could not build (CI builds on Windows). 0.5.0 is the first version that
removes files, so the two reviewers split the work:

- **Data safety and correctness:** can anything be removed that the user did not see listed, plus races, crashes
  and the user interface rules.
- **Security:** the threat model is another local account, a program running as the same user, or a crafted file on
  a shared or removable drive.

**Result:** two blockers, both in the holding area. Several should-fix points. All fixed before the hand-over, with a
test for each, except where noted. Fixes are in `eada70c`, and a second cold review follows on the new frozen commit.

## Findings

| # | Severity | Finding | Done |
| --- | --- | --- | --- |
| B1 | Blocker | The holding area trusted `manifest.json` on any drive (USB sticks and network drives too). Restore wrote to the path written there and read from the "held" path written there; Remove deleted it. A crafted list could put a program into the Startup folder, or move a private file into a folder another account can read. | Fixed. Cetox's own list per batch lives in `%LOCALAPPDATA%\Cetox\holding` and is the only one trusted; the copy on the drive is never read. Held places are worked out again from the batch folder and the original path. Every list is checked strictly (batch id pattern, drive, plain paths by the guard's rules, no file twice, sizes, size limit 64 MB). A SHA-256 per file is noted at holding, and a copy is put back only if it matches. Tests: crafted and damaged lists (Core), a list lying on the drive is never read, the "held" path in the list is ignored, a swapped copy is not put back (Windows). |
| B2 | Blocker | `X:\Cetox Holding` inherited the drive's permissions, so other accounts could read held caches and crash dumps, swap held files, pre-create the folder, or restore and remove other accounts' batches. | Fixed. There is one folder per account, `X:\Cetox Holding\<account SID>`, made with protected permissions (account, SYSTEM, Administrators). Before every use Cetox checks that the drive is NTFS, that there is no link on the way, and that the owner is the account (or Administrators/SYSTEM). Tests: the permissions and owner of the folder; a folder that is a link is refused. |
| S1 | Should-fix | A damaged list (a `null` entry, missing fields) threw, which broke the holding section; a huge list was read whole. | Fixed by the strict checks of B1. Lists over 64 MB are not read; one bad list only skips that batch. Tests in Core. |
| S2 | Should-fix | The test-only `--sandbox` option worked in the released exe through a shortcut. | Fixed. It needs `CETOX_UI_TEST=1` in the process environment and a folder inside the user's own temporary folder, as well as the marker file. |
| 1 | Should-fix (raised as blocker) | The result of saving a batch's list at the end was ignored. A failed save left the batch invisible, and Undo did nothing without a word. | Fixed. Lists are saved with three tries. A failed save is shown on the result card. At the next start, a list left "holding" is set right from the disk. Undo says when it cannot find the batch. Test: a list never finished is set right at start. |
| 2 | Should-fix | Restore and Remove did not check that their log line was written. | Fixed. Without the line nothing is done, and the user sees "Nothing was removed: Cetox could not write its action log first". Test with a log that cannot be written. |
| 3 | Should-fix | Same as B1 and B2 (the data-safety reviewer's view). | See B1 and B2. |
| 4 | Should-fix (plausible) | After a power cut the rename to the held name could be lost while the delete of the original was kept; recovery then deleted the only good copy. Cut-off restores were never worked out. | Fixed. The rename is written through to the disk (`MoveFileEx` with `MOVEFILE_WRITE_THROUGH`) before the original is deleted. Recovery deletes a partial copy only while its source exists, and finishes the rename when the source is gone and the copy is complete. Cut-off restores and removals are worked out at start (Cetox's own leftover names only). Tests for both. |
| 5 | Should-fix | A changed drive letter made held files impossible to restore, and Remove counted missing files as removed. | Fixed. The batch is looked for on the other fixed drives and the list follows. Remove reports "was already gone from the holding area" and keeps a changed copy held. Tests for both. |
| 6 | Should-fix (plausible) | Recycle Bin: the "no Recycle Bin" group policy was ignored; Windows' question could appear behind the window; a permanent delete Windows asked about was recorded as Recycle Bin. | Fixed. The policy is read (HKCU and HKLM), and the shell call is owned by the Cetox window. The bin's item count is compared before and after a batch: a shortfall is shown and logged. Test for the policy. |
| 7 | Should-fix | `MoveChecked` deleted an existing file that happened to have the partial name. | Fixed. Only a partial copy the call made itself is deleted. Test. |
| 8 | Nit | Two Cetox windows could interfere (the second one reconciled the first one's running batch). | Fixed. An action lock (a file opened without sharing) is taken by batches, restores, removals and recovery at start. The second window says so. Test. |
| 9 | Nit | Links were checked only up to the place folder; a substituted drive passed the text check. | Fixed. After opening, the file's real place (`GetFinalPathNameByHandle`) must be the listed one (short names expanded). Test with a linked folder. |
| 10 | Nit | Read-only files always failed; closing the window during a batch was allowed; "remember my choice" save result ignored; restore through a new junction. | Read-only fixed (`FileDispositionInfoEx`, attributes kept on restore; test). The window now stays open while working. "Remember my choice": left as is (it only affects the next pre-selection, never what is removed). Restore through a junction: the restore target is not opened through links and never overwrites. Left as is, noted. |
| — | Nit | `SHGetKnownFolderPath` memory not freed on failure. | Fixed. |
| — | Nit | Disconnected network drives could make listing slow. | Fixed by B1: only fixed, non-USB drives are searched. |
| — | Nit | GitHub Actions pinned by tag, not by commit. | Open. Hardening only; for a later version. |

## Known limits after the fixes

- **Another account can still block a batch.** On a shared drive, an account that created `X:\Cetox Holding` first
  owns that shared folder. It could rename another account's folder away, which makes that account's batch vanish
  from Cetox. It cannot read the folder or change what is inside. Cetox notices that the folder or the link is wrong
  and refuses to use it.
- **The holding lists are lost if `%LOCALAPPDATA%` is lost.** If the user's private app folder is lost (for example
  after reinstalling Windows), Cetox no longer lists those batches. The files stay in the account's folder and can be
  found there by hand, with the copy of the list next to them.
- **Not automated:** a real full disk, a real power cut, Windows 10 and 150 % scaling.

## Second round (fixes at aa1d0af, new cold reviewer)

The verdict was **no blocker**: B1 and B2 hold for the threat model. Six should-fix points and some nits were
found. All are fixed, with tests, except where noted.

| # | Severity | Finding | Done |
| --- | --- | --- | --- |
| 1 | Should-fix | Recovery at start, with the holding drive unreachable (locked, not mounted yet, new letter), called the held files "removed" and deleted Cetox's own list. A cut-off restore was closed for good. | Fixed. Recovery first looks for the batch (also under a new letter). If the drive cannot be reached, nothing is concluded, the list stays, and no closing line is written, so the next start tries again. Test. |
| 2 | Should-fix | A stray file in a batch folder kept a fully restored batch listed for ever, and a "holding" list was settled at every start. | Fixed. When no file is held any more, the list always goes. Cetox's own leftovers (list copy, partial copies) are deleted. Anything else stays where it is and is written to the log ("holding-leftovers"). Test. |
| 3 | Should-fix (plausible, security) | The account folder was checked once at the start of a batch. Another account owning `X:\Cetox Holding` could swap it for a junction in the middle of the batch. | Fixed. The account folder is held open during the batch without allowing rename or delete (`HoldingStore.Start` / `Pin`) and checked again. Every partial copy's real place is checked through its handle before anything is written. Test: the folder cannot be renamed during a batch. |
| 4 | Should-fix | Recovery at start could take minutes before the window appeared: each folder was listed once per file, and all of it ran before the window. | Fixed. Recovery runs after the window is shown, under the lock. Each folder is listed once. The search for cut-off restores and removals now goes through the log once (it used to compare every line with every later line). |
| 5 | Should-fix | An unexpected error during recovery left Cetox running with no window. | Fixed. The window opens first; any error is written to the log ("recovery-failed"), and the next start tries again. |
| 6 | Should-fix | Listing could rewrite a list without the lock (two windows). | Fixed. Listing only reads; a new drive letter is saved when a restore, removal or recovery writes the list under the lock. Test. |
| — | Nit | A crash between the rename and the delete left a complete held copy that was never shown. | Fixed. At start the held copy is deleted only if its content equals the original's; otherwise both stay. Test. |
| — | Nit | `Check` looked only at the owner. | Fixed. The folder's permissions must also be its own (not inherited) and open only to the account, SYSTEM and Administrators. Test. |
| — | Nit | The lock could stay taken if an error happened before the batch started. | Fixed. It is released in `finally` however the action ends. |
| — | Nit | Holding tests passed silently on a PC without a second drive. | Fixed for CI: a test fails on CI when the runner has no second fixed drive. |
| — | Nit | The holding list was read twice per refresh. | Fixed (read once). |
| — | Nit | A complete partial copy whose original is gone is adopted at start without a content check. | Kept on purpose. With the written-through rename, this case means "the rename was lost but the delete of the original was kept". The copy was already compared with the original before the rename, so dropping it would lose the only copy. |
| — | Nit | Write-through may not apply to a plain rename on the same drive. | Noted. The rename is between folders of the same holding drive; NTFS logs renames before the original on the other drive is deleted. Not changed. |
| — | Nit | The UI test should prove the sandbox is active before acting. | Already covered: it checks "200 files" (the generated set) before pressing the action button. If the sandbox were refused, the runner's real folders would give another count and the test would stop there. |
| — | Nit | When the log is over 20 MB with an unfinished batch, each new line re-reads the whole log. | Open; rare (only above 20 MB). Next version. |

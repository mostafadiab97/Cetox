# Code review 0.12.0 (cold helper review, 2026-12-21)

A helper that had not seen the work read `v0.12` (diff from `main` `b10158f`): the honesty fixes, the holding area
(found again after an uninstall, unreachable batches, file lists, encryption warning, notes), the update lock, the
log reserve, one window per account and the solid bar. Code read; Core built. No blockers. The found-again trust checks
were judged sound: a planted or altered copy beside the files cannot make Cetox overwrite or remove anything outside
the batch, because held places are worked out again, restores never overwrite and run with the user's own rights.

| # | Severity | Finding | Fix |
| --- | --- | --- | --- |
| 1 | Should-fix | The update kept the action lock when installing (not downloading) failed: no cleaning possible until Cetox closed | The lock is let go on any failure; test |
| 2 | Should-fix | During an update download, cleaning said "another window is working" | Its own sentence while downloading |
| 3 | Should-fix | "Cannot be reached" also covered a removed or unsafe folder on a drive that is there, said "nothing is lost", and stayed for ever | Two cases with their own words; "Forget these batches" (log first, nothing on disk touched); tests |
| 4 | Should-fix | A stale copy beside the files (left by a link, a failed delete, a lost update) could bring back files already restored or removed; a damaged own list could be replaced by the copy | The copy goes first when a batch is dropped; only files really there with their size are taken; any list file counts as known; test |
| 5 | Should-fix | "Show files" kept its old spoken name; the file list used the button's name | The name follows; the list has its own name |
| 6 | Should-fix | The found-again test claimed more than it proved | Tests for held places ignored, wrong batch, a batch still being held, a stale copy, a changed file refused at restore; docs say "damaged or stale" |
| 7 | Nit | The reserve given up by a restore or removal was said only after the next cleaning and not made again | Said and made again after restore and removal too |
| 8 | Nit | A buffered log write could leave the line pending after a failure (written twice after the retry) | Unbuffered append, so trimming back works |
| 9 | Nit | A found-again log line that could not be written went unsaid | Diagnostic line |
| 10 | Nit | A second start waited 3 s; the sign-in check still wrote the history beside an open window; a stale hand-over file could start a scan | 0.5 s wait (the closing window lets go at once); the check does nothing then; the hand-over file is cleared at start |
| 11 | Nit | One helper sentence outside Texts; a doubled doc comment | Moved to Texts; comments fixed |

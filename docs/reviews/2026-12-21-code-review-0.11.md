# Code review 0.11.0 (cold helper review, 2026-12-21)

A helper that had not seen the work read `v0.11` at `5798c1b` (diff from `d4f7be0`): copied folders (finding, choice,
removal of empty folders, restore), the diagnostic log and its masked copy, the user release notes and their check,
the update banner, the colours and the floating Clean up bar. Code read; findings 1, 3, 4 and 5 confirmed by running
small programs against Cetox.Core. No blockers: no way was found for a file the user did not tick, or the copy that
stays, to be removed.

| # | Severity | Finding | Fix |
| --- | --- | --- | --- |
| 1 | Should-fix | Copied-folder sets could overlap (a copy inside folders that hold only it): space counted twice, ticks clash | A folder inside or above a found copy is never offered again; test |
| 2 | Should-fix | Recycle Bin way reported an empty folder removed even when the shell failed (it checked for a file) | Empty folders are no longer recycled (see 3) |
| 3 | Should-fix | Recycle Bin way: a file made between the empty check and the shell call would go unlisted | Every way removes empty folders with the delete that fails on a folder that is not empty |
| 4 | Should-fix | Log file names used the PC's calendar (Persian, Arabic, Thai): logs deleted or never pruned | Invariant date in file names; test in three calendars |
| 5 | Should-fix | Masked copy leaked: apostrophes in quoted paths, unquoted paths with spaces, forward slashes, the user name inside words, deep AppData names (mail profiles) | Each case fixed and tested; e-mail addresses hidden too |
| 6 | Should-fix | Group numbers of single files and copied folders could meet past 1,000 groups | Copied folders use negative numbers |
| 7 | Should-fix | A review of only copied folders said "nothing found"; an empty list made a maximum throw | Copied folders count; no maximum of nothing |
| 8 | Should-fix | Keyboard focus could sit behind the floating bar (WCAG 2.4.11) | A focused item behind the bar is scrolled above it |
| 9 | Should-fix | No real-disk test of the Recycle Bin way, an empty sub-folder after a restore, a file added later, a link | Windows tests for each |
| 10 | Nit | Empty folders never shown (not in the kept copy, or made later) could be removed | Only folders that held planned files or whose twin is in the kept copy |
| 11 | Nit | A folder that stays because something new appeared had no note | A diagnostic line for each folder that stays |
| 12 | Nit | The copy's title was written in code | In Texts |

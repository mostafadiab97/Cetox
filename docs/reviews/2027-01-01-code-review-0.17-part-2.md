# Helper review of 0.17.0, part 2 (2027-01-01)

A fresh helper read the change after part 1, up to `198af1b` (the faults of the blind test, "Check first" places), without running it.
No way was found to remove a file that was not listed and ticked, and no certain leak of personal data. Fourteen points, none high. Each fix
had its test first, except where the last column says so:

| # | Weight | Point | Fix | Test |
| --- | --- | --- | --- | --- |
| 1 | Medium | A file that may be gone (Recycle Bin lost it, the administrator helper stopped) was called "Left alone by Cetox" under "Nothing was removed" (NEV-06) | An own line "Gone or not known" and the heading "Please check the result"; the Recycle Bin's own refusal counts as Windows' | Core |
| 2 | Medium | An error after some files had moved was headed "Nothing was removed" | Headed "Stopped" | Core |
| 3 | Medium | Closed folders in Documents, Downloads and OneDrive were not mentioned for old downloads, big old files, duplicates and leftovers (LOK-05) | Counted there too | Windows (the shared walk); the rows themselves: none |
| 4 | Medium | A clock that started years back deleted the history of free space and memory | Later days stay when they are the majority, and are ignored while the clock is behind | Core |
| 5 | Low | A hard end while the first file of a folder was copied back left the folder dated as if in use (LOK-08) | The folder gets the date back that Cetox left | Windows |
| 6 | Low | A damaged settings file was not said when the check at sign-in met it first | A small marker file beside the settings, removed once it is said | Windows |
| 7 | Low | A place for administrators with closed folders only was shown as empty | "Not readable", and the words name the administrator review | Windows |
| 8 | Low | After a hard end in a restore, a held file that had vanished was called "back in place" | Checked; otherwise "missing" | Windows |
| 9 | Low | The line about a broken-off cleaning did not add up | Says how many are no longer there | Core |
| 10 | Low | That line was lost when a later step of the start failed | Shown directly after the recovery | none |
| 11 | Low | Old downloads in a cloud folder vanished without a word | The row stays and says how many are left alone | Windows (the count); the row: none |
| 12 | Low | Folders were offered as copies although one held something Cetox could not look at | Not offered | Windows |
| 13 | Low | A number above 32 bits was "not a code" instead of "not known" | Said as not known | Core |
| 14 | Low | One test passed silently when a link could not be made | It fails on the build machine now | – |

Left open: tests that need a second drive still pass silently on a PC without one (the build machine has one). Limit of 4: when the clock is
only some weeks back and most days are earlier than it, the few later days are still dropped.

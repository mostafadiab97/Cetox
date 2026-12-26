# Helper review of 0.13.0 (2026-12-21)

An independent helper read the changes of `v0.13` against `main` (`24fa533`), without changing anything. 11 points;
all were fixed before hand-over (commit `80b13be`), with tests where a test can show it.

| # | Kind | Point | Fix |
|---|---|---|---|
| 1 | Privacy | The action log, now also in the text report, hid only the user folder, user and PC name: a work OneDrive's company, other accounts' folders, the account number (SID) and file names got through | Both reports hide the log like "Copy diagnostic log" (`HealthReport.MaskLog`); other accounts' folder names are hidden too; test with all four |
| 2 | Bug | Folders on a network drive were checked on the window's thread: a home folder on an unreachable server froze Look | Checked in the background (`ShowAwayAsync`) |
| 3 | Words | The result's tick showed beside a warning ("may have deleted permanently", log incomplete) | Tick only when every file and folder went, the log is complete and no warning line is shown |
| 4 | Words | Counts in the log and the review headers used the PC's region format (R-04 incomplete) | English format there too |
| 5 | Words | The holding-area line said "on another drive", untrue when files are held on their own drive | "in the holding area on one of your drives" |
| 6 | Words | After "Copy" or a failed "Report on GitHub" the crash notice lost the "GitHub is public" line | Kept in both |
| 7 | Words | Windows status said "Press Refresh" under a button named "Look again"; a test allowed it | Its own sentence; the test allows only Running apps now |
| 8 | Bug | The low-space button started a new look behind an open review | Only switches to Clean up while a review or a cleaning is open |
| 9 | Speed | The whole action log was read on the window's thread at every report refresh | Read in the background when Report collects, cached |
| 10 | Tests | Missing: program folders as "still there", the test drive's removal, log hiding, Help on every page (plan F-09) | Windows test for the user's Programs folder, removal checked, log-hiding test, **Help for this page** with a UI test on every page |
| 11 | Nits | Two misplaced summaries, "CPU" outside Texts.cs, "could not be read" for an empty status, "owner/." accepted | All fixed; tests for "owner/." and "owner/.." |

## Second helper review: the inbox 61–69 and Q60 work (2026-12-22)

The same helper read the changes after `7d38eab`. Nothing could remove a file the user did not see listed, and nothing
selects "Delete permanently" for the user. 11 points, all fixed (commit `30bb79a`):

| # | Kind | Point | Fix |
|---|---|---|---|
| 1 | Privacy | A comment in the new daily workflow named a time zone and place | Replaced by UTC; checked that no other file holds it (the sessions status files are handled by their chats) |
| 2 | Safety | Judging the ways on the ticked files lost D-060: the encrypted-source pre-selection was worked out before anything was ticked and never again | Until the user picks a way, the pre-selection and its reason follow every tick (D-060 first); after that only ways that no longer fit are switched off |
| 3 | Bug | The copy that stays of a duplicate group was not among the drives whose Recycle Bin was read | Added |
| 4 | Bug/Words | The byte comparison ignored Stop; an unreadable copy was called "not the same" | Stops at Stop; "could not be read to compare it" |
| 5 | Safety | An implementation without the comparison treated copies as identical | The default answers "not known", so the file stays |
| 6 | Safety | The size check left out the copied folders' folders that the final list names | Room reserved for them |
| 7 | Words | "Tick fewer places" cannot help when one place alone is too large | Recycle Bin first; one place can be too large |
| 8 | Words | "(in the copied folder above)" was read out but not shown | Shown too |
| 9 | Words | Overview was green when part of the status could not be read | Own card "part could not be read" |
| 10 | Nit | Workflow checkouts kept credentials; who is notified on failure | `persist-credentials: false`; comment corrected |
| 11 | Nit | A summary comment above the wrong type | Moved |

The screen test then found that the website pictures were no longer made: writing a bar's value to re-lay it out
failed. The fill is now set the way the bar sets it (value never written), and a failed picture writes its reason.

## Third helper review: the owner's fixes, inbox 70–77 (2026-12-26)

Read by an independent helper (commit `a681a06`). No way found for the history copy to cost a user a file. 10 points, all
fixed; points 1 and 2 were also found by the new screen tests on CI.

| # | Kind | Point | Fix |
|---|---|---|---|
| 1 | Bug | The warning card pushed the action button and Back out of a small window | The ways scroll in the height that is left; the buttons stay in view (screen test at 820 × 560) |
| 2 | Test/look | The Review button in the bar stood 8 px short of the bar's inner edge | Margin removed: both right edges line up |
| 3 | Safety | A log copy over 20 MB was not brought back | Comes back whatever its size (test with 24 MB) |
| 4 | Words | With three drives the card could call an encrypted drive unencrypted | It names the drive the pre-selection was about |
| 5 | Safety | One missed write stopped the copy: after a reinstall "stopped in the middle" could be said wrongly | The next line makes up for missed ones; a batch's own keep time is read from the list beside the files |
| 6 | Words | The Recycle Bin was advised when it had no room | Only advised when it can be chosen |
| 7 | Privacy | That the log's copy stays after uninstalling was only in the checklist | Said under the log in Cetox and in `docs/SECURITY.md` |
| 8 | Words | A locked BitLocker drive was left out of Windows status | Listed as "could not be read" |
| 9 | Test | The sign-in test left a real setting changed | Put back afterwards |
| 10 | Nit | A comment above the wrong method | Moved |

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

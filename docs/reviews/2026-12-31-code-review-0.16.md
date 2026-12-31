# Helper review of 0.16.0 (2026-12-31)

One helper read the whole difference between 0.15.0 and `v0.16` without being told the author's conclusions. It found no
safety check lost or weakened. 13 points, all fixed before the hand-over.

| # | Point | Fix |
|---|---|---|
| 1 | "Code 39" from Device Manager was explained as a Windows error | Said to be a Device Manager code; test COD-03 |
| 2 | A pasted message of several lines lost its code | Lines are joined; screen test with a real Ctrl+V |
| 3 | The Example PC's Clean up page stayed empty | Its look runs beside the window, like the real one |
| 4 | "Try again without" a firewall | Only a VPN is paused; "Keep the firewall on" |
| 5 | "The memory is enough" with 14 of 29 days nearly full | "Enough on most days"; more memory helps only on days like those |
| 6 | "C: and D:" called full when one is | The full letter is named; test HWA-03 |
| 7 | Two colons in the advice lines of the reports | One; same test |
| 8 | The release note promised more than the code does | "One damaged number" |
| 9 | "Could not be saved" was covered by "Checking…" | The message stays |
| 10 | Steps that only Windows 11 has | Both versions named |
| 11 | "Uninstall the old version" for shared parts | "Often there is nothing to do"; shared parts are left alone |
| 12 | A report after a change of the duplicate size left duplicates out silently | The report says so |
| 13 | Two log objects possible at start | One, whichever thread asks first |

Not covered by the helper: anything running on Windows, Velopack's own code, the PDF layout.

## Second part: new layout of Clean up, log files, Space, sign-in check (2026-12-31)

A helper read the difference `b868516..0d98bdf` and tried the log in a small program of its own. No way to lose a user's file and no lost safety
check found. Twelve points, all fixed:

1. Cards said "nothing found" for places not looked at yet (NEV-06): now "looking…" or "not looked yet".
2. The line after a large batch read the whole log three times: the log is now put aside beside the work, right after the batch.
3. Checklist: "Files" was asked for after the only batch had been restored.
4. A second look closed the category the user had open: it stays while it holds something.
5. Narrow window: Stop and the result of a restore could be scrolled out of view: they stand below the scrolling part.
6. A look started from Overview could leave an empty category open.
7. Older log files stayed away after a reinstall if a line was written before the check at start.
8. A log that could not be read for a moment counted as one without an unfinished batch (NEV-09): now it is left where it is.
9. The first view of Report read all log files on the window's thread.
10. Home and End inside the list changed the category.
11. The second copy could take a line whose write then failed: it takes only what is surely on the disk.
12. The card's Restore did not say what happens when a file with the same name is there again: its hint says it.

Found by the screen tests on Windows, not by the helper: after a second look, or while the review was open, screen readers kept an old picture
of the places and of "Ticked" (fixed in the page, `TellReaders`). The website picture left the side panel in its narrow form (fixed).

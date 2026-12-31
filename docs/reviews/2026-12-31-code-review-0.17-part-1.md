# Helper review of 0.17.0, part 1 (2026-12-31)

A fresh helper read the change from 0.16.0 to `0ddf279` (map, startup sources, group 8), without running it. "Check first" places (CHK) are not in it.
No way was found to delete a file that was not listed and approved. Six points, all confirmed in the code and fixed:

| # | Weight | Point | Fix | Test |
| --- | --- | --- | --- | --- |
| 1 | High | Names of scheduled tasks can hold the account, the PC or an account number, and stood unmasked in both reports (NEV-07) | Startup names go through the same mask as the logs | Core; fault in `break-rules` |
| 2 | Medium | A reader that answered after its 20 seconds gave this old answer to the next look (NEV-06) | A late answer is thrown away | Core |
| 3 | Medium | Comparing a duplicate with its kept copy could download a copy that became online-only | Such a file is not opened; the duplicate stays | Windows; fault |
| 4 | Low | One unreadable entry of a cloud program hid all after it from the guard | Each entry on its own; in doubt the user's own folders are protected, as for OneDrive | Windows |
| 5 | Low | "Your files" places behind a link were counted, though the action would refuse them | Left out and named in the line for folders elsewhere | by the shared check only (`IsElsewhere`) |
| 6 | Low | A linked place was missing from the reports | Named in both | Core |

Limit: only cloud programs that register their folder with Windows are known to Cetox. Whether Google Drive does was not checked.

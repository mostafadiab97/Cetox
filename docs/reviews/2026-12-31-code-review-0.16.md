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

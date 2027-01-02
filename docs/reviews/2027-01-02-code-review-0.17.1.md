# Helper review of 0.17.1 (2027-01-02)

A fresh helper read the change "a large holding cleaning in parts" (HLD-12) without running it. **No way was found to lose, overwrite or silently delete a file, or to lose
sight of a held one.** Found were wrong counts after a hard end and one wrong folder date.

| # | Weight | Finding | Done |
| --- | --- | --- | --- |
| 1 | medium | After a cut-off restore, a folder's date that a program had left could be taken for Cetox's own and set back (LOK-08) | Fixed, fault on purpose |
| 2 | medium | Removing for good wrote its log line part by part: a hard end between two parts was not said, or counted too low (ACT-06) | Fixed: all lines first, as in a restore |
| 3 | medium | A part that was done, its list gone but its closing line missing, was left out of the count | Fixed; test seen failing |
| 4 | low | After 0.17.0 saved the first part, messages were split or counted wrong | Fixed; test seen failing |
| 5 | low | The room for lists was guessed too low for names beyond plain English (WAY-09) | Fixed, test |
| 6 | low | The reason was hidden when the Recycle Bin did not fit either | Fixed, test |
| 7 | low | A second hard end during recovery gave a too low count | Fixed; test seen failing |
| 8 | low | The whole log is read again in the background after every part | Fixed: read line by line, never whole in memory |
| 9 | low | "Forget" and "found again" wrote one shown line per part | Fixed |

Also left: a crash after very many "(restored)" copies in one folder makes the recovery slow.

**Found by the tests before the review:** after an unknown error the next part went on. Now nothing runs after it (test and fault).

## Second part: the fixes of the second blind test (DUP-08, DUP-11, SPC-03, ACT-08, APP-01, CHK-02)

A fresh helper read the change and ran small trials. Nothing found that loses a file in normal use.

| # | Finding | What was done |
|---|---|---|
| 1 | After the action button the page stayed live until the comparison had ended: Back or a tick could come between | Fixed: the plan is fixed and the work is on screen first |
| 2 | One startup entry for everyone that is gone stopped the whole job, and was not called gone | Fixed: it is named, the others go on |
| 3 | Documents such as "Passwords.xlsx" and folders such as "My Notes" were missed | Fixed: words count in folder names too, and in documents; a program's "release notes" do not |
| 4 | The warning went away without a word when a file could not be compared | Fixed: it says so |
| 5 | The names were judged again for every file (6 s for 300,000 files) | Fixed: each folder name once |
| 6 | The words for Program Files leftovers did not say what is lost | Fixed |
| 7 | `history.json` could grow with many scanned folders | Fixed: small folders are kept for the four folders scanned last |

Left on purpose: most apps built on a browser keep a database, so their folders are no longer offered as leftovers. That is the price of "in doubt it is not offered".

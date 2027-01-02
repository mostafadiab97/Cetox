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

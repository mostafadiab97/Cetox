# Helper review of 0.15.0 (2026-12-31)

An independent helper read the changes of `v0.15` (`3b493d3`) against `main`, without changing anything: no High finding, no way
for a file to go that was not on screen. All points were handled before hand-over.

| # | Kind | Point | Fix |
| --- | --- | --- | --- |
| M1 | Bug | With the OneDrive folder being a link to another drive, the one shared walk found nothing in Documents inside it | A linked root never stands for the folders inside it; test |
| M2 | Privacy | "Hide names" took a folder "John.Doe" for a file and showed ".doe"; the account number stayed in Recycle Bin paths | Folders are known as folders; the number is hidden in every path; tests |
| M3 | Words | SECURITY.md said every shipped part has a fingerprint; the .NET runtime and the packing tool have none | Said so |
| L1 | Build | A proprietary package with a notices file quoting MIT passed as MIT | Only its own licence file counts; test |
| L2 | Build | Private words with "." or "_" were never found | Looked for as they stand; test |
| L3 | Bug | One file name with a broken character blocked every administrator cleaning | Such a file is left out of the list; test |
| L4 | Words | "Hide names" also hid `C:\Users`, `pagefile.sys` and times in brackets | They stay readable; tests |
| L5 | Silent | "Open folder" said nothing when the folder was gone | Says so |
| L6 | Bug | After a failed save, the newest history could be dropped while Cetox is open | Not read again until a save works |
| L7 | Build | The check for the licence file in the package could fail by chance | Fixed |
| L8 | Words | Two inexact sentences in SECURITY.md | Corrected |

## Second pass, after the owner's 0.14.0 test (`0c7ad55`)

| # | Kind | Point | Fix |
| --- | --- | --- | --- |
| 1 | Safety | A closed leftover folder whose files were ticked one by one looked unticked, and all its files were in the plan | The folder's box follows its files; screen test |
| 2 | Bug | After one failed read of the history file nothing was saved until the next start | Read again next time |
| 3 | Safety | After a crash, a date a program gave a folder could be taken for Cetox's own | Such a date is never put back |
| 4 | Privacy | "Hide names": copied and leftover folders with a dot, and the account number of work accounts | Hidden; tests |
| 5 | Words | "Left alone: n folders" was missing when nothing else was found | Shown |
| 6 | Build | A proprietary licence quoting MIT further down passed | Only a real MIT text counts; tests |
| 7 | Known | Two batches from one folder: restoring the first leaves the folder "in use" for a day | Safe side, left as it is |
| 8 | Silent | Files left off the administrator's list were not mentioned | Said with their number |

Missing tests named by the first pass: the half-hour limit now has one (with a shorter wait). Still without a test: the helper dying
in the middle of a batch, and a real Windows prompt (the build machine shows none).

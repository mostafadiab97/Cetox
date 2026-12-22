# Second review of 0.11.0 (2026-12-22)

The same frozen commit (`d44ab63`) and brief as `../2026-12-21-project-review.md`, reviewed again by Opus 5.6 (128 findings)
and Fable 5.2 (102). Grouped by topic, the three runs name 137 topics; **53 were not in the first review** and are listed
here so that the close-out plan can take them in. Reports: `opus-5.6/` and `fable-5.2/`. The two security reports are not
published here; their points are in the Dev inbox. Severities are the reviewers' own. The Project Lead checked about 18
claims in the code; the rest need checking before they are fixed.

| Topic | Opus 5.6 | Fable 5.2 |
| --- | --- | --- |
| leftovers: used-by-Windows check | - | D-13 |
| 64 MB list | D-02 R-03 S-01 | D-01 P-01 |
| Outlook INetCache | D-04 | D-02 |
| OneDrive counted, never offered | - | D-08 R-06 |
| short-name folder | - | D-12 |
| failed read = nothing found | D-17 | D-14 |
| OneDrive by env var | D-16 | D-15 |
| ways judged on offered | D-01 | - |
| connected files | D-03 | - |
| copied folder files unlisted | D-06 | - |
| crash, original reappears | D-07 | D-16 |
| cut-off log line | D-12 R-13 | - |
| long paths to bin | D-22 | - |
| partial copy cleaned | D-23 | - |
| crash late in restore | D-24 | - |
| sign-in repoint | R-16 | X-04 |
| antivirus rule unchecked | - | X-10 |
| privacy check skipped | X-02 | - |
| update self-installs | X-09 | - |
| pipe client | X-10 | - |
| false Fine | R-02 | R-04 |
| blocked prompt stuck | R-06 | R-05 |
| sign-in check on sleep | - | R-08 |
| real-PC tests | R-12 | R-09 |
| Smart App Control | - | R-10 |
| UI-thread reads | P-04 | R-13 S-05 |
| last update too fresh | R-17 | - |
| no tick box, no reason | F-11 | F-06 |
| one-drive PC | F-04 | F-05 |
| prompt twice | F-03 | F-08 |
| Keep this one off screen | F-22 | F-09 |
| settings on About | F-24 U-14 | F-17 |
| nothing-to-look while reading | U-01 | F-18 |
| startup help | F-19 | F-23 |
| then deleting | F-10 U-04 | - |
| tick all | F-13 | - |
| card dropped | F-25 | - |
| review no scroll | U-05 | U-03 |
| live regions | U-07 | - |
| focus placement | U-08 | - |
| tile values | U-09 | - |
| website bars | U-13 | - |
| progress full | U-15 | - |
| space key | U-17 | - |
| open folder idle | U-21 | - |
| look walks 4x | - | P-05 |
| machine-dependent tests | T-06 | T-05 |
| no analysers | - | T-06 |
| example PC in product | - | S-06 |
| locked wait | P-01 | - |
| buffer | P-05 | - |
| self-test cannot fail | T-07 | - |
| Notepad | T-09 | - |

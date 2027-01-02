# Requirements (draft 2, 2026-12-31)

What Cetox must do, written so that someone who has never seen the code can test it. Rebuilt on 2026-12-31 from the decisions,
the change notes, the checklists and the owner's messages, **not from the code** (D-079). The writer (Project Lead) had read
parts of the code before; the blind tester is asked to report every entry that sounds like code instead of a need.

- **Source:** `D-` decision, `v0.x` change notes of that version, `T-`/`L-` technical decision or lesson.
- **By:** **O** the owner decided it or reported it; **T** a technical choice or a review fix the owner was told about.
- IDs never change. A dropped entry stays, marked dropped with the reason. FR- and NFR- are the goals of 2026-12-07; the
  entries below them say exactly what that means.
- A test names the entry it proves (`NEV-05`). An entry without a test is a known gap, not a detail.

## What must never happen (approved by the owner, D-078)

| ID | Never | Source | By |
| --- | --- | --- | --- |
| NEV-01 | A file goes that the user did not approve and could not see listed | D-008, v0.5.0 | O |
| NEV-02 | The last copy of a duplicate goes, unless the user ticked every copy himself in a list of single files and was warned (DUP-11) | D-052, D-090 | O |
| NEV-03 | A restore overwrites a file that is there | v0.5.0 | T |
| NEV-04 | A held file is lost or comes back damaged | v0.5.0, D-061 | O |
| NEV-05 | A file meant for the Recycle Bin is deleted for good without a word | v0.5.0, D-044 | T |
| NEV-06 | Cetox says "done" or "fine" when that is not true or not known | T-001, v0.13.0 | O |
| NEV-07 | Names, paths, accounts or the PC name leak in a copied report or log | P-002, D-040 | O |
| NEV-08 | Cetox goes online without being asked | D-015, D-009 | O |
| NEV-09 | An update or a crash loses files or leaves work half done unsaid | v0.5.0, v0.12.0 | T |
| NEV-10 | Administrator rights are used for more than the approved list, or Cetox sees a password | D-008, D-056 | O |

## Goals

| ID | Goal | Source |
| --- | --- | --- |
| FR-01 | Show where disk space goes, per drive or folder | D-004 |
| FR-02 | Free space, early warning at a chosen level, space history | D-005 |
| FR-03 | Startup apps, with what each is | D-004 |
| FR-04 | Heavy running apps right now | D-004 |
| FR-05 | Disk health | D-004 |
| FR-06 | Uptime, pending restart, crash history, battery, antivirus | D-007 |
| FR-07 | Honest hardware advice (HWA), since 0.16.0 | D-007, D-081 |
| FR-08 | Find what could be cleaned | D-004 |
| FR-09 | Explain each item in plain words with a risk level; no single score | T-001 |
| FR-10 | Look, review, approval, action, in this order | D-008 |
| FR-11 | The user chooses: holding area, Recycle Bin or permanent | O-004, P-001 |
| FR-12 | Holding area with restore, kept days and a log | O-004, D-040 |
| FR-13 | Show the space really gained | v0.5.0 |
| FR-14 | Startup apps off and on, close heavy apps, with undo | D-004 |
| FR-15 | Duplicates, big old files, leftovers of removed programs | v0.9.0 |
| FR-16 | Administrator items through one Windows prompt per approved batch, or a note for IT | D-006, D-008 |
| FR-17 | Windows settings: official switches only, with undo | O-005 |
| FR-18 | Copyable report and self-test | v0.1.0 |
| FR-19 | Problems Windows recorded, in plain words | D-014 |
| FR-20 | Status of security, updates, sign-in, network, devices | D-014, D-015 |
| FR-21 | "Explain this error code" box (COD). since 0.16.0 | D-014, D-081 |
| FR-22 | Report ready for an IT ticket | D-014 |
| NFR-01 | Windows 10 and 11, installed per user, useful without administrator rights; a portable version | D-006 |
| NFR-02 | Never lose user data | NEV-01 to 05 |
| NFR-03 | Nothing about the user or the PC is sent anywhere | P-002, D-009 |
| NFR-04 | No personal data in the repository | P-002, D-021 |
| NFR-05 | Only free libraries with permissive licences | D-010 |
| NFR-06 | Keyboard, screen reader, contrast, light and dark; checked automatically | D-024 |
| NFR-07 | English; every text in one file per language; ready for right to left | O-007, D-046 |
| NFR-08 | About 1 million files on a 500 GB SSD scanned in at most 10 minutes on the build machine | D-011 |
| NFR-09 | No ads, no scare messages, no background work unless the user turns it on | D-003 |

## Look (Clean up)

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| LOK-01 | change nothing while it looks; it only measures | D-008, v0.3.0 | O |
| LOK-02 | show each place with size, risk in words (safe, check first, your files, needs admin) and what removing it costs | v0.3.0 | T |
| LOK-03 | never count or offer passwords, sign-ins, cookies, history or bookmarks as browser cache | v0.3.0 | T |
| LOK-04 | never offer attachments opened in Outlook or Office's own document copies as internet cache | v0.13.0 | T |
| LOK-05 | say in words that a place could not be read, never show it as empty; this also holds for a folder inside a place: it is left alone and counted, and the page and the result say how many | v0.10.0, D-087 | O |
| LOK-06 | give every place that holds something and has no tick box a reason, and Windows' own way where there is one | D-059, v0.12.0 | O |
| LOK-07 | leave a temporary sub-folder alone as a whole if anything in it changed in the last 24 hours or it is named after a running program | D-052 | O |
| LOK-08 | find restored files again at the next look, and say how many folders it left alone because they are in use; also after a hard end in the middle of holding or restoring | owner's 0.14.0 test, v0.15.0, D-087 | O |
| LOK-09 | leave folders on a network drive alone and name them in one line | v0.13.0 | T |
| LOK-10 | stop when Stop is pressed, and say so on screen at once | owner's 0.14.0 test | O |
| LOK-11 | tick only places marked Safe with "Tick all Safe places" | v0.14.0 | T |
| LOK-12 | show at all times what is ticked in every category, how much it is, and Review: a card in the side panel (until 0.15.0 a bar at the bottom); it covers nothing; in a narrow window the two cards under the list are equally high, and no higher than the fuller one needs | D-084, inbox 150, owner's 0.10.0 and 0.11.0 tests | O |
| LOK-13 | show the four categories as cards with their size and number of ticks; a click or the arrow keys show only that category's places below; ticks in the others stay | D-084 | O |
| LOK-14 | show the first places of a look without scrolling in a window of the usual size; explanations of the page stand in its help | D-084 | O |
| LOK-15 | cut no sentence off: a line that is too long wraps | owner's 0.15.0 test | O |

## Review and approval

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| REV-01 | list every file that would go before anything happens; the list can be saved as text and then holds every file | v0.5.0 | T |
| REV-02 | touch nothing outside that list | v0.5.0 | T |
| REV-03 | leave a file alone that changed after the list was made, and say so; judged by size and changed date (`docs/SECURITY.md`) | v0.5.0, D-087 | T |
| REV-04 | clean with "Safe" places ticked by the user; the user's own files each have a tick box and none is ticked by Cetox | D-040, D-052 | O |
| REV-05 | show a copied or leftover folder as one row with number of files and size, closed at first; one click shows every file; ticks and "Keep this one" work while closed | D-076 | O |
| REV-06 | go back from Review to the same place with the same ticks; Esc does the same as Back | v0.10.0, v0.14.0 | O |
| REV-07 | say on the button exactly what will happen, with size and drive | v0.5.0 | T |
| REV-08 | use small signs in the rows of the review (open, close, keep), each with a word or a hint and a name for screen readers | owner's 0.15.0 test | O |
| REV-09 | show the review on a screen of its own, with Back; the side panel of Clean up only leads to it | D-084 | O |

## The three ways

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| WAY-01 | pre-select the holding area on a fixed drive other than the Windows drive when one has room | D-040 | O |
| WAY-02 | otherwise pre-select the Recycle Bin and say why | D-040 | O |
| WAY-03 | never pre-select or remember "delete permanently"; when nothing safe fits, select nothing and explain; this also holds for administrator places, where it can be the only way | D-044, D-088, v0.5.0 | O |
| WAY-04 | offer the Recycle Bin only when the files fit next to what is in it already | v0.5.0 | T |
| WAY-05 | judge the ways on what is ticked now, again at every tick; with nothing ticked no way is called too small | v0.13.0 | T |
| WAY-06 | warn with a warning icon when files from an encrypted drive would be held on an unencrypted one; the user's own files: Recycle Bin pre-selected; temporary files: holding area stays selected | D-060, D-068 | O |
| WAY-07 | respect the rule of a company that switches the Recycle Bin off, and name that rule as the reason | v0.5.0, D-087 | T |
| WAY-08 | say that the space comes free only when the Recycle Bin is emptied, and open the bin with one button | v0.14.0 | T |
| WAY-09 | offer a way only when it can work for everything ticked now, whatever the number of files; a way that cannot is switched off in the review with its reason, never first after the button | owner's 0.17.0 test | O |

## Doing it, and the result

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| ACT-01 | write the whole list to its log first; without that line nothing is touched | v0.5.0 | T |
| ACT-02 | skip a file in use, try again briefly, never close or force a program for it | L-03 | T |
| ACT-03 | say what was done, what was left alone and why, and the space really gained | v0.5.0, v0.5.1 | O |
| ACT-11 | stop cleanly when Windows shuts down or signs the user out during a cleaning or restore: finish the file, write the result to the log, hold nothing up | review R-12 | T |
| ACT-04 | show at once that Stop was pressed; what was moved stays moved and is counted, the rest stays where it was | owner's 0.14.0 test | O |
| ACT-05 | survive a full drive: every file is where it was or safely held, and the result says so | L-04, v0.14.0 | T |
| ACT-06 | never close by itself during a restore or removal; if it ever ends unexpectedly, say so in the first window after the next start, whatever page it shows: a cleaning, a restore or a removal, when it began, and how many files are still held | owner's 0.5.0 test, D-087 | O |
| ACT-07 | never follow a link or junction to another place | v0.5.0 | T |
| ACT-08 | handle paths over 260 characters and names in every script; names Windows itself cannot handle (a dot or a space at the end) are left out of every list, and counted with the reason; on Space too they are never called "could not be read" | v0.9.0, D-087 | O |
| ACT-09 | keep a log of every cleaning, restore and removal that can be read and copied, also after an uninstall and new install | owner's 0.5.1 and 0.12.0 tests | O |
| ACT-10 | need no more than half a second for its own log lines in a cleaning or restore, also when the log is large | owner's 0.15.0 test | T |

## Holding area

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| HLD-01 | check the held copy against the original before the original goes | v0.5.0 | T |
| HLD-02 | put back exactly the file it held, with its dates; refuse a held copy that was changed | v0.5.0 | T |
| HLD-03 | let the user choose "keep both" or "leave it held" when a file with that name is there | v0.5.0 | T |
| HLD-04 | keep batches 7 days by default, 30 days at least for leftovers of programs whatever is chosen on About | D-040, D-052, D-087 | O |
| HLD-05 | list expired batches when it opens and remove them only after a click | D-040 | O |
| HLD-06 | show the files of a batch, restore all or only ticked ones, and ask before removing for good | v0.12.0 | T |
| HLD-07 | find held batches again after an uninstall and new install, and when the drive letter changed | D-061, v0.5.0 | O |
| HLD-08 | say that batches lie on a drive that cannot be reached, never "nothing is held" | v0.12.0 | T |
| HLD-09 | work out after a crash or power cut what happened, say it, and still restore every held file | v0.5.0, v0.14.0 | T |
| HLD-10 | keep held files closed to other accounts of the PC | v0.5.0 | T |
| HLD-11 | show the holding area on Clean up without scrolling: a card in the side panel (until 0.15.0 at the top of the page) | D-084 | O |
| HLD-12 | hold, show and restore at least 300,000 files with long paths in one go, shown as one batch; HLD-01, HLD-02 and HLD-09 hold for each of them; batches of older versions stay readable, and Cetox 0.17.0 still shows and restores every file held this way | owner's 0.17.0 test | T |

## Duplicates, big old files, leftovers

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| DUP-01 | call files duplicates only when their content is the same | v0.3.0 | T |
| DUP-02 | find a copied folder whole, small files and sub-folders included | owner's 0.10.0 test | O |
| DUP-03 | keep the copy in Documents, Pictures, Music or Videos by default, otherwise the oldest | D-052 | O |
| DUP-04 | let "Keep this one" choose any copy; the others can then be ticked | owner's 0.9.0 test | O |
| DUP-05 | compare again just before a copy goes; if the kept copy is gone, changed or unreadable, the file stays; files whose own kept copy is fine go on | v0.13.0, D-087 | T |
| DUP-06 | never remove a file in OneDrive or in a Windows or program folder, and say so on its line | owner's 0.9.0 test | O |
| DUP-07 | say when it stopped comparing at its reading limit | v0.14.0 | T |
| DUP-08 | never call a folder a leftover that belongs to an installed or Store app, or looks as if it held a person's own data: saved games, passwords, mail, notes or databases, judged by the names of its files and folders too, in AppData and in Program Files; in doubt it is not offered. A leftover is a folder in the user's AppData of at least 100 MB, unchanged for half a year, whose name fits no installed or Store app and from which nothing starts or runs | v0.13.0, D-087 | T |
| DUP-09 | send leftovers to the holding area or the Recycle Bin, never straight to permanent deletion | D-052 | O |

## Administrator actions

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| ADM-01 | do everything else without administrator rights | D-006 | O |
| ADM-02 | use Windows' own prompt, once per approved cleaning; a standard account can enter an administrator there | D-008, D-056, v0.15.0 | O |
| ADM-03 | change nothing when the answer is No, and offer a note for IT | D-056 | O |
| ADM-04 | remove exactly the approved list and only places from its fixed list | v0.9.0 | T |
| ADM-05 | offer an old driver only when a newer one replaced it and no device uses it | v0.9.0 | T |
| ADM-06 | explain Windows.old and open Windows' own page for it | D-052 | O |

## Startup, running apps, Windows settings

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| APP-01 | turn a startup app off and on with Windows' own switch, so Windows' settings show the same; with Undo; an entry that is gone meanwhile is named as gone, never counted as turned off or on | v0.9.0 | T |
| APP-02 | close an app only the way its X does, never by force; offer to start it again | D-052 | O |
| APP-05 | show the startup apps as Windows has them, also after a change in Task Manager while Cetox is open: read again when the page or the window comes to the front; ticks, the selected row and the keyboard stay where they were | owner's 0.16.0 test | O |
| APP-04 | say in one line what a startup app it knows is for and whether it can go; say nothing about the others, never guess | FR-03, second review F-19 | T |
| APP-03 | list Store apps and scheduled tasks that start at sign-in too; where Windows has no official switch for other programs, open Windows' own page | D-082, FR-03 | O |
| WIN-01 | switch animations and tips with one click and Undo that puts back what was there | D-052, owner's 0.9.0 test | O |
| WIN-02 | show power mode and background permission and open Windows' own page for them | D-054 | O |
| WIN-03 | leave a setting alone that the organization set, and say so | O-005 | O |

## Status, space and warnings

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| STA-01 | say "could not be read" for anything it could not read: neither "fine" nor "a problem" | D-015, v0.13.0 | O |
| STA-02 | show antivirus, firewall, encryption of every fixed drive, TPM and Secure Boot; off or out of date is never "fine" | D-014, v0.13.0 | O |
| STA-03 | show disk health, battery wear and devices with problems; a failing disk is a problem | D-007 | O |
| STA-04 | name which disk an error is about, and not count a Store app that was open as a failed Windows update | owner's 0.2.0 report | O |
| STA-05 | give advice about restarting only when it applies | owner's 0.2.0 report | O |
| STA-06 | contact the network only after "Check network" is pressed | D-015 | O |
| STA-07 | show facts on Overview, no verdict and no score; at most three cards worth a look | D-028, T-001 | O |
| SPC-01 | scan a drive or folder again as often as wanted; Stop says the sizes cover only what was scanned | owner's 0.1.0 test | O |
| SPC-02 | count online-only OneDrive files as taking no space, and links only once | v0.1.0 | T |
| SPC-03 | keep free space per day and show what grew between two scans of a folder by at least 100 MB, with the true number; where the size before is not known exactly, say "at least" | v0.3.0 | T |
| SPC-04 | use a new warning level at once | owner's 0.3.0 test | O |
| SPC-05 | check at sign-in only when switched on; open only below the chosen level and 30 GB, or below 5 GB; say why; "Remind me in 7 days" | D-066 | O |
| SPC-06 | show the sign-in check on About as Windows has it, also after a change in Task Manager while Cetox is open; the same name in Cetox and in Task Manager | owner's 0.15.0 test | O |
| SPC-07 | name the selected folder on the button that opens it ("Open Videos"), beside the list of folders; without a selection the button is off | owner's 0.15.0 test | O |

## Report, logs and privacy

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| REP-01 | make the report complete whatever pages were opened before; the PDF and the text hold the same | v0.13.0 | T |
| REP-02 | hide the user name, other accounts, the company and the PC name; the PC name only when ticked, off each time | P-002, D-065 | O |
| REP-03 | hide file names, the user's own folder names and server names when "Hide file and folder names" is ticked; Windows and program folders stay visible | D-080 (replaces D-035) | O |
| REP-04 | copy the diagnostic log with paths, names, accounts and e-mail addresses hidden | v0.11.0 | O |
| REP-05 | copy with each button only its own text | owner's 0.1.0 test | O |
| REP-06 | offer both ways to report a problem (copy the details to send them yourself, or open a prepared report on GitHub), and say that GitHub is public | D-063, D-087 | O |

## Updates, installing, window

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| UPD-01 | look for updates at start only if the user said yes; looking downloads no update, it only fetches the small list of versions | D-048, D-087 | O |
| UPD-02 | download and install only after "Update and restart"; closing or starting Cetox never installs | D-048, v0.13.0 | O |
| UPD-03 | ask a separate question before an older version | D-048 | O |
| UPD-04 | not update while a cleaning, restore or removal runs, in any window | v0.12.0 | T |
| UPD-05 | show the new version in one line; "What's new" holds short notes for users, nothing internal | owner's 0.10.0 test | O |
| UPD-06 | keep settings, held files and the log through an update | v0.14.0 | T |
| UPD-07 | answer a check for updates within 20 seconds, or say that it could not check; show from the click on that it is checking | owner's message, 2026-12-31 | O |
| WND-01 | open where it was last closed, same size and full-screen state, always reachable; the first time and from the sign-in check on the main display | D-072 | O |
| WND-02 | have one window per account; a second start brings the first one forward | v0.12.0 | T |
| WND-03 | follow Windows' light and dark while open, or the mode chosen in the menu, and remember it | owner's 0.4.0 test | O |
| WND-04 | show the hand over things that can be clicked and nowhere else | D-051 | O |
| WND-05 | keep every text at a contrast of at least 4.5 : 1, and use Windows' colours in high contrast | D-043 | O |
| WND-06 | show an important warning with an icon in a card of its own, not only as a line of text | D-068 | O |
| WND-07 | work with the keyboard alone, with a visible focus | v0.13.0 | T |
| WND-08 | show numbers and dates in English format whatever the region | v0.13.0 | T |
| WND-09 | keep "How Cetox works" on About, one line per step | D-071 | O |
| WND-10 | show a blinking text cursor only where the user can type; text that can only be copied shows none | owner's message, 2026-12-31 | O |
| WND-11 | do the same with F5 as with the page's own button Look, Look again, Scan or Refresh, and say so in the page's help; nothing where the button is not there or off | review U-19 | T |
| WND-12 | tick and untick the row the keyboard is on with the space bar, in every list with tick boxes | second review U-17 | T |

## New before 1.0 (D-081): tests come first

| ID | Cetox must | Source | By |
| --- | --- | --- | --- |
| CHK-01 | offer "Check first" places for removal with a tick box each, never ticked by Cetox and never part of "Tick all Safe places" | D-081, D-059 | O |
| CHK-02 | say before the tick what removing such a place costs (new downloads, slower first start, an app to close), and whether a person's own work can lie in it; for the guessed leftovers too | FR-09, owner's 0.17.0 test | T |
| CHK-03 | offer old downloads file by file, none ticked, with the age and size of each | D-081, D-052 | O |
| CHK-04 | use the same review, three ways, log and restore for both as for everything else (REV, WAY, ACT, HLD) | FR-10 | T |
| DUP-10 | let the user choose from which size single duplicates are listed (1, 5, 10 or 50 MB; 10 at first), remember it, and say the chosen size on the page | D-081, P-001 | O |
| DUP-11 | warn in a card with an icon when the user ticked every copy of the same content in a list of single files ("Old downloads", "Big old files"): name the files and say that no copy stays that Cetox knows of; the button stays on, in all three ways. Same size first, then the content; it never slows a tick, says so while it still compares, and never calls files identical that it could not compare, but says that it could not. "Duplicate files" keeps one copy always, also when both places are ticked, and only for that place the review promises it | D-090 | T |
| COD-01 | explain a typed or pasted Windows error code, in the forms 0x80070005, 80070005, -2147024891 and 5: what it means and what to do next | D-014, D-081 | O |
| COD-02 | do it without going online | FR-21 | O |
| COD-03 | say plainly that it does not know a code, never guess | NEV-06 | T |
| HWA-01 | advise more memory only from what it measured on several different days, and show the numbers | D-007, D-081 | O |
| HWA-02 | say "not enough measured yet" until then; measure only while Cetox is open or by the sign-in check the user switched on | NFR-09 | T |
| HWA-03 | advise about a slow or worn drive from its type, its health and how full it is, with the reason; several pieces of advice may stand for one drive | D-007 | O |
| HWA-04 | name no brand or shop; give no advice whose own value could not be read, and say what could not be read | D-003, STA-01 | T |
| MAP-01 | show a scanned drive or folder as a map: the bigger the area, the bigger the folder; the numbers are the same as in the list | D-030, D-081 | O |
| MAP-02 | open a folder in the map with a click and with the keyboard; the list stays as the other view and gives a screen reader the same facts | NFR-06 | T |

## Not promised now

Arabic (postponed, D-046) · code signing (D-067) · registry cleaning, RAM boost, driver updates, health score (never, T-001).

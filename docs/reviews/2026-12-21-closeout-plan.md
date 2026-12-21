# Close-out plan: every review point to a version (2026-12-21)

Owner's decision Q58 B (D-062): versions stay 0.x until **every** finding of the whole-project review
(`2026-12-21-project-review.md`, 99 findings) and every known open item is closed; then 1.0.0 is published straight
away, with no colleague round. This plan puts each one in a version, in the Project Lead's group order, with the test
that closes it. Each version is a grouped release with at most 10 checklist steps. A finding is closed when its fix and
its test are on `main` and the owner's checklist passed.

Answers already given: Q55 A (D-059) words promise only what exists; Q56 A (D-060) encrypted → unencrypted holding
drive: warn and pre-select the Recycle Bin; Q57 A (D-061) a copy of the holding list beside the held files, checked
before use, so a reinstalled Cetox finds the batches. Owner's settings: `main` ruleset and private vulnerability
reporting are on (X-01 part, X-02 part). Immutable releases: checked by the Dev team; `vpk upload github` 1.2.161
makes a draft, uploads, then publishes, so it works with them (inbox 56). The owner can switch it on.

Legend: **Test** names the automatic test (U unit, W Windows, S screen) or **M** a manual checklist step.

## 0.12.0 — honesty, data safety, reliability (groups 2 and 3, item 52)

| ID | Fix | Test |
| --- | --- | --- |
| F-01 | Every Clean up row without a tick box says why in one line and offers Windows' own way where one exists (Recycle Bin, OneDrive "Free up space", Storage settings); `CleanupActNote` corrected. Website lines go to Brand (D-059: words only) | U: every place either plannable or has a reason; S: no row without either |
| F-02 | Overview texts name what exists ("Turn off the ones you don't need on Startup apps", "Tick them on Clean up") | U: no text says "later version" or "comes later" |
| F-03, U-01 | Admin and driver review: ways that don't apply are hidden, one sentence says why only permanent removal is possible; no stale or empty label | S: every visible way has a name; the admin review shows one way and its reason |
| F-04 | README: three lines for users (what it is, download, website), no version number | M (read on GitHub) |
| F-08 | Error message without "changed nothing"; points to Clean up → Show log; Copy details; About says where to send problems | U: text; S: crash banner words |
| F-11, D-01, R-03 | Update refused while a cleaning, restore or removal runs (the action lock); the banner shows download progress | U: the rule in the update flow; S: test offer during a sandbox cleaning shows the refusal |
| F-14 | About: "sends nothing about you or your PC; goes online only for the two things you allow". Website "red warnings" line to Brand | U: text |
| F-18 | `docs/TESTING.md` "Where things are" rewritten (logs, holding folder after uninstall); the diagnostic copy says "paths shortened, names hidden; check before sending" | M (read) |
| X-02 | `docs/SECURITY.md`: the two cases Cetox goes online; reporting button now on | M (read) |
| D-14 | Holding text names the drives that get space; a holding drive is not offered for files already on it | U |
| R-01 | D-061: a checked copy of the holding list beside the held files; at start, batches with a copy but no list are found and shown again (restore and remove work) | W: make a batch, delete the index, a new store finds it; M: hold, uninstall, reinstall, restore |
| D-02 | Batches on a drive that can't be reached are shown as "N batches on D: cannot be reached now" | W: a list whose drive does not exist |
| D-03 | "Show files" per held batch; "Restore selected"; the expired card names each batch it removes | U/S: files listed, one file restored |
| D-04 | D-060: file from an encrypted drive held on an unencrypted one: a warning in the review, the Recycle Bin pre-selected for those files | U: the rule with fake drive facts |
| D-05, R-02 | 8 MB reserve beside the log; given up when a log write fails for lack of space, retried once, said on the result; holding message names the real cause | U: fake log failing until the reserve is freed; W: reserve made and released |
| D-06 | Recovery failure shown as a notice; in-app log shows recovery, leftovers, driver and restore notes; "list not saved" after restore/remove said | U: log summary; W: restore with an unwritable list |
| D-07 | Driver removal outcome written to the log (closing line per package) and shown in the in-app log | U: closing line; W next to the driver test |
| R-08 | One Cetox per account: a second start brings the first window to the front (passes `--scan`); `--watch` with a window open only records | S: start twice, one window |
| U-05 (item 52) | Clean up bar solid (`Card`), still floating with its shadow; sides aligned with the cards | S: screenshots Light and Dark |

## 0.13.0 — usability (group 4) and the remaining Medium findings of these areas

| ID | Fix | Test |
| --- | --- | --- |
| D-08 | Leftovers: Store and portable apps known; a folder used by a program that is still there is never called a leftover | W: Store app and portable app folders |
| F-05 | A full C: leads to Clean up (low-space card, Space page link) | S |
| F-06, U-04 | Review list shows file names first, folder second, no cut names | S |
| F-07 | One fitting error sentence per place (12 places); update errors named as such | U: no reuse of the measuring sentence outside measuring |
| F-09 | Short guide: a Help link per page to an in-app text, the same text on the website (Brand) | S: every page has Help |
| F-10 | The report for IT is complete whatever pages were opened; text and PDF the same; memory facts | U: report from a cold start |
| F-12 | Standard account: the note for IT offered before the password prompt; 0.10.0 step 8 tested by hand | M (standard account) |
| R-04 | Dates and numbers in English sentences use one fixed format | U: Hijri, Buddhist and German settings |
| R-05 | Mapped network and substituted drives are not walked; said in one line | W: a substituted drive |
| U-02 | Space page scrolls; results get the room | S: small window |
| U-03 | Startup and Running tables: no cut columns; ellipsis and tooltip | S |
| U-06 | Visible keyboard focus on ticked boxes, radios, Dark | S: focus pictures |
| U-07 | High contrast: selected rows, drop-downs, bars, disabled state visible (with 0.2 #13 hover) | S: high-contrast pictures |
| U-08 | Result screen: summary first, failures below | S |
| Brand | Three website pictures from the Example PC (Clean up with a selection, Startup apps with Undo, PDF cover) | S: F12 pictures |

## 0.14.0 — speed and tests (group 5)

| ID | Fix | Test |
| --- | --- | --- |
| P-01 | Duplicate search once per Look, cached for the review | U: one search per Look |
| P-02 | The 20 GB limit said on screen | U |
| P-03, R-06, D-13 | Restore and removal stoppable, window closable after a stop; restore faster (one pass); Stop inside a big file | W: stop half-way; P: 20,000 files time limit |
| T-01 | Screen and Windows tests fail (not pass) when their program is missing, except in the unit step, which skips them by name | CI: count of skipped tests printed |
| T-02, R-13 | Speed tests for duplicates and copied folders, restore time limit, NFR-08 scan target; peak memory printed | P |
| T-07 | Speed-test steps show their failure; hold/restore test shorter | CI |
| U-09 | Screen tests at a small window, 150 % scaling and high contrast | S |
| D-09 | Tests for cloud-only files, log rotation, a full disk (small virtual disk on the runner), Recycle Bin edge cases | W |
| D-10 | The copy that stays is checked by fingerprint, not size only | U/W |
| D-11 | Recovery after an administrator batch never logs "removed" for files it can't see | U |
| R-07 | Install → update → older version → uninstall run on CI | CI job |
| 0.4 #4, #12 | Regression test for "Overview follows the warning level"; quick facts off the window thread | U, S |
| Power loss | Screen test ends Cetox hard in the middle of a batch; restart lists everything | S |

## 0.15.0 — security hardening (group 6)

| ID | Fix | Test |
| --- | --- | --- |
| X-01 | Immutable releases switched on by the owner (checked above) | M (owner) |
| X-03 | Helper proof of approval (the list's fingerprint is shown in the elevation reason; SECURITY.md worded exactly) | W |
| X-04, T-03 | Package versions pinned, lock files, actions pinned by commit, Dependabot advisories | CI |
| X-05 | Crash details, Copy log and the PDF's log use the diagnostic mask | U |
| X-06 | "Open folder" opens the folder itself (explorer.exe with the full path), never a bare name | W |
| X-07 | Privacy check: no guessable word list; covers the missing places | CI |
| X-08 | "Hide file names" also hides folder and server names (0.3 #15) | U |
| X-09 | Update errors shown in plain words; raw message only in the masked diagnostic log | U |
| X-10 | Helper re-checks every field and rule on the elevated side | W |
| X-11 | Third-party notices for all libraries, shipped with the program | CI: notices file in the package |
| X-12 | Release tag made on the built commit | CI |
| T-05 | The never-do hook and its tests in the repository (the owner switches it on) | node test |
| T-06 | Installer kept until the release job ran | CI |
| Accepted risks | Per-user install and standard-account risks reworded with X-03 | M (read) |

## 0.16.0 — structure and documents (group 7)

| ID | Fix | Test |
| --- | --- | --- |
| S-01 | Reasons as keys in Core, words in Texts (Arabic-ready) | U: no English reason outside Texts |
| S-02 | `CleanupPage` split: rules into Core with unit tests | U |
| S-03 | Headless runs write their error | U |
| S-04 | `OnUndo` buttons come back after an error; the log read off the window thread | S |
| S-05 | Font sizes and spacings from the theme | U: no typed sizes in pages |
| P-04 | Progress throttled; plan and log lines bounded | U |
| T-04 | ARCHITECTURE (14 parts), ONBOARDING, AGENT-WORKFLOW brought up to date | M (read) |

## 0.17.0 — polish (group 8, all remaining Low)

| ID | Fix |
| --- | --- |
| D-12 | Action log keeps more history; the app reads older files too |
| D-15 | Other sync folders (iCloud, Dropbox, Google Drive) treated like OneDrive; a file that became cloud-only is skipped |
| D-16 | A held file without a fingerprint can be restored after a warning |
| D-17 | Junctioned Temp or AppData: one clear reason |
| R-09 | Moved Downloads found as Windows' known folder |
| R-10 | A start error before the window shows a message, never an invisible process |
| R-11 | Hung status readers end; one odd error blanks only its line |
| R-12 | Shutdown or sign-out during a batch stops cleanly |
| R-14 | Free-space history noted daily while Cetox stays open |
| R-15 | BitLocker for every drive, update titles in any language, hot-fix dates, PDF font fallback |
| U-10 … U-21 | The twelve Low UI points (scroll corners, button stretch, width rules, rounded review list, neutral colours, disabled look, drop-down outline, tile and "What grew" clipping, keyboard shortcuts, scroll bars, small inconsistencies) |
| F-13 | One word for one thing across the app |
| F-15 | Windows status wording |
| F-16 | Report and PDF details |
| F-17 | "Done" page heading and layout |

Each 0.17.0 point gets a unit or screen test where it changes behaviour, and a screenshot where it changes looks.

## Older open items

| Item | Where |
| --- | --- |
| 0.1 #3 b, 0.2 #16 | Decided (D-022, D-032): closed |
| 0.1 #11, 0.2 #8 | Kept by decision (Velopack log stays local; antivirus heuristics): closed |
| 0.2 #13 high-contrast hover | 0.13.0 with U-07 |
| 0.3 #15 folder names with "hide file names" | 0.15.0 with X-08 |
| 0.4 #4, #12 | 0.14.0 |
| 0.5 actions pinned by tag | 0.15.0 with X-04 |
| 0.9, 0.10 accepted risks | 0.15.0 with X-03 |
| 0.10.0 step 8 (administrator password) | 0.13.0 with F-12 (manual) |
| Untested: Windows 10, 150 %, full disk, power loss | 0.14.0 (CI) plus one manual step for Windows 10 if a PC is at hand |
| Website wording (F-01, F-03, F-14 website parts) | Brand and the Project Lead (the Dev team does not touch `website/`) |

## 1.0.0

When 0.17.0 has passed and nothing above is open: version 1.0.0 with only the version number and user notes changed,
published straight away (D-062).

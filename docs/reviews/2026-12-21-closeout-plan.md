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
| **Done on `v0.14`:** P-01 | Duplicate search once per Look, cached for the review | U: one search per Look |
| **Done on `v0.14`:** P-02 | The 20 GB limit said on screen | U |
| **Done on `v0.14`:** P-03, R-06, D-13 | Restore and removal stoppable, window closable after a stop; (restore keeps its full check; the tests show the drive, not the check, sets the time); Stop inside a big file | W: stop half-way; P: 20,000 files time limit |
| **Done on `v0.14`:** T-01 | Screen and Windows tests fail (not pass) when their program is missing, except in the unit step, which skips them by name | CI: count of skipped tests printed |
| **Done on `v0.14`:** T-02, R-13 | Speed tests for duplicates and copied folders, restore time limit, NFR-08 scan target; peak memory printed | P |
| **Done on `v0.14`:** T-07 | Speed-test steps show their failure; hold/restore test shorter | CI |
| **Done on `v0.14`:** U-09 | Screen tests at a small window, 150 % scaling and high contrast | S |
| **Done on `v0.14`:** D-09 | Tests for cloud-only files, log rotation, a full disk (small virtual disk on the runner), Recycle Bin edge cases | W |
| D-10 | Done early in 0.13.0 (inbox 64): byte-for-byte comparison just before the other copy goes | U |
| D-11 | Recovery after an administrator batch never logs "removed" for files it can't see | U |
| **Done on `v0.14`:** R-07 | Install → update → older version → uninstall run on CI | CI job |
| 0.4 #4, #12 | Regression test for "Overview follows the warning level"; quick facts off the window thread | U, S |
| **Done on `v0.14`:** Power loss | Screen test ends Cetox hard in the middle of a batch; restart lists everything | S |

## 0.15.0 — security hardening (group 6)

| ID | Fix | Test |
| --- | --- | --- |
| **Done (owner):** X-01 | Immutable releases switched on by the owner (checked above) | M (owner) |
| **Done on `v0.15`:** X-03 | Helper proof of approval (Windows' prompt cannot show a text of ours, so instead: the helper runs only files it listed itself; SECURITY.md worded exactly) | W |
| **Done on `v0.15`:** X-04, T-03 | Package versions pinned, lock files, actions pinned by commit, Dependabot advisories | CI |
| **Done on `v0.15`:** X-05 | Crash details, Copy log and the PDF's log use the diagnostic mask | U |
| **Done on `v0.15`:** X-06 | "Open folder" opens the folder itself (explorer.exe with the full path), never a bare name | W |
| **Done on `v0.15`, except that the old hash list goes once the owner has made the secret `CETOX_PRIVATE_WORDS`:** X-07 | Privacy check: no guessable word list; covers the missing places | CI |
| **Done on `v0.15`:** X-08 | "Hide file names" also hides folder and server names (0.3 #15) | U |
| **Done on `v0.15`:** X-09 | Update errors shown in plain words; raw message only in the masked diagnostic log | U |
| **Done on `v0.15`:** X-10 | Helper re-checks every field and rule on the elevated side | W |
| **Done on `v0.15`:** X-11 | Third-party notices for all libraries, shipped with the program | CI: notices file in the package |
| **Done on `v0.15`:** X-12 | Release tag made on the built commit | CI |
| **Done on `main` (D-069, D-074):** T-05 | The never-do hook and its tests in the repository (the owner switches it on) | node test |
| **Done on `v0.15`:** T-06 | Installer kept until the release job ran | CI |
| **Done on `v0.15`:** Accepted risks | Per-user install and standard-account risks reworded with X-03 | M (read) |

## 0.16.0 — structure and documents (group 7)

| ID | Fix | Test |
| --- | --- | --- |
| **Done on `v0.16`:** S-01 | Reasons as keys in Core, words in Texts (Arabic-ready) | U: no English reason outside Texts |
| **Done on `v0.16`:** S-02 | `CleanupPage` split: rules into Core with unit tests | U |
| **Done on `v0.16`:** S-03 | Headless runs write their error | U |
| **Done on `v0.16`:** S-04 | `OnUndo` buttons come back after an error; the log read off the window thread | S |
| **Done on `v0.16`:** S-05 | Font sizes and spacings from the theme (widths and heights of single elements stay typed) | U: no typed sizes in pages |
| **Done on `v0.16`:** P-04 | Progress throttled; plan and log lines bounded | U |
| **Done on `v0.16`:** T-04 | ARCHITECTURE (14 parts), ONBOARDING, AGENT-WORKFLOW brought up to date | M (read) |

## 0.17.0 — polish (group 8, all remaining Low)

| ID | Fix |
| --- | --- |
| **Built on `v0.17`:** D-12 | Action log keeps more history; the app reads older files too |
| **Built on `v0.17`:** D-15 | Other sync folders (iCloud, Dropbox, Google Drive) treated like OneDrive; a file that became cloud-only is skipped |
| D-16 | Dropped (inbox 121): it would contradict HLD-02, a held file without a fingerprint is not put back |
| **Built on `v0.17`:** D-17 | Junctioned Temp or AppData: one clear reason |
| **Built on `v0.17`:** R-09 | Moved Downloads found as Windows' known folder |
| **Built on `v0.17`:** R-10 | A start error before the window shows a message, never an invisible process |
| **Built on `v0.17`:** R-11 | Hung status readers end; one odd error blanks only its line |
| **Built on `v0.17`:** R-12 | Shutdown or sign-out during a batch stops cleanly |
| **Built on `v0.17`:** R-14 | Free-space history noted daily, only while Cetox is open (NFR-09) |
| **Built on `v0.17`:** R-15 | BitLocker for every drive, update titles in any language, hot-fix dates, PDF font fallback |
| **Built on `v0.17`:** U-10 … U-21 | The twelve Low UI points (scroll corners, button stretch, width rules, rounded review list, neutral colours, disabled look, drop-down outline, tile and "What grew" clipping, keyboard shortcuts, scroll bars, small inconsistencies) |
| **Built on `v0.17`:** F-13 | One word for one thing across the app |
| **Built on `v0.17`:** F-15 | Windows status wording |
| **Built on `v0.17`:** F-16 | Report and PDF details |
| **Built on `v0.17`:** F-17 | "Done" page heading and layout |

Each 0.17.0 point gets a unit or screen test where it changes behaviour, and a screenshot where it changes looks.

## Second review (2026-12-22): the 53 new topics (inbox 65)

`2026-12-22-second-review/README.md` lists 53 topics the first review did not have. Each is placed below. IDs: **O**
= Opus 5.6 report, **F** = Fable 5.2 report (their own numbering, not the first review's). **Holds?**: *yes* = the
Dev team found the cause in the 0.13 code; *yes (PL)* = confirmed by the Project Lead (inbox 64/65); *likely* = not
yet checked line by line, checked when it is fixed; *no longer* = an earlier version already closed it.

### Done in 0.13.0 (inbox 61–69)

| Topic | IDs | Holds? | Fix | Test |
| --- | --- | --- | --- | --- |
| 64 MB list | O D-02 R-03 S-01, F D-01 P-01 | yes | A batch whose list could not be read back is refused before anything moves, with its own reason | U: 200,000-file list refused, 20,000 not |
| Outlook INetCache | O D-04, F D-02 | yes | Only `INetCache\IE` and `Low\IE`, older than a day | U (failed first, run 51044860375) |
| ways judged on offered | O D-01 | yes (PL) | Judged on what is ticked, again at every tick | U |
| connected files | O D-03 | yes (proven on CI) | `FOF_NO_CONNECTED_ELEMENTS` | W (failed first, run 51044860375) |
| copied folder files unlisted | O D-06 | yes (PL) | Every file listed under its copied folder | S |
| false Fine | O R-02, F R-04 | yes (PL) | Failed device or event reading = "could not be read" | U |
| nothing-to-look while reading | O U-01, F F-18 | yes | Neutral while reading, "could not read" on failure, green only after a reading | U |
| then deleting | O F-10 U-04 | yes | Own text for the startup switch | U |
| live regions | O U-07 | yes | `LiveRegionChanged` raised for every live text | S: event heard |
| website bars | O U-13 | yes | Bars laid out again before the picture; a wrong bar fails the screen test | S |
| update self-installs | X-09 (security report) | yes | `SetAutoApplyOnStartup(false)` | U |
| privacy check skipped | X-02 (security report) | yes | Daily run over `main` and `sessions` | CI (scheduled) |
| Keep this one off screen | O F-22, F F-09 | no longer | Review rows trim and never scroll sideways (U-04), so the button stays in view | S: pointer check added in 0.14.0 |
| (first review D-10) kept copy by size only | O D-05 | yes (PL) | Byte-for-byte comparison just before the other copy goes | U |

### 0.14.0, first: data safety from the second review

| Topic | IDs | Holds? | Fix | Test |
| --- | --- | --- | --- | --- |
| **Done on `v0.14`:** failed read = nothing found | O D-17, F D-14 | yes (`DriverStore.InUse` returns an empty set) | Unknown → offer no driver and no leftover | U/W: failing reader |
| **Done on `v0.14`:** OneDrive by env var | O D-16, F D-15 | yes (`Protection.cs:39`) | Guard also uses the registry's OneDrive folders; OneDrive set up but folder unknown → refuse | W: both sources |
| **Done on `v0.14`:** crash, original reappears | O D-07, F D-16 | likely | Both exist and differ → kept as held ("keep both" on restore) | U |
| **Done on `v0.14`:** cut-off log line | O D-12 R-13 | yes (no line-break check in `Append`) | Write a line break first when the file does not end with one | U/W |
| **Done on `v0.14`:** leftovers: used-by-Windows check | F D-13 | yes (`Leftovers` checks names only) | The `UsedPaths` check of Program Files leftovers for AppData too | W |
| **Done on `v0.14`:** OneDrive counted, never offered | F D-08 R-06 | likely | Look counts what the review can offer; the OneDrive part on its own line | W: sandbox, Look total = review total |
| **Done on `v0.14`:** short-name folder | F D-12 | likely | Such files left out at `Begin` with the real reason; the batch runs | U |
| **Done on `v0.14`:** blocked prompt stuck | O R-06, F R-05 | yes (only error 1223 caught) | Any start error → plain reason and the note for IT | W: fake start failure |
| **Done on `v0.14`:** long paths to bin | O D-22 | likely | Plain reason instead of a code | W |
| **Done on `v0.14`:** partial copy cleaned | O D-23 | likely | Batch clean-up keeps what recovery kept | U |
| **Done on `v0.14`:** crash late in restore | O D-24 | likely | Restore order makes "restored" and "held" exclusive | U |
| **Done on `v0.14`:** (first review D-11) admin recovery | F D-16 part 1 | likely | Already planned as D-11 | U |

### 0.14.0, also: speed, tests and the Medium usability points

| Topic | IDs | Holds? | Fix | Test |
| --- | --- | --- | --- | --- |
| **Done on `v0.14`:** locked wait | O P-01 | yes (200 ms × 2 per locked file) | One pass, then all locked files retried together once | U: 1,000 locked files under a time limit |
| **Done on `v0.14`:** buffer | O P-05 | likely | One buffer per search | P |
| **Done on `v0.15`:** look walks 4x | F P-05 | likely | Measure first (diagnostic log), then one walk feeding the readers | P |
| **Done on `v0.14`:** UI-thread reads | O P-04, F R-13 S-05 | yes (`HoldingDays`, `WarnPercent` load the file per call) | Settings cached; startup list read off the window's thread | U/S |
| **Done on `v0.14`:** machine-dependent tests | O T-06, F T-05 | yes | Made-up drive reading; Windows tests that touch settings listed in TESTING | U |
| **Done on `v0.14`:** no analysers | F T-06 | yes | Recommended analysers on for Core; the 29 notes fixed | CI |
| **Done on `v0.14`:** self-test cannot fail | O T-07 | likely | A self-test check that can fail in CI | CI |
| **Done on `v0.14`:** Notepad | O T-09 | yes (`AppCloserTests` ends every Notepad) | Only the Notepad the test started | W |
| **Automatic part done on `v0.14`; the written pass stays for before 1.0:** real-PC tests | O R-12, F R-09 | yes | Non-Latin folder names and `de-DE`/`ar-SA`/`th-TH` runs (automatic); `windows-2022` job; a written pass on Windows 10, a standard account, OneDrive backup, 150 % before 1.0 | CI + M |
| **Done on `v0.14`:** one-drive PC | O F-04, F F-05 | partly (0.12.0 gave the Recycle Bin place Windows' button) | After a Recycle Bin run: "space comes free when the bin is emptied" with Open the Recycle Bin | S |
| **Done on `v0.15` (one prompt):** prompt twice | O F-03, F F-08 | yes | Say it before the first prompt; one prompt for list and delete if the 0.15.0 security work finds it safe | S + 0.15.0 |
| **Done on `v0.14`:** settings on About | O F-24 U-14, F F-17 | yes | Sign-in note under its own box; holding days its own heading | S |
| **Done on `v0.14`:** tick all | O F-13 | likely | "Tick all Safe places" | S |
| **Done on `v0.14`:** card dropped | O F-25 | likely | The most useful card never dropped | U |
| **Done on `v0.14`:** review no scroll | O U-05 | likely | Button row always visible; the rest scrolls | S at 820 × 560 |
| **Done on `v0.14`:** focus placement | O U-08 | yes (no `Focus()` on page swaps) | Focus set on every swap; Esc = Back | S |
| **Done on `v0.14`:** tile values | O U-09 | likely | Tile and tick-box names carry their values | S (automation names) |

If these make more than 10 checklist steps, 0.14.0 is split into two releases.

### 0.15.0, 0.16.0, 0.17.0 and questions

| Topic | IDs | Holds? | Version | Fix / test |
| --- | --- | --- | --- | --- |
| **Done on `v0.15`:** sign-in repoint | O R-16, F X-04 | likely | 0.15.0 | Repoint only when the old target is gone; read Windows' on/off value / W |
| **Done on `v0.15`:** antivirus rule unchecked | F X-10 | likely | 0.15.0 | With the first review's L-01 check / CI |
| **Done on `v0.15`:** pipe client | O X-10 | likely | 0.15.0 | With first-review X-10 (helper re-checks) / W |
| **Done on `v0.16`:** example PC in product | F S-06 | yes | 0.16.0 | Stand-in readers chosen once at start / U |
| no tick box, no reason | O F-11, F F-06 | no longer | — | Closed by 0.12.0 F-01 (every row says why, with Windows' own way); test exists |
| last update too fresh | O R-17 | yes (English titles only) | 0.17.0 | KB numbers and the Store pattern / U |
| progress full | O U-15 | yes (`IsIndeterminate` fills the bar) | 0.17.0 | Bar hidden while waiting for the prompt / S |
| space key | O U-17 | likely | 0.17.0 | Space ticks the focused row / S |
| open folder idle | O U-21 | likely | 0.17.0 | Disabled until something is selected; latest selection wins / S |
| startup help | O F-19, F F-23 | yes | 0.17.0 | One plain line for well-known entries / U; "Store apps and scheduled tasks" promise: owner question |
| sign-in check on sleep | F R-08 | yes | owner question | Absolute floor, "remind me in 7 days", runs after sleep? |
| Smart App Control | F R-10 | yes (program unsigned) | owner question | Code signing costs money; until then said plainly on the download page |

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

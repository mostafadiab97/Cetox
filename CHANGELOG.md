# Changelog

Newest first. Each version lists what changed and the owner's feedback on the previous version.

## 0.17.1 — very large places in the holding area (in work)

**The owner's 0.17.0 test:** steps 1 to 5, 9 and 10 passed; step 8 skipped (no administrator); step 6 found the limit below; step 7 was a mistake in the checklist.

**Holding area of any size (HLD-12):** a cleaning of 300,000 files is held, shown and restored in one go. Its list had a fixed limit, reached at about 100,000
files. Now it is stored as several ordinary batches that share an id, each with its own folder and list, so every rule for a batch (checked copy, fingerprint,
recovery after a crash) holds for each part, and 0.17.0 can still show and restore them (as several batches). For the user it is one batch, one result, one line
in the log. All lists and log lines are written before the first file moves.

**The ways (WAY-09):** the message "too many files for one holding batch" after the button is gone, with its limit. What is left is room for the lists on the Windows
drive; the review asks for it at every tick, and switches the way off with the reason.

**Words (CHK-02):** embedded tool caches and developer package caches say before the tick that a person's own changes inside them go too. The result names the
drive without the colon ("on drive D.").

**Log:** older files are kept up to 400 MB in all (was 40), so that one very large cleaning does not push out its own beginning. The log no longer repeats where each
held file lies. Showing it reads line by line.

**From the second blind test** (no file was lost or damaged against the user's approval):
- **Leftovers (DUP-08):** a folder is judged by the names of its files and folders too, in AppData and now also in Program Files. Saved passwords, mail, notes, saved
  games and databases of the well-known programs keep it out of the list; in doubt it is not offered.
- **Every copy ticked (DUP-11, D-090):** two identical files ticked in "Old downloads" or "Big old files" both went without a word. Now a card names them and says that no
  copy stays; the user decides. "Duplicate files" keeps one copy as before, and only there the review promises it.
- **What grew (SPC-03):** folders from 1 MB are kept of the last two scans (was 50 MB), so a new or small folder gets its true number, or "at least".
- **Small:** leftovers say what is lost if they go; clearer words after a cleaning whose list was not finished; no "0 bytes free" with nothing ticked; Space says that
  Windows cannot handle a name ending with a dot or a space, and no longer reads the folder beside it twice; a startup entry that is gone meanwhile is called gone.

## 0.17.0 — Map of the space, everything that starts at sign-in, "Check first" places

**Space as a map (MAP-01, MAP-02):** "List" and "Map" show the same folders with the same numbers; in the map a bigger folder has a bigger area.
A click or Enter opens a folder, "Up" or Backspace goes back. Folders too small for an area stand together in one.

**Startup apps (APP-03):** Store apps and scheduled tasks that start at sign-in are listed too. Tasks are turned off and on with Windows' own
switch, with Undo; Store apps only on Windows' own page, which a button opens. Windows' own tasks are not listed and never switched. A source
that could not be read is named, also in both reports.

**Words (inbox 144):** "1 more batch"; no second colon after "If removed:".

**From the owner's 0.16.0 test:** text that can only be copied no longer shows a blinking text cursor; the keyboard gets a ring there (WND-10).

**Small faults (close-out plan group 8):** an error before the window appeared left an unseen Cetox running: it now says so and ends (R-10);
Pages share one width, scroll bars and drop-downs are easier to see, F5 looks again (WND-11), the space bar ticks a row (WND-12).
Downloads is found where Windows keeps it (R-09); folders that other cloud programs register with Windows are never touched and a file that became online-only is left
alone (D-15); a place that is linked elsewhere is neither counted nor cleaned, and says so (D-17). A part of Windows that hangs is asked once,
not again at every look (R-11); a shutdown during a batch stops it cleanly (R-12); BitLocker names the drive Windows is on, only real Windows
updates count as the last update, and the PDF says when it cannot show a name (R-15). One word for one thing (`docs/design/words.md`, F-13),
plainer status texts (F-15), startup apps that are on are no warning in the report (F-16), one line about known startup apps (APP-04).
Free space is noted each day also when Cetox stays open over midnight, and a day noted while the PC's clock was wrong is dropped (R-14); a clock that ran years ahead no longer costs the days before (SPC-03).

**The owner's 0.16.0 test: all ten steps passed.** From it: the list on Startup apps follows a change in Task Manager when the page or the window
comes to the front, and keeps ticks, the selected row and the keyboard (APP-05); in a narrow window the cards "Ticked" and "Holding area" are
equally high and lower, with Review and "Show log" beside the text (LOK-12). The clean stop at a shutdown now has a test (ACT-11).

**"Check first" places and old downloads (CHK-01 to CHK-04):** classic Teams, Spotify, package caches and embedded tool caches have a tick box now, never
ticked by Cetox and not part of "Tick all Safe places"; their words say what it costs and what to close first. Old downloads are offered one
by one with size and date, none ticked. Review, ways, log and restore are the same as everywhere. OneDrive stays with Windows' own way.

**The blind test of 0.16.0 (D-087): no file lost, 19 faults, all fixed here.** The copied log no longer names folders below the temporary folders (NEV-07,
REP-04). Broken-off work is called what it was (cleaning, restore, removal), with the files still held, in the first window (ACT-06). Folders
that cannot be read are counted and named (LOK-05). After a hard end the files are found again (LOK-08). A shortcut in the Startup folder shows its
program (FR-03). "Show log" opens at the first press (ACT-09), Esc goes back at the first press (REV-06). A kept copy that is gone and names
Windows cannot handle have their own words (ACT-08, DUP-05); so has the rule of an organization for the Recycle Bin (WAY-07). Small ones: save
dialogs start in Documents, Undo of Tips leaves no value, a damaged settings file is said, the result is headed "Done" only when it is.

**Nothing is selected where only permanent deletion is possible (D-088, WAY-03).**

**Helper review, part 2 (`docs/reviews/2027-01-01-code-review-0.17-part-2.md`):** fourteen points, none high, all fixed: files that may be gone are no longer called
"left alone", closed folders in Documents and Downloads are counted, a clock set years back does not cost the history.

## 0.16.0 — Structure and documents (review group 7), error codes, hardware advice

0.15.0 was published from `main` on 2026-12-31. The owner's test: all ten steps passed; notes: "Check for updates" was slow (UPD-07), and the points below.

**Update check (UPD-07):** one question to the newest release instead of one to each of the last ten; 20 seconds in all, then "could not
check"; "Checking…" from the click on, also after the first start's "Yes"; a click while the check at start still runs waits for its
answer; the diagnostic log says how long it took. CI installs the new build, lets it ask the real address and checks the package.

**New:** "Explain an error code" on Windows status (COD): 73 codes from Cetox's own list, unknown ones are called unknown. Advice about
memory and drives (HWA) on Windows status and in both reports; memory is measured when Cetox opens, every ten minutes while it is open
and by the sign-in check. The smallest size of single duplicates is chosen on Clean up and remembered (DUP-10).

**Structure (close-out plan group 7, second review S-06):** reasons are keys in code and log, their words stand in the text file; the Clean
up page's rules stand in Core with tests and the page is three files; log and free space read off the window's thread; progress ten times
a second; font sizes and spaces have names in the theme; the Example PC is a set of stand-in readers chosen once at start.

**Clean up in a new layout (D-084, LOK-12 to LOK-15, HLD-11):** four categories as cards that are tabs; the places of one below; at the right what is
ticked with Review, and the holding area; explanations in the help. In a narrow window the two cards stand below the list.

**From the owner's 0.15.0 test (all ten steps passed):** a log line cost seconds because the log could grow to 20 MB: it is now put aside at 1 MB (older
files stay readable, 40 MB in all) and its second copy is written in the background (ACT-10); a small triangle and a pin in the review rows
(REV-08); no line is cut off; "Open Videos" on Space (SPC-07); "Cetox PC" in Task Manager and in Cetox, and the box on About follows
Windows while Cetox is open (SPC-06).

**Small faults found on the way:** a damaged number in the settings file cost all settings; errors of background tasks nobody waited
for left no line in the diagnostic log.

**Tests:** written from the requirements by a helper before the code (D-079), seen failing, then passing. Requirement ids stand in the
tests; `tools/list-untested.mjs` lists entries no test names. Five new faults in `tools/break-rules.mjs`.

**Documents:** ARCHITECTURE, ONBOARDING, AGENT-WORKFLOW, PITFALLS.

## 0.15.0 — Security hardening (review group 6)

0.14.0 was published from `main` on 2026-12-31 (immutable release). The owner's test: all steps passed; from his notes, items
101-108 below. 0.15.0 closes the
close-out plan's group 6 and the two points moved from 0.14.0.

**Administrator actions:** one prompt per cleaning. The helper lists, waits on the same private pipe (half an hour at most) and
removes only files of its own list; fields, age and "in use" are checked again on its side; the window checks that the program on
the pipe is the one it started.

**Privacy:** "hide names" in reports covers folder and server names; "Copy log" is hidden like the diagnostic copy; update errors in
fixed plain words, Windows' own message in the diagnostic log only.

**Safer details:** "Open folder" goes to Explorer by its full path; the sign-in check follows Task Manager's switch and is not taken
over by a copy opened once; history is read again before it is saved.

**Speed:** one walk of the user's folders per look instead of up to four.

**Build:** every library fixed by version and fingerprint, locked restore; licences of all shipped libraries travel with the program
(**About** → **Licences**), another licence stops the build. This found Microsoft's Windows Runtime bridge (Windows SDK licence): it
is not shipped any more, and battery capacity is read through Windows' classic battery device. Stronger privacy check (private words
from a secret, spreadsheets, notes inside pictures, commit messages); the antivirus rules are checked in the source; the release tag
is compared with the built commit; the installer waits 7 days for the approval.

**Documents:** README table (D-075); `docs/SECURITY.md` says what really happens (inbox 97).

**The owner's 0.14.0 test (inbox 101-108):**
- A copied folder, and a leftover folder, is one row in the review, closed at first (D-076); a click or the arrow keys show its
  files; ticks and "Keep this one" work while closed; a row says when only some of its files are ticked; the saved list holds all.
- Stop answers at once on every page: button off, "Stopping…".
- After a restore, folders get their old dates back unless a program changed them meanwhile, so the next look finds the files
  again; Clean up says how many folders it left alone.
- Diagnostic log: files left because of Stop are one line; the time of each part of a cleaning or restore (small files take far
  longer on the test PC than on CI; no cause measured yet).
- Report: the choices wrap in a small window instead of being cut off.

**Test gaps closed before the hand-over (inbox 109-112, 115, 116):**
- An antivirus whose state cannot be read is "could not be read", no longer "No antivirus is on" (STA-01); the same when one is off
  and another unreadable, and when nobody says whether it is up to date.
- Recycle Bin (NEV-05): tests now find each file in the bin with its content. A file that is gone although Windows reported an error
  counts as moved only when it is found there; before, it was called done without looking. The "fewer items arrived" note is
  tested, and also shown for program leftovers.
- A copy damaged on its way to the holding area never replaces the original (HLD-01, tested with one changed bit).
- `tools/break-rules.mjs` breaks one safety rule at a time and asks whether a test notices. First Windows run: 18 of 27 caught; tests
  for the other nine added. The code itself was right in all nine.
- A step that set folder dates back in a screen test hid the fault of inbox 105; it is gone.
- The report's box is called "Hide file and folder names" (D-080, replaces D-035).

**Helper review:** two passes, 19 points, all handled but one that is on the safe side (`docs/reviews/2026-12-31-code-review-0.15.md`).

## 0.14.0 — Data safety, speed and tests (review group 5)

0.13.0 was published from `main` on 2026-12-27 (immutable release). The owner's test: 9 of 10 steps passed, step 7 skipped
(no big old files on his PC); from his notes, items 87-94 below.
0.14.0 closes the close-out plan's group 5 and the second review's data-safety topics
(`docs/reviews/2026-12-21-closeout-plan.md`). No new product decision was needed.

**Data safety:**
- Recovery after a crash: a held file stays restorable when its program made a new one of the same name; a partial copy
  that may be the only one is never cleaned away; a file already restored is not listed as held too; a file Cetox may not
  see is "not known", never "removed".
- Lists that Windows gives only in part (drivers, installed programs) stop the look for that place instead of passing for
  complete; OneDrive folders are found from the registry too; a line cut off in the action log no longer spoils the next.
- One folder named like a short name ("backup~1") no longer stops a whole batch; a path too long for the Recycle Bin says so.
- An administrator prompt blocked by a company rule is explained.

**Speed and stopping:** duplicates are searched once per look; the 20 GB reading limit is said on screen and in the report;
Stop works inside a big file and during restore and removal; files in use are tried again together; Overview reads off
the window's thread; settings are read again only when they changed.

**Easier to use:** "Tick all Safe places"; keyboard focus on every swap of Clean up, Esc = Back; values in the names of tiles
and tick boxes; "Open the Recycle Bin" on the result; holding days under their own heading on About; the list step of an
administrator cleaning says that Windows asks twice; "1 file" (inbox 83).

**The owner's 0.13.0 test (inbox 87-94):**
- "How Cetox works" lives on About, each step on its own line, step 3 in plain words (D-071); Overview says where to start.
- The window opens where it was last closed, always wholly on a screen that is there; the sign-in check opens on the main
  display (D-072).
- The diagnostic log says when the sign-in check started and when the window was shown (he waited 85 seconds).

**Helper review (12 points, all handled):** an incomplete copy left by a crash keeps a name of its own and is said; a held
copy that is missing is said; Undo cannot be left half-way; an older review's failure never covers a newer list; a failed
first reading on Overview is said. The points about the guard are in `tools/never-do-candidate.mjs` until the owner agrees.

**Tests and build:** screen tests are skipped by name without the program and required in their own step; install, update,
go back and uninstall on CI; the older Windows Server; German, Arabic and Thai settings; a drive that is really full; Cetox
ended hard in the middle of a batch; speed limits for duplicates and restore; recommended code analysis for Core.

**Repository (inbox 79-81, 84-86):** check for files that AI tools and editors run by themselves; the never-do guard
(switched on by the owner on 2026-12-27); every GitHub action pinned to a commit; a release's tag names the commit it was built from.

## 0.13.0 — Easier to use, a complete report (review group 4)

0.12.0 was published from `main` on 2026-12-21 (immutable release, five files); the owner's checklist result for it is
still to come. 0.13.0 closes the close-out plan's usability group (`docs/reviews/2026-12-21-closeout-plan.md`),
item 60 (D-063), and the data-safety points of the second review (inbox 61–69).

**Reporting a problem (D-063, item 60):** About and the error message offer **Report on GitHub** (the repository's
public new-issue page; the address comes from the update source, never from a file) next to **Copy diagnostic log**,
with one line that anything posted there is public. About also links the website and the release notes.

**Usability:**
- Review list: size, then the file name, then the folder shortened and in grey; the full path as a tooltip and in
  "Save list as text" (F-06, U-04).
- A nearly full Windows drive leads to Clean up from Overview's card and from Space (F-05).
- Each action's failure says what failed in its own words ("Could not save the PDF", "Could not check the network")
  (F-07); "How Cetox works" on Overview, one line under the holding area, and **Help for this page** with a short
  text for every page (F-09; Brand can use the same texts on the website); "Copy note for IT" on the administrator
  group, no password prompt (F-12).
- The report reads the startup list, running apps and Windows status itself, has memory, and the text carries the
  action log like the PDF; a test checks that every line of the PDF is in the text (F-10).
- Numbers and dates in English format whatever the region setting (R-04).
- Space scrolls; its lists take the window's height (at least 320 px); the four tiles became the one status line;
  history under the lists (U-02). Startup and Running tables: wide columns share the width, text ends in "…" with a
  tooltip (U-03). Result screen: the summary first in a card, the files left alone in a box only as tall as needed
  (U-08).
- Keyboard focus ring on tick boxes and radio buttons (U-06). High contrast: hover and selection show an edge in the
  highlight colour, bar tracks an outline, greyed controls Windows' grey text (U-07, 0.2 #13); a high-contrast picture
  run in CI.

**The owner's 0.12.0 test (inbox 70–77, Q61–Q63):** steps 1, 2, 3, 6, 7, 8 and 9 passed; from his notes:
- The floating bar on Clean up lines up with the cards at any window width (70).
- The action log survives an uninstall: Velopack empties `%LOCALAPPDATA%\Cetox`, so a second copy is kept in
  `%LOCALAPPDATA%\Cetox history` and comes back at start (71). It stays on the PC after uninstalling, like the settings.
- Temporary files from an encrypted drive bound for an unencrypted holding drive warn too, the holding area stays
  selected; every message that changes the choice stands in a card with a warning icon (76, D-068).
- With nothing ticked, the holding area's line no longer says it frees no space (77).
- The sign-in check opens Cetox below the level and 30 GB, or below 5 GB; it says why and offers "Remind me in 7 days"
  (74, D-066). The README says what Windows shows for an unsigned program (D-067).
- Windows status shows every fixed drive's encryption; the diagnostic log has it too (72, 75).

**Second review, first (inbox 61–64, each with a test written first):**
- Recycle Bin calls take only the listed file: Windows took a web page's "_files" folder along with the page; the test
  showed it on CI before the fix (`FOF_NO_CONNECTED_ELEMENTS`).
- "Windows internet cache" is only Windows' web cache (`INetCache\IE`, `Low\IE`, older than a day); Outlook's opened
  attachments and Office's document copies beside it are never offered.
- A holding batch whose list could not be read back later (about 150,000 files and more) is refused before anything
  moves, with its own reason.
- The holding area and the Recycle Bin are judged on what is ticked, again at every tick (D-01); a duplicate goes only
  when the copy that stays is byte for byte the same just before (D-05); every file of a copied folder is listed
  (D-06); a failed device or event reading says "could not be read", never "Fine" (R-02); Overview's empty card is
  green only after the Windows status was read (U-01).

**Also from the inbox (66–69) and the owner (Q60 A):** an update never installs by itself at start (Velopack's
automatic apply switched off); the startup switch for everyone no longer says "deleting"; the report's Clean up heading
no longer claims nothing was removed; live texts are announced to screen readers; website pictures draw bars at their
real value (checked by the screen test) and were made again; a daily privacy check runs over `main` and `sessions`;
Report has **Include the PC name**, off by default. The 53 new topics of the second review are placed in the close-out
plan.

**Data safety and reliability:**
- Your folders on a network or substituted drive are not walked and are named in one line; a file whose real place
  is elsewhere is reported as such, not as "changed" (R-05).
- Store apps, shortcut names and program folders count as programs still there; a folder with saved games, password
  safes, mail or databases is never called a leftover (D-08).
- The hidden Example PC mode no longer reaches the real startup switch.

**Helper review (before hand-over):** 11 points, all fixed: the action log in both reports is now hidden like the
diagnostic copy (other accounts, the account number, the work OneDrive's company, file names); network folders and
the log are read off the window's thread; the result's tick only when nothing needs a word; English number format in
the log; three wordings; Overview's button leaves an open review alone; tests for program folders and log hiding.

**Website pictures (Brand's list):** Clean up with three places ticked, Startup apps with Undo, the PDF cover, all from
the invented Example PC.

## 0.12.0 — Honest words, held files always in sight (review groups 2 and 3)

The owner's test of 0.11.0 passed 8 of 8 steps (copied folder: N = 248 files); his note: the Clean up bar should not be
see-through. Then the whole-project review of 0.11.0 (99 findings, `docs/reviews/2026-12-21-project-review.md`) and
the owner's answers Q55–Q58 (D-059 to D-062): versions stay 0.x until every point is closed, in the order of the
close-out plan (`docs/reviews/2026-12-21-closeout-plan.md`). 0.12.0 closes its groups 2 and 3 and item 52.

**Honesty (D-059: words promise only what exists):**
- Clean up: a place that holds something but has no tick box says why on its row (Recycle Bin, old downloads,
  OneDrive, "Check first" caches, hibernation file, Windows.old) and offers Windows' own way where there is one
  (Open the Recycle Bin, Open Downloads, Storage settings) (F-01).
- Overview no longer says that turning off startup apps or removing caches "comes later" (F-02).
- Reviews of Windows' own files, program leftovers and old drivers show only the one way that applies, with its
  reason; no empty or stale choice (F-03, U-01).
- The error message no longer claims "Cetox changed nothing" (F-08); About says exactly when Cetox goes online
  (F-14); README for users (F-04); TESTING, SECURITY and the diagnostic note brought up to date (F-18, X-02).
- The holding-area sentence names the drives that really get space (D-14).

**Held files always in sight:**
- After an uninstall and a new install, held batches are found again from the checked copy of their list beside the
  files (D-061, R-01).
- Batches on a drive that cannot be reached are named, never "nothing is held" (D-02).
- "Show files" per batch, "Restore selected"; removing for good opens the list first; the expired card names each
  batch (D-03).
- Your files from an encrypted drive bound for an unencrypted holding drive: a warning, and the Recycle Bin
  pre-selected (D-060, D-04).
- A failed check at start, items left in a holding folder, batches found again and old drivers whose outcome is
  unknown appear in Show log; "list not saved" after a restore or removal is said (D-06). Old drivers get a closing
  log line with each package's outcome (D-07).

**Reliability:**
- Update and restart waits while a cleaning, restore or removal runs (in any window) and shows the download's
  progress (D-01, R-03, F-11).
- A completely full Windows drive: Cetox gives up the 8 MB it keeps beside its log, writes the line, says so, and
  names the real cause when the holding list cannot be written (D-05, R-02).
- One Cetox per account: a second start brings the open window forward; the sign-in check does nothing while a
  window is open, which keeps the space history (R-08).
- The Clean up bar is solid in every mode and lines up with the cards (item 52, U-05).

**Helper review:** no blockers; 6 should-fix and 5 nits, all fixed with tests (`docs/reviews/2026-12-21-code-review-0.12.md`).

## 0.11.0 — Copied folders whole, diagnostic log, small update banner

Owner's feedback on 0.10.0: steps 1, 3, 5, 6, 7, 9 and 10 passed; step 8 could not be tested (no administrator
password). Not passed: step 2 (the Clean up bar cut the cards above it in half) and step 4 (a folder copied from
Downloads into Videos: only 3 of its files were found and removed). New wishes: a log of Cetox's actions to follow
problems; the update banner was a third of the window tall and showed this internal history.

**Fixes from your test:**
- **Copied folders (step 4):** duplicates were compared only from 10 MB up, so a folder of smaller files showed just
  its 3 big files. A copied folder is now found whole (the same files, names, sub-folders and contents), shown as one
  group with a line per copy, and one tick takes all its files; each file is checked against its twin in the copy
  that stays just before it goes. Folders left empty are removed into the same batch and come back with a restore.
  The result says, per folder, how many files went and why any stayed. Tested over every pair of your folders, both
  directions, a copy that differs in one file, an extra file, three copies, and the folders themselves never offered.
- **Clean up bar (step 2):** the bar lay in its own band, so the list was cut above it. It now floats over the list
  like a card; the list's end has room for it, so the last card scrolls fully above it (checked in Light and Dark).

**Diagnostic log:** Cetox keeps a log on this PC of what it looked at, decided and why (each place, files found and
skipped with the reason, each batch step, errors with Windows' message), the last 7 days and at most 5 MB.
**About → Copy diagnostic log** copies it with paths, the user name and the PC name hidden.

**Update banner and notes:** one line with **What's new** (the notes in a small box with its own scroll bar),
**Update and restart** and **Later**, buttons at their normal size. The notes are short lines written for users
(`docs/release-notes/`), checked by the build; this internal history stays here.

**Colours:** clearer secondary button borders and darker bars in Light, as approved (3 : 1).

**Menu:** on a short window (for example with the update notes open) the menu scrolls instead of running under the
colour mode switch.

**Helper review:** no blockers; 9 should-fix and 3 nits, all fixed with tests (`docs/reviews/2026-12-21-code-review-0.11.md`).

## 0.10.0 — Fixes from the 0.9.0 test, Clean up bar, PDF report

Owner's feedback on 0.9.0: 17 of 20 steps passed (1–11, 14, 18, 20). Not passed: step 12 (after "Keep this one" the
other copy had no tick box), step 13 (the leftovers section was empty), step 19 (no visible change from Animation
effects). New wishes: Clean up with many places, a PDF report, admin actions on a standard account.

**Fixes from your test:**
- **Duplicates:** every copy of a group is listed. A copy Cetox may never touch (in OneDrive, a Windows or program
  folder) now says so on its line ("never removed: …") instead of just having no tick box, and "Keep this one" works
  on it too. The most likely cause of step 12: the copy in Documents was in OneDrive, which Cetox never touches. The
  rules are tested over every pair of places, both directions, copied folders, groups of 2 and 3, and "Keep this one"
  on each copy.
- **Leftovers:** one AppData folder that Windows does not let a normal account read made the whole section
  "unreadable", shown with nothing in it (the likely cause of step 13). Such a folder is now skipped, and a place Cetox
  cannot read says so in words.
- **Animation effects:** now switches what Windows' own switch does: animations inside apps, windows sliding when
  minimised and maximised, menus, lists and tips. Undo puts each one back as it was.

**Admin actions on a standard account (D-056):** the buttons work on every account. On a standard account Windows'
own prompt asks for an administrator's name and password; Cetox never sees them. No at the prompt: nothing changes,
and the note for IT appears.

**Clean up:** a bar at the bottom is always visible with what is selected ("3 selected · 1.2 GB"), **Show selected**
(untick without scrolling) and **Review**. Back from Review returns to the same place with the same ticks.

**Report:** **Save as PDF** in Cetox's look: a cover with the coconut and the summary, contents with links and page
numbers, one chapter per area with cards and status colours. Same privacy as the text report.

**Website pictures:** made by the real app from an invented "Example PC" (D-055); nothing from a real PC.

## 0.9.0 — Startup and background, deeper cleanup, admin actions, Windows settings (0.6–0.9 together, D-046)

Owner's feedback on 0.5.1: all 5 steps passed. Notes from that test (inbox 26, 27): the log should be copyable and
scroll; "cannot find the file" lines; "Windows refused 74"; the hand over clickable controls.

**Safer updates (first, D-048):**
- Checking never downloads. Only **Update and restart** downloads and installs, after it shows the release notes. A version that
  is not newer than yours asks its own question. Cetox has no update signature of its own (D-053); see
  `docs/SECURITY.md`.

**Your notes of the 0.5.1 test:**
- **Show log** can be copied and scrolls. Files that were already gone when Cetox reached them say so ("already gone")
  instead of an error.
- **Long paths:** paths of 248 characters or more are handled the way Windows needs; this was the likely cause of
  "Windows refused 74".
- **The hand** shows over buttons, tick boxes and links, never over empty space (D-051); tested inside Cetox on every
  page.

**Startup apps and heavy apps (0.6, FR-14):**
- Tick startup apps → **Turn off at startup** or **Turn on**, with **Undo**. Cetox uses Windows' own switch (the one in
  Settings → Apps → Startup), so you can also undo it there. Entries for everyone on the PC ask Windows for
  administrator rights once.
- **Close** on apps with a window, exactly like clicking their X; never by force (Q44 A). **Start again** afterwards.

**Deeper cleanup (0.7, FR-15):**
- **Big old files, duplicates and folders of uninstalled apps.** In the review every file has its own tick box and none
  is ticked by Cetox.
- **Duplicates (Q45 A):** the copy in Documents, Pictures, Music or Videos stays (else the oldest); **Keep this one**
  switches it. A copy that is meant to stay is never removed.
- **Folders of uninstalled apps (Q46 A):** holding area (kept at least 30 days) or Recycle Bin, never straight to
  permanent deletion.
- **Temp folders of running tools (Q49 A):** a sub-folder that changed in the last day, or is named after a running
  program, is left alone as a whole.
- **New Teams** web cache is a Safe place.

**Admin actions (0.8, FR-16):**
- **Windows' own leftovers** (Windows temp, Windows Update downloads, update sharing cache, memory dumps): Windows'
  own prompt lists them, a second prompt deletes exactly the approved list. Deleted for good only, as Windows' Disk
  Cleanup does. The helper is Cetox's own program file; it accepts only the list you approved and only places in a
  fixed list built into Cetox, and it writes nothing to disk itself.
- **Leftovers of uninstalled programs in Program Files:** strict search, ticked folder by folder, Recycle Bin only.
- **Old drivers:** versions a newer one replaced and no device uses; removed with Windows' own call.
- **Without administrator rights:** a **report for IT** with a Copy button.
- **Windows.old (Q47 A):** explained, with a button to Windows' own storage settings.

**Windows settings (0.9, FR-17, Q48):**
- New page with four cards: **Animations** and **tips and suggestions** switch with one click and Undo; **power mode**
  and **background permission per app** show their state and open Windows' own page (Windows has no documented way for
  other programs to change them). A setting set by your organization says so and has no button.

**Licence and texts:** `LICENSE.md` with PolyForm Shield 1.0.0 (source available, not open source); new About text.

## 0.5.1 — Crash fix and the notes of the 0.5.0 test (2026-12-12)

Owner's feedback on 0.5.0: all 10 steps passed; Cetox closed by itself after "Remove for good" in the holding area
(step 9); the log did not say why files were not done; the holding area should be at the top; the hand pointer showed
all over Clean up.

- **Fixed: Cetox closed by itself after Restore or "Remove for good" in the holding area.** The progress line of those
  two buttons was updated from a background thread, which Windows does not allow, and the program ended. That could
  happen in the middle of a restore or removal: no file was lost (each file is copied, checked and only then deleted,
  and the next start works out what happened), but the work stopped half-way. Now the progress line is always updated
  by the window itself. A screen test presses these buttons and checks that Cetox is still running.
- **A crash never passes silently:** if Cetox ever ends unexpectedly, what happened is saved in `crash.log` in Cetox's
  app folder (on this PC only), and the next start says so, with **Copy details**.
- **The log says why files were not done**, for example "in use by another program 18,600 · changed since the review
  100 · Windows refused 9 (Access is denied. ×9)".
- **Holding area at the top of Clean up.**
- **The normal arrow pointer** over buttons, tick boxes, choices and empty space (the hand only over real links). A
  screen test moves the mouse over every page and checks it.

## 0.5.0 — Safe cleaning, with the look items of the 0.4.0 test (2026-12-12)

Owner's feedback on 0.4.0: all 5 steps passed; Cetox did not follow Windows' light/dark change until restarted; the
coconut should look the same everywhere inside the app (D-045: these ship inside 0.5.0).

**Safe cleaning (the first version that removes files):**
- On **Clean up**, places marked Safe that hold files get a tick box (Q34 A: temporary files, error reports,
  thumbnails, internet and browser caches, VS Code and chat caches; nothing of yours).
- **Review…** lists every file that would be touched (save it as text if you like). Nothing outside that list is ever
  touched, and a file that changed since the list was made is left alone.
- Three ways, one pre-selected (P-001): **holding area** on another fixed drive (Q35 A: the space on C: comes free at
  once, everything restorable for 7 days), **Recycle Bin** (pre-selected, with the reason on screen, when no other
  drive has room), **delete permanently** (never pre-selected, D-044). When neither safe way can take the batch,
  nothing is pre-selected and the screen says why (Q39 A). "Remember my choice" remembers the holding area or the
  Recycle Bin, never "delete permanently".
- The action button says exactly what happens ("Move 2.4 GB to the holding area on D:"). Progress with **Stop**.
- The result says what was done, what was left alone and why (in use by another program, changed since the review,
  …), and how much free space the drive really gained (measured). Holding-area batches can be restored at once.
- **Holding area** on Clean up: every batch with **Restore** and **Remove now** (asks first); when a new file has the
  same name, you choose "keep both" or "leave it held". Batches older than the kept days (7 by default, set on
  **About**) are listed when Cetox opens and removed only after one click (Q36 A).
- **Show log**: every batch, restore and removal, shown inside Cetox. The log keeps full file paths on this PC only and
  never goes into the report (Q37 A).
- Safety, for the curious: files are opened exclusively and checked and deleted through the same handle; moves to the
  holding area are copied, read back and compared (SHA-256) before the original is removed; links are never
  followed; your own folders (Documents, Desktop, Pictures, Downloads, OneDrive, …) are protected by an independent
  check; the whole list is written to the log before the first file; a crash in the middle is worked out at the next
  start; a full disk stops the batch without harm. Cetox never asks for administrator rights in 0.5.
- Safety after the helper review (before release): the holding area is now private per Windows account (only that
  account, the system and administrators can open it). Cetox trusts only its own list of each batch, kept in your
  private app folder with a fingerprint of every file, and puts a file back only if it is exactly the one it held. A
  batch is still found when the drive letter changes; a crash in the middle of a restore or removal is worked out at
  the next start; read-only files are handled; Windows' "no Recycle Bin" policy is respected; only one Cetox window at
  a time works on files, and the window stays open until the work is done.

**Look (from the 0.4.0 test):**
- **Colour mode** at the bottom of the menu: System · Light · Dark. System follows Windows, now also while Cetox is
  open (it used to need a restart); the choice is remembered.
- **The coconut without a tile everywhere inside the app**: blue in Light, glowing in Dark, in the menu, on About and
  in the title bar. The taskbar, Alt+Tab, Start and the installer keep the white tile.
- **Tagline** on About: "Feeling C sick? Cetox."
- Small fixes: the "What grew" box explains the first scan of a folder; a new warning level updates Overview without
  re-reading Windows; tests for the two 0.3.1 fixes.

## 0.4.0 — New look: glass, blue-slate Dark, coconut tiles (2026-12-10)

Carries the 0.3.1 fixes below (0.3.1 was never published on its own, D-039).

- **Glass look** (D-039, Brand's glass look v3; owner 2026-12-10: "crystal clear and light", the whole window
  glassy): the menu, the page and the cards are frosted glass over Cetox's own soft blue background, drawn inside the
  window, so it looks the same on every PC, Windows 10 included; the desktop wallpaper is never used or changed.
  Every text colour stays at 4.5:1 or better over every part of that background (checked automatically). Drop-down
  lists and the report box stay solid. High contrast and "Transparency effects" off in Windows give the same colours
  solid. On Windows 11 the title bar takes the menu colour.
- **Colours:** Light is sky-blue glass, Dark the blue-slate of Brand's version 1. "Worth a look" in Dark is
  `#F7BA5E`. "Fine" stays as in 0.3.1; the Dark "Problem" red is one step lighter (`#F6A096`), because 0.3.1's red
  reaches only 3.98:1 on the new, lighter cards, and the Dark selected-menu text likewise (`#BDF1FB`). Every text
  colour is checked automatically for 4.5:1, the menu text also over the glass.
- **Logos** (owner): the light tile is the app, taskbar, Start, title bar and installer icon, and the sidebar logo in
  Dark; the dark tile is the sidebar logo in Light. High contrast: light tile on a dark theme, dark tile on a light one.
- **About** starts with a banner: the owner's coconut without a tile (blue in Light, glowing in Dark, from his
  transparent pictures), "Cetox PC", the product sentence and the version. Then Updates, then the space warnings
  (unchanged), then "Cetox only looks".
- **Menu:** the selected page has a soft fill, accent text and a short accent bar at the left. Buttons have square
  corners like the mock-up; tiles have a thin line like cards.

## 0.3.1 — Fixes from the 0.3.0 test, new logo and colours (2026-12-10, not published; part of 0.4.0)

- Overview follows a new warning level at once (before: only after "Look again"). Owner's step 6.
- Space history shows today's free space under "Free space on C:", updated after every scan; the chart itself still
  needs two days. Owner's step 8.
- The report says "not looked at since Cetox was opened" when Clean up has not been run, instead of leaving the
  section out without a word (Clean up results live only while Cetox is open). Owner's step 10 report had no section.
- New logo and icon (D-037): the owner's coconut. The dark coconut (light-tile half) is the app, taskbar and
  installer icon and shows in the sidebar in Dark; the light coconut (dark-tile half) shows in Light. Dark and Light colours now come from the logo image
  (navy and cyan; pale blue-grey and navy); text contrast checked, at least 4.5:1 everywhere.
- Owner's 0.3.0 test: steps 1–5, 7, 9 passed; 6 passed after "Look again"; 8 partly (history row did not show a
  change); report pasted without the cleanup section. Decisions D-035 (folder names stay), D-036 (publish 0.3.0).

## 0.3.0 — Look: what could be cleaned, space history (0.3 and 0.4 together, D-033; 2026-12-10)

- **Clean up** (new page, look only): 23 places in 7 groups, each with size, risk in words (safe / check first /
  your files / needs admin) and what removing it would cost. Temporary files, error reports, picture previews,
  Chrome/Edge/Firefox caches (never passwords, sign-ins or history), Teams, VS Code, Discord/Slack/Spotify caches,
  developer caches (npm, pip, NuGet, Gradle, Maven, Cargo, STM32Cube, Arduino), OneDrive files that could be
  online-only, Windows leftovers for IT (Windows.old, update downloads, memory dumps, hibernation file), Recycle
  Bin, old downloads, big old files, duplicates (contents compared) and possible leftovers of removed programs.
  Nothing is removed in this version.
- **Space history**: free space per drive per day; "what grew" between two scans of the same folder; an early
  warning when a drive loses 5 GB or more in a week; your own warning level (5 to 25 %); an opt-in check at sign-in
  (one visible startup entry; Cetox opens only when a drive is below your level).
- Overview: a card when 1 GB or more could be cleaned safely; the warning level drives the low-space card.
- Report: "What could be cleaned" with sizes; your files with hidden names when ticked.

- Owner's 0.2.0 test (2026-12-10): all 5 steps passed, self-test all passed. His report showed what to sharpen next:
  disk errors do not say which disk (a removable drive is not the system disk), Store app updates that failed
  because the app was open (0x80073d02) count as much as a failed Windows update, the sign-in error text was not the
  intended one, and "time since restart" gives restart advice even when it is fine.

## 0.2.0 — Look: Windows status, new look (2026-12-10)

- **New look** (D-026..D-031): left menu with icons, rounded cards, tiles, bars for amounts; light and dark follow
  Windows, high contrast uses the Windows colours. Colours are placeholders until the brand is chosen.
- **Overview** rebuilt: "This PC" with a factual line (no verdict), Worth a look (up to three cards), At a glance
  (memory, heaviest app, startup apps, Windows), drives with bars.
- **Windows status** (new page): TPM, Secure Boot, BitLocker, antivirus, firewall; Windows version support (Microsoft's
  dates), last update, restart waiting, time since restart; disk health, battery wear, devices with problems; how the
  PC signs in; **problems Windows recorded** in the last 14 days in plain words (blue screens, unexpected shutdowns,
  disk errors, failed updates, TPM and work-account sign-in errors with their codes, crashing programs).
  All without admin rights. **Check network** (opt-in): connection, VPN, proxy, name lookup, internet.
- **Report**: a summary for IT at the top; Windows status included; "Hide file names" (D-022); company names
  (domain, organisation, VPN) never included.
- Space: summary tiles, folder rows with bars, the top folder opens by itself, biggest files in two-line rows.
- A cold code review found 16 points; 13 are fixed (for example: Defender definition updates hid failed Windows
  updates, error codes did not reach the report, a proxy name could). Details: `docs/reviews/2026-12-10-code-review-0.2.md`.

- Fixed: after one scan, pressing **Scan** again did nothing (owner, 0.1.0 test 3). Cause: the finished scan's stop
  switch was thrown away but still remembered, and the next scan failed when it tried to flip it.
- The scan summary and its notes can now be selected and copied (owner, test 3).
- Report page: the report and the self-test each have their own box and their own copy button; running the
  self-test no longer replaces the report or the clipboard (owner, test 5).
- Owner's 0.1.0 test (2026-12-09): all 5 steps passed; whole C: scanned in 89 s (about 790,000 files, 237 folders
  without access); self-test all passed.

## 0.1.0 — Look: space and speed (2026-12-08)

- Displayed name **Cetox PC**. Installs with **Cetox-win-Setup.exe** into the user folder (no admin rights) and
  updates itself from GitHub releases, only after asking (Velopack, MIT).
- **Overview:** Windows edition, version and build; free space per drive with a warning under 10 %.
- **Space:** scans a drive or folder; biggest folders (a tree) and the 100 biggest files; unreadable folders,
  junctions and OneDrive cloud-only files are reported, not counted wrongly. Stop at any time.
- **Startup apps** (read-only list with on/off state) and **Running apps** (memory and processor right now).
- **Report:** a copyable text with the user folder shown as %USERPROFILE%; **self-test** with "Run self-test".
- **About:** version, "check for updates when Cetox starts" (asked once at first start), "Check for updates".
- Automatic tests on every push: 43 unit, 11 Windows, a performance test (50,000 files scanned in 0.2 s on the
  runner), end-to-end report and self-test, and a page test that photographs every page and fails on any
  accessibility error (Axe.Windows). A scan of the runner's whole C: (1.2 million files) took about 7 minutes.
- A cold code review before the release found 12 points; 10 are fixed (OneDrive folders were counted as
  0 bytes, some errors could leave "Scanning…" on screen, the report could show a work OneDrive name, and more).
  Details: `docs/reviews/2026-12-08-code-review-0.1.md`.
- Owner's report on 0.0.1: all 5 checklist steps passed on the test PC; no Windows or antivirus warnings.
- The repository was recreated with a clean history (2026-12-08); 0.0.1 is not re-released.

## 0.0.1 — smoke test (2026-12-07)

- One window that only reads: Windows edition, version and build, free space per drive.
- "Copy results" puts a short report on the clipboard. The report holds no PC name, user name or path.
- Ships as a zip with a folder (no installer, no admin rights, nothing unpacked to the temp folder).
- Purpose: check whether antivirus, SmartScreen or local policies allow Cetox on the test PC before real features.

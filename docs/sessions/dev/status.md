# dev — status
Updated: 2027-01-02, 0.17.1 in work · Chat: Dev team (code, tests, CI, releases)
## State
**0.17.1 (`55f3cb6` on `v0.17.1`) is ready as far as the inbox goes and waits for the rest of the second blind test.** Items 164-169 and 171-174 are built and reviewed.
Nothing merged, nothing published.
**Resume:** further faults of the blind test (item 170), then final checklist, release notes and hand-over.
## Needs the owner
Nothing now.
## For the Project Lead
- **166, how:** a very large cleaning is stored as several ordinary batches that share an id. 0.17.0 can show and restore each of them (as several batches). HLD-01,
  HLD-02 and HLD-09 hold for each part as before. No limit on the number of files is left.
- **167:** new entry WAY-09. What is left is the room for the lists on the Windows drive; the review asks for it at every tick and says why the way is off.
- **168:** own changes are named for embedded tool caches and for package caches. Classic Teams and Spotify hold no work of a person.
- **The action log** keeps up to 400 MB of older files (was 40), so one very large cleaning does not push out its own beginning.
- **CI:** the minutes-long holding tests run beside the others; faults on purpose are shared by four machines (minutes instead of 22); "large" is a new run by hand.
- **166, measured on the build machine with 300,000 files:** look 1.3 s, list 1.4 s, hold 4 to 5 min; restoring takes about 50 min there (its C: is slow).
- **169, tried on the build machine:** "End task" on Task Manager's first page only asks the window to close; Cetox refuses while it works. The checklist says so.
- **171:** names of files and folders count, also in Program Files. The price of "in doubt not offered": most apps built on a browser keep a database, so their folders are
  no longer offered.
- **172:** folders from 1 MB are kept of the last two scans; "at least" where the size before is not known, also against a scan of 0.17.0.
- **173:** new entry DUP-11, NEV-02 reworded. The card is there at the tick, says that Cetox still compares, and also when it could not compare. The button stays on.
- **174:** all five done. A startup entry for everyone that is gone no longer stops the whole job.
- Report: `docs/reviews/2027-01-02-code-review-0.17.1.md`.
- The owner said on 2027-01-02 that I may report to your session directly; I do so when I stop.
## Done since last update
- [x] 164 · [x] 165 · [x] 166 · [x] 167 · [x] 168 · [x] 169 · [x] 171 · [x] 172 · [x] 173 · [x] 174 · [ ] 170 (waits for the rest of the blind test)
- Tests by a fresh helper without the code, seen failing first: 7 Windows, 3 Core. For the review: 4 of 5 seen failing; the fifth (a folder's date) used a wrong date and is
  proven by a fault on purpose instead.
- 171, 172, 174: tests by a fresh helper without the code, seen failing first: 22 Windows, 98 Core. 173: another helper, 28 of 35 Core tests failing on an empty part; its
  screen test was not seen failing. The tests for the review's points came with the fixes, so they were not seen failing either.
## Tests changed after a failure (D-079)
- **The rule changed (APP-01):** the older startup tests now make the entry first; one that is not there is "gone".
- **The rule changed (SPC-03):** the older test for a new folder now expects "at least".
- **A time in a test:** "a reader that hangs" gave another reader 0.1 s; a busy build machine needed more, now 1 s. In Cetox the limit is 20 s.
- **The rule changed (HLD-12):** a list too long for one batch is refused by `Begin` as "list not written"; the message "too many files" is gone.
- **Fault of the test:** the hard end while holding was thrown inside one file, where Cetox catches every unknown error on purpose; it comes from the progress now. This
  failure showed a **real fault**: after an unknown error the next part went on. Fixed, with a test and a fault on purpose.
## Before: 0.17.0
- **151–160, 162:** tests first, then the fixes. **161:** requirements made clear in `requirements.md` and `docs/SECURITY.md`.
- **The five rules without a test (163):** WAY-05, LOK-09 and DUP-03 had one already; new are screen tests for WIN-03 and "a leftover is offered", which passed at once.
- **CHK-01 to CHK-04:** tests by a fresh helper without the code, seen failing, then the code. Classic Teams, Spotify, package and embedded tool caches have a tick box;
  old downloads are offered file by file. OneDrive stays with Windows' own way.
- **Helper review part 2** and its fixes.
## Tests changed after a failure (D-079)
- **The rule changed (CHK):** `Only_safe_places_can_be_planned` is now "Safe and Check first"; `Programs_are_named_only_for_places_that_exist` expects 9 places
  instead of 7; `HonestyTests` no longer expects Windows' own way for old downloads. **D-088:** the Windows temp test selects "Delete permanently" itself.
- **Fault of the test:** two LOK-05 tests read a folder that was not really closed, so their first failure had the wrong reason; the folder is really closed now.
- **Fault of the test:** "old downloads never go as a whole" expected an empty list; Cetox refuses outright, which is stricter.
- **Worth your look:** "only old files in Downloads are offered" expected files beside a protected folder; see "Your choice" above.
## Evidence
- **0.17.1:** run 53289349262 (`55f3cb6`): green. 1,783 Core and 254 Windows tests, the screen tests, both Windows versions, the long holding tests. Faults on purpose: 50 of 50 on
  Windows (run 53289350924) and 39 of 39 in Core (in the cloud container).
- 300,000 files held, stopped while restoring, restored to the last file: run 53284894599 on `0a31fd8`. Not repeated since; the code that holds and restores did not change.
  Judging the ways took 0.6 s per tick there; made faster afterwards, not measured again.
- Tests seen failing before the code: run 53286992355 (`07962c2`).
- Run 53208539602 (`44461e0`): green. 1,573 Core, 222 Windows, 76 screen tests, the performance tests, both Windows versions, install and update test.
- Seen failing before the code: runs 53197862200, 53199257488 (blind test), 53203199377 (CHK, Core and Windows), 53203405093 (review part 2).
- The CHK screen tests were not seen failing: that build stopped at the Windows tests.
- Rules broken on purpose: 41 of 41 on Windows (run 53210203895, `44461e0`) and 31 of 31 in Core (in the cloud container, without the tests that only pass on Windows).
  The run before caught 40 of 41: the test for names Windows cannot handle stood in the Core project, which that run does not use; it was moved.
## Not verified
- Classic Teams and Spotify themselves (made-up folders only). Task Manager itself. Store apps and tasks on a real PC. A real Windows shutdown.
- The wide Clean up page has no screen test (small screen of the build machine).
- Four fixes of review part 2 have no test, or only for their count: see its table.
- Whether Google Drive registers its folder with Windows; why the administrator helper once did not end by itself.
## Changes on GitHub
- `v0.17` pushed in steps, "ci" started by hand twice (faults); `sessions`: this status. Nothing on `main`, no settings, deletions or force-pushes.
## Inbox items handled
- [x] 2026-12-31 141 to 150. [x] 2027-01-01 151 to 163.

The status of 0.16.0, as written before.

## State
**0.16.0 is published** (2026-12-31, 17:18 UTC, tag on `d23119a`, 5 files, immutable; run 52997103226 green, approved by click). The update list that
Cetox asks names 0.16.0. Stopped here: the release is out and the owner tests (rule 2a).
## Needs the owner
1. **The ten steps** in `docs/TESTING.md`; from step 7 the diagnostic log goes to the Project Lead (time of the log lines, item 132).
## For the Project Lead
- `docs/STATUS.md` on `main` still says that 0.16.0 waits for the yes. I did not push to `main` again: his yes was for the release.
## What is in 0.16.0
- **Clean up in its new layout** (130, 131, 140): four cards as tabs, "Ticked" and "Holding area" at the right, files and log in the main part.
- **The log no longer costs seconds** (132): a small log (1 MB), older ones put aside and still readable, the second copy written beside the work.
  The line is still on the disk before the first file goes (ACT-01, tested). The gain on his PC is **not measured**: checklist step 7 brings it.
- **Review rows** with triangle and pin (133); **Space**: "Open Videos" in the folder card (134, 139); **sign-in check** is called "Cetox PC" in Task
  Manager and its box follows Task Manager (135).
- **Update check** answers within 20 seconds or says that it could not (129); **error codes** explained; **advice about memory and drives**;
  **size of duplicates** can be chosen.
## My choices, please look at them
- **Narrow window (130):** the two cards stand side by side below the list, not as a row below the tabs. This starts below about 1,080 pixels of
  window width. Review stays in view and the
  list keeps its width.
- **After a second look** the category the owner had open stays open while it holds something. The inbox says "the first that holds something";
  that rule applies when he chose none, or when his is empty.
- "Largest first" (the biggest files of a place) is folded; one click opens it.
## Tests changed after a failure (D-079)
- **Real faults, fixed in the program:** on Windows the older log files were counted wrongly; screen readers kept the old list after a second look;
  the website picture had the side panel in its narrow form; one sentence in the review was cut off.
- **Fault of the test, test changed:** an empty category has no list; sizes under 1 KB say "bytes"; a button that is off cannot take the keyboard;
  the drawn part of a long list is compared, not the part scrolled away; two names in the helper's tests did not match the page.
- **A wait of 50 ms** in the test "after a restore the next look finds the files": the log is now quicker than one tick of the file clock of Windows
  (about 16 ms). No user is that quick.
- Older screen tests open the right category first, and wait while the page says "Reading the log…" (it is read beside the window since 0.16.0).
## Evidence
- `e31943e`, run 52994660248: green, both Windows versions (1,331 Core, 188 Windows, 47 screen and 6 speed tests; 0.15.0 → 0.16.0 → back → uninstall).
- After it only the checklist changed.
- Rules broken on purpose: Windows 30 of 30 (run 52994677483), Core 19 of 19 here.
- Two helper reviews, 25 points, all fixed (`docs/reviews/2026-12-31-code-review-0.16.md`). The fixes after the second review were checked by
  tests and pictures, not by a third reading.
## Not verified
- The battery against an earlier value (137). A failing drive, hardware RAID or Storage Spaces, Narrator, Windows 10 on a real PC.
- HWA-02 "only while Cetox is open" has no test of its own.
- Corrected (142): on GitHub the privacy check does read the private word list; only runs outside GitHub go without it.
## Item 118
- D-16 (0.17.0) is against HLD-02: recommended to drop it. R-14 only while Cetox is open (NFR-09). No other conflict found.
## Changes on GitHub
- `v0.16` made and pushed (`main` merged in); "ci" started by hand on it (faults); `sessions`: this status. `v0.16` merged into `main` with the owner's yes; the release job made the tag and release v0.16.0. No settings,
  visibility changes, deletions or force-pushes.
## Inbox items handled
- [x] 2026-12-31 114, 118, 122-124, 127-140. (136 and 137 only noted.) 117: the 0.16.0 part; the rest is 0.17.0.
- [x] 141, 142: read; nothing more goes to `v0.16`, and the Project Lead merges from the next version on.
- [ ] 143, 144: for the fresh session on `v0.17`; not started here.
- [x] 2026-12-27 92: the guard was seen refusing a force-push (dry run).
## Next
- A fresh chat for 0.17.0 or the blind test, as the Project Lead decides.

The hand-over of 0.15.0 follows, as written before it was published.

## State
**0.15.0 is ready and handed over on `v0.15` (`16ff060`). Not published.** Items 109-112 and 116 are done and the build is green, as
asked. Stopped here because it is handed over and the owner's yes is needed (rule 2a, 2b).
## Needs the owner
1. **Publish 0.15.0? (recommended: yes)** Then: merge `v0.15` into `main`, wait for the green run, his approval click. The release job now
   keeps the files 7 days, so the click may wait.
2. **A secret for the privacy check (recommended: yes, no hurry).** The public repository holds eight private words as short hashes,
   and such hashes can be guessed. The check can now read the words from a secret on GitHub instead: Settings → Secrets and variables
   → Actions → New repository secret, name `CETOX_PRIVATE_WORDS`, value: the words, separated by spaces. He types them there, not in a
   chat. After that I remove the hashes. (They stay in the history.)
3. **Two GitHub switches (recommended: yes, free):** Settings → Advanced Security → "Dependabot alerts" and "Dependabot security updates".
   GitHub then proposes a fix when a library has a known hole. Until then only a build notices it.
4. **Start the next Dev chat with the repository already chosen,** so that the never-do guard loads (item 92).
## What is in 0.15.0
- **Security (group 6):** one administrator prompt per cleaning; the helper removes only files of its own list; libraries fixed by version
  and fingerprint; their licences ship with the program; plain update errors; names hidden in reports; one walk per look.
- **The owner's 0.14.0 test (101-108):** folders fold up in the review; Stop answers at once (2 to 12 ms on CI, ended after 0.3 s); restored
  files are found at the next look; times per part in the log.
- **Test gaps (109-112):** below. **116:** the box is called "Hide file and folder names".
- Two helper reviews, 19 points: 18 fixed, 1 left on the safe side (`docs/reviews/2026-12-31-code-review-0.15.md`).
## Test gaps: results
- **109:** three new cases failed before the fix and pass now.
- **110:** tests find each file in the bin with its content. The suspicion was right: a file that was gone although Windows reported an
  error was called done without looking. Now it counts only when it is found in the bin; otherwise the result says so. I know of no
  case where this really happened.
- **111:** the six faults are caught, each seen failing.
- **112:** `tools/break-rules.mjs` breaks one rule at a time. Windows, first run: **18 of 27 caught. These nine stayed green:** a move may
  overwrite a file; the changed time is not compared; a switched-off bin counts as there; a held file without a fingerprint is put back; a
  batch starts without its list; a batch with a list too large starts; a holding folder open to others, or with inherited permissions, is
  used; after a crash the held copy goes without comparing. The code was right in all nine. Tests added, second run: **27 of 27.** Core:
  14 of 14. No extra branch was needed (workflow "ci" by hand, "faults" ticked).
- **115:** the step of 13 December is gone and the test passes without it. I looked at the 24 commits that changed only tests: one more is worth
  knowing. Since `e6498aa` (21 December) an accessibility error counts only when a second scan finds it too, because of the list on Running
  apps that refreshes itself. A short real error there could stay unseen. Not changed; the blind test should look at that page. Commits
  that changed code and tests together were not checked for this.
## Item 118: review points against decisions, a first look
- **D-16** (0.17.0: restore a held file without a fingerprint after a warning) is against HLD-02 and a test that exists now. Recommended: drop it.
- **R-14** (0.17.0: note free space daily while Cetox is open) is allowed by NFR-09 only while the user has Cetox open. Say so in the entry.
- **F-13** (one word for one thing) must keep the words of the requirements ("Keep this one", "Tick all Safe places").
- U-14 to U-16 change colours: only inside D-031 and D-043. I found no other conflict; I repeat this for each point before building it.
## Evidence
- `6974bed`, run 52943665653: green, both Windows versions (1,052 unit, 151 Windows, 32 screen, 4 speed tests; 0.14.0 → 0.15.0 → back →
  uninstall). After it only documents changed (`16ff060`). Faults: runs 52941796162 and 52945571680. 187 tools tests pass.
## Not verified
- A real Windows prompt with Yes (the build machine shows none; he has no password). A real battery: it is read in a new way, checklist
  step 2. A OneDrive folder moved by a link on a real PC. Narrator, a real contrast theme, Windows 10 on a real PC.
- Why small files take so long on the test PC (106): not known. 0.15.0 writes the times; checklist step 9 brings them.
## Changes on GitHub
- `v0.15` made and pushed (`main` merged in); "ci" started by hand twice on it (faults); `sessions`: this status. No releases,
  tags, settings, visibility changes, deletions or force-pushes.
## Inbox items handled
- [x] 2026-12-31 95-100, 101-113, 115, 116: done (113 through 116).
- [x] 2026-12-27 92: done; the guard does not load in a chat that adds the repository afterwards.
- [ ] 114: 0.16.0 (new tests name their entry already). 117: 0.16.0 and 0.17.0. 118: first look above, repeated before building.
## Next
- After the yes: publish 0.15.0; the blind test; then 0.16.0 in a fresh chat, tests from the requirements first (D-079).

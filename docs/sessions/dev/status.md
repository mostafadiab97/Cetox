# dev — status
Updated: 2026-12-31, late evening, 0.17.0 in work · Chat: Dev team (code, tests, CI, releases)
## State
**0.17.0 on `v0.17` (`1524128`): items 146 and 150 are built and green; everything except the "Check first" places (CHK) is in.** Not merged, not
published. Stopped here: the owner said again that CHK waits for the blind test (D-086), and no open review point of 0.17.0 is left but CHK.
**Resume:** faults of the blind test from the inbox; then CHK-01 to CHK-04 (tests by a fresh helper first, then code), helper review part 2, checklist,
version freeze.
## Needs the owner
Nothing.
## For the Project Lead
- **Please start the blind test of 0.16.0;** the Dev team waits for its faults.
- New entries by the Dev team: **APP-05** (item 146) and **ACT-11** (clean stop when Windows shuts down).
- **SPC-03 changed a little:** free space is kept for the newest 400 days *with a reading* of each drive, no longer "400 days back".
- Item 150: with nothing held, the cards are about 108 pixels high (before: 126 and 129). With a held batch they are still about 210,
  because Restore, Files and "1 more batch" need the room; the left card is then half empty, as "same height" asks.
- Still open from before: Brand's `website/index.html` says that Store apps and scheduled tasks are not in Cetox (true until 0.17.0 is out); in the
  website picture of Startup apps the columns are cut off too early (only in the picture tool).
## Done since last update
- **146 (APP-05):** Startup apps reads Windows again when the page or the window comes to the front; ticks, the selected row and the keyboard stay. If nothing
  changed, the list is not touched. If the new reading fails, the list on screen stays and the diagnostic log has a line.
- **150 (LOK-12):** in a narrow window both cards are equally high and lower; Review and "Show log" stand beside the text.
- **A PC clock years ahead** no longer wipes the free-space and memory history (it was "found, not fixed" in the last status).
- **Shutdown during a cleaning (R-12)** now has a screen test: every window of Cetox agreed, Cetox ended after 0.5 s with 445 of 4,000 files moved, the next
  start found nothing unfinished, and Restore brought all files back.
## Done earlier in 0.17.0
- **Map** (MAP-01, MAP-02), **APP-03**, words (144), **no text cursor in copy-only text, focus ring instead** (145; `DetailText` too, `ReportBox` had none).
- **HWA-02** has its test. **Group 8:** all points of the plan (D-16 dropped as decided).
- **Helper review, part 1:** six points, all fixed (`docs/reviews/2026-12-31-code-review-0.17-part-1.md`). The heavy one: names of scheduled tasks
  can hold the account or the PC and would have stood in the reports. The fixes were tested, not read a second time.
- **Administrator helper:** in one build it did not end by itself when nobody answered. The likely cause (Windows' own closing code waiting for ever)
  is **not proven**; it now ends in a way that does not depend on that code.
## Tests changed after a failure (D-079)
- **Changed because the rule was the fault:** `One_reading_per_drive_per_day…` expected old days to go by age; that rule wiped the history.
- **Fault of the test, test changed:** the shutdown test also asked Windows' own text input windows, which say "no" while they are being closed; it now
  asks Cetox's own. The held-batches test expected the wide layout, but the build machine's screen (1024 wide) always has the narrow one.
- **Real fault, fixed in the program:** the cards were still too high in the first try (heading on two lines).
- Seen failing before the code: APP-05, both card tests, both history tests. Written by the Dev team, not by a fresh helper.
- From the last status: the empty publisher cell (real fault); the map, F5 and `TextFormatTests` tests (fault of the test).
## Evidence
- Run 53030620050 (`1524128`): green. 1,512 Core, 195 Windows, 62 screen tests, no accessibility errors, both Windows versions.
- Rules broken on purpose: 35 of 35 on Windows, at `1cef9c8` (run 53013724122); not run again since.
## Not verified
- Item 146 with Task Manager itself: the test changes the same registry value Task Manager does.
- The wide Clean up page has no screen test (small screen of the build machine); only its website picture was looked at, before the last small change.
- A real Windows shutdown: the test asks Cetox the question Windows asks, it does not end the session.
- Store apps and tasks on a real PC. Whether Google Drive registers its folder with Windows.
- Why the administrator helper once did not end by itself: likely cause fixed, not proven.
- Today's changes were not read by a helper; they go into review part 2.
## Changes on GitHub
- `v0.17` pushed (`main` merged into it), "ci" started by hand twice; `sessions`: this status. Nothing on `main`, no settings, deletions or force-pushes.
## Inbox items handled
- [x] 2026-12-31 141, 142, 144, 145, 146, 147 (read), 149 (the line is on the page), 150.
- [ ] 148: 146 and the review points are done; waiting for the blind test.
- [ ] 143: all but CHK, the checklist and the hand-over.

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

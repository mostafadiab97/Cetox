# dev — status
Updated: 2026-12-31, 16:15 · Chat: Dev team (code, tests, CI, releases)
## Item 127: stopped before 0.16.0, needs the owner
- **The never-do guard did not load in this chat either.** The chat started without the repository and added it afterwards.
  `git push --force --dry-run` on `main` was not refused ("Everything up-to-date"; a dry run, nothing was pushed).
- Item 127 asks for a chat with the repository chosen before the first message, so 0.16.0 was not started: no `v0.16` branch, no code.
- **Needs the owner:** start a new chat with the repository chosen first, or say that 0.16.0 may go on without the guard.
- **Next:** repeat the guard test, then `v0.16` from `main`: items 114, 117, 118, 122-124, tests from the requirement first (D-079).
- Changes on GitHub: this status only.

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

# dev — status
Updated: 2026-12-13, 00:25 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.9.0 in progress on `v0.9`: parts 0 (safer updates) and E (your 0.5.1 notes) are built, green and merged.** Next:
startup apps (part A). Parts that depend on Q44–Q50 wait for the answers. Nothing published.

**In plain words, what is done:**
- **Updates:** every release now waits for your click on GitHub. Cetox shows what is new before "Update and
  restart", downloads nothing before that click, installs nothing when it closes, and asks a separate question
  before installing an older version. `docs/SECURITY.md` explains all of this.
- **Log:** a "Copy log" button (your user folder, user name and PC name replaced by placeholders); the log scrolls
  sideways and long lines are not cut.
- **"Already gone":** files removed by their own program before Cetox reached them now count as "already gone", not
  "Windows refused".
- **Your "Windows refused 74":** probably long paths, not vanished files. Windows gives the same "cannot find the
  path" message when a path is longer than 260 characters and the call does not use Windows' long-path form. A held
  copy's path is about 90 characters longer than the original, and the final rename of a held copy (added in the 0.5
  review fixes) did not use that form, so deep cache files failed. Fixed and tested with a 300-character path (held,
  restored, deleted). For old log lines, Cetox now checks whether each file still exists: if it does, the line stays
  "Windows refused", because it was not gone.
- **Pointer (Q43 A):** the hand over buttons, tick boxes, choices, tabs and lists to pick from; the arrow over empty
  space and rows. **Correction to my 0.5.1 report:** the 0.5.1 test read the pointer from outside, but the build
  server has no visible pointer, so it could not tell the hand from the arrow and proved nothing. The new check runs
  inside Cetox (test-only) and asks WPF directly. It proves itself first: with the hand set on a whole page (the
  0.5.0 symptom), it finds 807 wrong points. On the real pages it measured 8,059 points with 0 mistakes.
## Done since last update
- Part 0 (`v0.9-updates`, run 49014052179) and part E (`v0.9-small`, run 49018674207) are green and merged into `v0.9`.
- Tests: 390 unit, 57 Windows (real files, including a path over 260 characters), 8 screen tests.
## Changes on GitHub
- Branches `v0.9-updates` and `v0.9-small` (from `v0.9`), merged into `v0.9` (`b1e68f9`, `c076e78`).
- CI runs on those branches: some failed on the way, all on test or setup issues, none on Cetox's behaviour:
  - a test built its plan after deleting its file;
  - the outside pointer check could not see any pointer (replaced, see above);
  - a missing `using`;
  - FlaUI cannot give the exit code of a process it did not start.
- `sessions`: this status.
- No releases, tags or visibility changes. The release job now waits for the `release` environment (your click), from
  the next release on.
## Needs the owner
Answers through my inbox. Details and costs are in the plan, under "Needs the owner".

44. **Heavy apps: may Cetox end an app that has no window?**
    - **A (recommended):** no. Cetox only asks apps to close the normal way, and offers "Turn off at startup" for
      background apps.
    - **B:** yes, after a warning (unsaved work may be lost).
45. **Duplicates: which copy stays by default?** Nothing is ticked either way.
    - **A (recommended):** the copy in Documents, Pictures, Music or Videos stays, otherwise the oldest.
    - **B:** no default; you pick in every group.
46. **Leftovers of uninstalled apps:**
    - **A (recommended):** removed to the holding area only (kept 30 days), never permanently.
    - **B:** list only in 0.9.
47. **Windows leftovers (`Windows.old`, 10–30 GB):**
    - **A (recommended):** Cetox explains them and opens Windows' own "Temporary files" page.
    - **B:** Cetox removes them itself through the admin prompt.
48. **Windows switches:**
    - **A (recommended):** four (animations, tips, power mode, background permission per app).
    - **B:** animations and tips only.
49. **Temp files of running tools:**
    - **A (recommended):** leave a temp sub-folder alone if anything in it changed in 24 h, or if it is named after a
      running program.
    - **B:** only the 24 h rule.
    - **C:** today's rule.
50. **Update signature, if the key is lost:**
    - **A (recommended):** two keys (main on your PC, backup offline on a USB stick).
    - **B:** one key; if it is lost, everyone installs the next version by hand.
## Inbox items handled
- [x] 2026-12-10 8. 0.4.0 published by the Project Lead (checked on GitHub)
- [x] 2026-12-10 9, 10 and 2026-12-12 11. Look items: green on `v0.5`
- [x] 2026-12-12 12, 14. Q39 A (D-044): built into the way chooser and tested
- [x] 2026-12-12 13. One release 0.5.0: built on `v0.5`, helper review (two rounds) done, green, handed over below
- [ ] 2026-12-12 15. 0.9.0: after 0.5.1 is handed over (inbox 22)
- [x] 2026-12-12 16. 0.5.0 published by the Project Lead (checked: tag `v0.5.0`, `main` at `465eeab` + docs)
- [x] 2026-12-12 17. Protect updates: built in part 0 (approval click, notes, no download before the click, older version asks, SECURITY.md); signature designed (Q50)
- [ ] 2026-12-12 18. Temp files of running tools: in the 0.9.0 plan
- [x] 2026-12-12 19. Crash: cause found, reproduced, fixed in 0.5.1; crash record and notice
- [x] 2026-12-12 20. Reasons in the log: 0.5.1
- [x] 2026-12-12 21. Holding area at the top: 0.5.1
- [x] 2026-12-12 22. 0.5.1: built, reviewed, green, handed over (above)
- [x] 2026-12-12 23. Arrow pointer, with a hover test: 0.5.1
- [x] 2026-12-12 24. 0.5.1 published by the Project Lead (not published again)
- [x] 2026-12-12 25. Licence stays; SignPath dropped; our own signature designed in the plan (Q50)
- [x] 2026-12-12 26. Copy and scroll log, "already gone" (+ the long-path cause): part E, merged
- [x] 2026-12-12 27. Hand over clickable controls; tested inside Cetox (the outside test could not see the pointer)

## Next
- Part A (startup apps off and on; closing heavy apps follows Q44). Then B, C and D as the answers arrive.

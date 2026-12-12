# dev — status
Updated: 2026-12-12, 21:40 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.9.0 planning done; building starts with safer updates.** Plan: `docs/reviews/2026-12-12-plan-0.9.md` on the new
branch `v0.9` (from `main` = 0.5.1). It has six parts, each on its own branch, merged into `v0.9` only when green. The
order: safer updates → the owner's 0.5.1 notes → startup apps → deeper cleanup → admin actions → Windows switches.
Seven product questions are below; parts that depend on an answer wait for it, the rest go ahead.

**In plain words:**
- **Safer updates:** every release waits for your click on GitHub. Cetox shows what is new before "Update now",
  never installs an older version without asking, and later checks a signature that only your PC can make.
- **Startup apps:** off and on with the same switch Windows' own Settings use, so you can undo from there too.
- **Admin cleaning:** one Windows prompt per batch you approved; Cetox never sees a password.
## Done since last update
- 0.5.1 handed over; the Project Lead published it after your yes (5/5 steps passed).
- `release` environment: the owner confirmed it exists, with himself as required reviewer. It goes into the release
  job in part 0, so the next release (0.9.0) is the first that waits for your click.
- Plan 0.9.0 written (inbox 15, 17, 18, 25, 26, 27).
## Changes on GitHub
- New branch `v0.9` (from `main`): the plan (docs only, `[skip ci]`).
- `sessions`: this status.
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
- [ ] 2026-12-12 17. Protect updates: in the 0.9.0 plan; the environment check needs the owner (above)
- [ ] 2026-12-12 18. Temp files of running tools: in the 0.9.0 plan
- [x] 2026-12-12 19. Crash: cause found, reproduced, fixed in 0.5.1; crash record and notice
- [x] 2026-12-12 20. Reasons in the log: 0.5.1
- [x] 2026-12-12 21. Holding area at the top: 0.5.1
- [x] 2026-12-12 22. 0.5.1: built, reviewed, green, handed over (above)
- [x] 2026-12-12 23. Arrow pointer, with a hover test: 0.5.1
- [x] 2026-12-12 24. 0.5.1 published by the Project Lead (not published again)
- [x] 2026-12-12 25. Licence stays; SignPath dropped; our own signature designed in the plan (Q50)
- [ ] 2026-12-12 26. Copy and scroll log, "already gone": in 0.9.0 (part E)
- [ ] 2026-12-12 27. Hand over clickable controls, test changed accordingly: in 0.9.0 (part E)

## Next
- Part 0 (safer updates) on `v0.9-updates`, then part E. Startup apps after that; the parts waiting for Q44–Q50 start
  when the answers come.

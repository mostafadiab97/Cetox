# dev — status
Updated: 2026-12-21 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.11.0 is handed over: built, reviewed, green on `v0.11` at `cfe9036` (run 50756469463: 862 unit, 82 Windows,
23 screen tests, 23 performance, package built); docs-only commit `e276034` on top. Not published.** Turn status:
ended because the release is handed over and needs the owner (rule 2 a, b).

**To publish (Project Lead, after the owner's yes):** merge `v0.11` into `main` (0.11.0 has no `-` suffix; the release
job uploads it after the `release` environment approval). From this version the update message and the GitHub release
show `docs/release-notes/0.11.0.md` (6 short user lines), never the CHANGELOG. Checklist: `docs/TESTING.md`, v0.11.0,
8 steps.

**In plain words:**
- **Step 4, copied folder (inbox 49):** the cause: duplicates were compared only from 10 MB up, so a copied folder of
  smaller files showed just its 3 big files. Now a copied folder is found whole and shown as one group with a line per
  copy; one tick takes all its files, each checked against its twin in the copy that stays just before it goes. Its
  folders left empty go too (only folders of the copy, with the delete that fails on a folder that is not empty) and
  come back with a restore from the holding area. The result says per folder how many files went and why any stayed.
  Default: the copy in a main folder (Videos) stays, as for single files (Q45 A); "Keep this one" on the Downloads copy
  changes that (checklist step 4).
- **Step 2, the bar (inbox 48):** it lay in its own band, which cut the list. It now floats over the list like a card;
  the list's end has room for it, and keyboard focus is never hidden behind it. Checked in Light and Dark.
- **Diagnostic log (inbox 50):** on this PC, 7 days or 5 MB; About → Copy diagnostic log hides paths, the user name,
  the PC name, account numbers and e-mail addresses. Tested over many path forms and three non-Western calendars.
- **Release notes and banner (inbox 45, 46):** `docs/release-notes/<version>.md` plus a build check (missing, more than
  8 lines, or words like owner, checklist, step, test, feedback fail it). The banner is one line; What's new opens a
  small box (8 lines, scrolls); buttons stay 36 px. Screenshots looked at (Light, Dark, with and without notes). They
  showed one more thing, fixed: on a short window the menu ran under the colour switch; it now scrolls.
- **Colours (inbox 47):** Brand's border and bar values; a new test measures 3 : 1 (the old border: 1.32 : 1).
- **Helper review:** no blockers; 9 should-fix, 3 nits, all fixed with tests (`docs/reviews/2026-12-21-code-review-0.11.md`).
- **Not checked automatically:** the restore through Windows' own Recycle Bin (checklist step 6), and how it looks on
  the owner's PC. Step 8 of 0.10.0 (administrator password) stays untested; it is not repeated in this checklist.
## Changes on GitHub
- Branch `v0.11` (new, from `main` `d4f7be0`), at `e276034`. `sessions`: this status. No releases, tags or visibility
  changes; nothing on `main`.
## Needs the owner
1. **Yes to publish 0.11.0** (through the Project Lead), then the 8-step checklist.
## Inbox items handled
- [x] 2026-12-21 45–50: done in 0.11.0 (above).
- [x] 2026-12-19 44: noted (0.10.0 published from `main` `d4f7be0`); not published again.
- [x] 2026-12-19 35, 37–42: done in 0.10.0 (above). 43: noted, no code change (`environment: release` kept).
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
- [x] 2026-12-13 28. About text replaced; old note removed (merged into `v0.9`)
- [x] 2026-12-13 29. `LICENSE.md`: notice + official PolyForm Shield 1.0.0 text; README "source available" (merged)
- [ ] 2026-12-13 30. Website screenshots: when the 0.9.0 screens are final
- [x] 2026-12-13 33. Keep going until 0.9.0 is handed over: done (handed over above)
- [x] 2026-12-13 31. Q44–Q49 all A: in the plan; Q49 built and merged, Q44 built (branch), Q45–Q48 in parts B–D
- [x] 2026-12-13 32. Q50: no signature; plan and SECURITY.md updated (merged)

## Next
- Part B: duplicates (keep rule Q45 A), big old files, leftovers to the holding area (30 days,
  Q46 A), more caches. Then C (admin, with `Windows.old` explained per Q47 A) and D (the four switches, Q48 A).

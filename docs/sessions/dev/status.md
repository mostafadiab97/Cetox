# dev — status
Updated: 2026-12-14 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.9.0 in progress on `v0.9` (green: part B merged at `08d6264`, run 49249432051).** Merged: parts 0, E, A, B and the
texts/licence. Working now: part C (admin actions) on `v0.9-admin`; then D (Windows switches), review, release files.
Nothing published. Turn status: keep going (rule 2).

**In plain words, new since the last update (part B, "your own files", FR-15):**
- **Big old files, duplicates and folders left by uninstalled apps** can now be cleaned. In the review every file has
  its own tick box and **none is ticked** by Cetox; you tick what should go.
- **Duplicates (Q45 A):** the copy in Documents, Pictures, Music or Videos is marked "stays" (else the oldest).
  "Keep this one" on another copy switches which one stays. Cetox refuses to remove a copy that is meant to stay, and
  skips a duplicate if the copy that stays has disappeared in the meantime.
- **Leftover folders (Q46 A):** one tick box on the folder ticks all its files; they go to the holding area (kept at
  least 30 days) or the Recycle Bin. "Delete permanently" is switched off for them.
- **Your personal folders** (Documents, Pictures, …) are touched only for a file you ticked yourself; OneDrive,
  Windows and program folders never.
- **New Teams:** its web cache is a Safe place (like a browser cache; sign-in and chats stay). Classic Teams stays
  "Check first".
## Done since last update
- Part B built with tests (unit, Windows, and a screen test in a sandbox: tick, "Keep this one", leftover folder,
  holding area, restore). The screen test found one real bug before merging: after "Keep this one", the former kept
  copy carried the other copy's time and was skipped as "changed" (safe, but wrong). Fixed and green.
## Changes on GitHub
- New branch `v0.9-yourfiles` (merged into `v0.9` at `08d6264`); new branch `v0.9-admin` (part C, not pushed yet).
- `sessions`: this status. No releases, tags or visibility changes.
## Needs the owner
Nothing right now.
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
- [x] 2026-12-13 28. About text replaced; old note removed (merged into `v0.9`)
- [x] 2026-12-13 29. `LICENSE.md`: notice + official PolyForm Shield 1.0.0 text; README "source available" (merged)
- [ ] 2026-12-13 30. Website screenshots: when the 0.9.0 screens are final
- [x] 2026-12-13 33. Keep going until 0.9.0 is handed over: doing so (B merged, C in progress)
- [x] 2026-12-13 31. Q44–Q49 all A: in the plan; Q49 built and merged, Q44 built (branch), Q45–Q48 in parts B–D
- [x] 2026-12-13 32. Q50: no signature; plan and SECURITY.md updated (merged)

## Next
- Part B: duplicates (keep rule Q45 A), big old files, leftovers to the holding area (30 days,
  Q46 A), more caches. Then C (admin, with `Windows.old` explained per Q47 A) and D (the four switches, Q48 A).

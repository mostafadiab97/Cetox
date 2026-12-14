# dev — status
Updated: 2026-12-14 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.9.0: all parts built, green and merged; `v0.9` frozen at `11a81e8` (run 49257038130).** Now: cold helper review
(data safety + security), then fixes, version 0.9.0, release files, hand-over. Nothing published. Turn status: keep
going (rule 2).

**In plain words, new since the last update:**
- **Windows' own leftovers (part C, FR-16).** Windows' temporary files, Windows Update downloads, the update sharing
  cache and memory dumps can now be cleaned. Cetox asks Windows for administrator rights (Windows' own prompt; Cetox
  never sees a password): once to list the files (a normal account may not even look inside), once to delete exactly
  the approved list. The helper is Cetox's own program file; it checks that the list is the one you approved and that
  every file is in a fixed list built into Cetox. These files are only **deleted for good** (as Windows' own Disk
  Cleanup does): moving Windows' files elsewhere first could be misused to reach other files.
- **Without administrator rights:** a **report for IT** with a Copy button instead of a prompt.
- **Windows.old (Q47 A):** explained, with a button that opens Windows' own storage settings.
- **Startup apps for everyone on the PC:** can now be turned off and on too (one prompt for all of them).
- **Leftovers of uninstalled programs in Program Files (Q46 A):** a strict search (nothing Windows still uses, no
  installed name, untouched half a year, at least 100 MB); ticked folder by folder; **Recycle Bin only**.
- **Old drivers:** driver versions that a newer version replaced and no device uses; ticked one by one; removed with
  Windows' own call. CI cannot remove real drivers safely, so this is a step for your test.
- **Windows settings (part D, Q48):** a new page with four cards. **Animations** and **tips** switch with one click
  and Undo. **Power mode** and **background permission per app** show their state and open Windows' own page,
  because Windows offers other programs no documented way to change them (our rule L-01). See Q51.
## Done since last update
- Part C (3 steps) and part D: built with tests and merged. The real Cetox program file was tested as the helper on
  the CI machine: a changed list, a file outside the fixed list, a link inside Windows' temporary folder, a missing
  log line (all refused, nothing touched), then a good list (deleted). Screen tests cover the whole flow.
## Changes on GitHub
- New branches `v0.9-admin` and `v0.9-switches` (merged into `v0.9` at `5b574e1` and `11a81e8`).
- `sessions`: this status. No releases, tags or visibility changes.
## Needs the owner
**Q51 (proposed). Power mode and background permission per app (Q48 items 3 and 4).** Windows gives other programs no
documented way to change these two; only its own Settings can.
- **A (recommended):** Cetox shows the state and opens Windows' own page at the right place (built). Cost: one more
  click for you; nothing can break with a Windows update.
- **B:** Cetox changes them itself the undocumented way. Cost: against our rule L-01; may stop working or misbehave
  after a Windows update; antivirus programs may find it suspicious.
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
- [x] 2026-12-13 33. Keep going until 0.9.0 is handed over: doing so (B, C, D merged; review running)
- [x] 2026-12-13 31. Q44–Q49 all A: in the plan; Q49 built and merged, Q44 built (branch), Q45–Q48 in parts B–D
- [x] 2026-12-13 32. Q50: no signature; plan and SECURITY.md updated (merged)

## Next
- Part B: duplicates (keep rule Q45 A), big old files, leftovers to the holding area (30 days,
  Q46 A), more caches. Then C (admin, with `Windows.old` explained per Q47 A) and D (the four switches, Q48 A).

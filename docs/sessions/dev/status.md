# dev — status
Updated: 2026-12-14 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.9.0 is handed over: built, reviewed, green on `v0.9` at `a2ca638` (run 49271531994: 474 unit, 75 Windows, 16
screen tests, Velopack package built). Not published.** Turn status: ended because the release is handed over and
needs the owner (rule 2 a, b).

**To publish (Project Lead, after the owner's yes):** merge `v0.9` into `main` (version 0.9.0 has no `-` suffix, so
CI's release job uploads Setup.exe, the full package and the portable zip after the `release` environment approval).
Release notes: the 0.9.0 entry of `CHANGELOG.md`. Checklist for the owner: `docs/TESTING.md`, v0.9.0, 20 steps.

**In plain words, since the last update:**
- **A helper that had not seen the work reviewed 0.9.0** (data safety and security). It found one real blocker:
  duplicates made by copying would never have been removed (Cetox compared the wrong file time and called them
  "changed"). Fixed and tested. Eight should-fix points too, all fixed or written down, among them:
  - Program Files leftovers are offered only when no normal program can change the folder, so nothing can be
    swapped in while they move to the Recycle Bin;
  - leftovers go to the Recycle Bin only when it has room;
  - the helper starts before the updater, so an update is never applied with administrator rights;
  - the power mode names were mapped wrongly (a Balanced PC would have said "Best power efficiency").
  - One risk is accepted and written in `docs/SECURITY.md`: Cetox installs per user, so a harmful program already
    running as you could change Cetox's files and wait for you to approve its next prompt (true of every per-user
    app that asks for administrator rights).
- **CI then caught one of my fixes being too strict** (a wrong Windows ID for TrustedInstaller: no Program Files
  leftover would ever have been offered). Fixed.
- **Not checked automatically:** removing a real driver (checklist step 16), the real Windows prompt with Yes/No
  (the CI machine has no prompt; steps 15 and 17), and how it looks on Windows 11 (the CI machine is Windows Server).
## Done since last update
- Review record: `docs/reviews/2026-12-14-code-review-0.9.md`. Fixes on `v0.9-fixes`, merged.
- Version 0.9.0; `CHANGELOG.md`, `docs/TESTING.md` (20 steps), `docs/STATUS.md`, roadmap updated.
## Changes on GitHub
- New branches `v0.9-fixes`, `v0.9-release` (both merged into `v0.9`); `v0.9` at `a2ca638`.
- `sessions`: this status. No releases, tags or visibility changes; nothing on `main`.
## Needs the owner
1. **Yes to publish 0.9.0** (through the Project Lead, inbox). Then the owner's 20-step checklist.
2. **Q51 (proposed). Power mode and background permission per app** (Q48 items 3 and 4): Windows gives other
   programs no documented way to change them.
   - **A (recommended):** Cetox shows the state and opens Windows' own page (built). Cost: one more click; nothing
     breaks with a Windows update.
   - **B:** Cetox changes them itself the undocumented way. Cost: against rule L-01; may break after a Windows update;
     antivirus may find it suspicious.
3. **Q52 (proposed). Website screenshots (inbox 30)** must show Windows 11 and a made-up user folder; the CI machine
   is Windows Server with its own account name in paths.
   - **A (recommended):** after 0.9.0 is installed on the test PC, the owner takes the 8 pictures with a short list I
     write (Overview, Clean up, Review, About; Light and Dark; window only). Cost: about 10 minutes of the owner's
     time; the Project Lead checks them for personal data before they go anywhere.
   - **B:** a screenshot mode in Cetox that shows a made-up user folder and "Windows 11". Cost: a day of work, and the
     pictures would show values that are not real.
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
- [x] 2026-12-13 33. Keep going until 0.9.0 is handed over: done (handed over above)
- [x] 2026-12-13 31. Q44–Q49 all A: in the plan; Q49 built and merged, Q44 built (branch), Q45–Q48 in parts B–D
- [x] 2026-12-13 32. Q50: no signature; plan and SECURITY.md updated (merged)

## Next
- Part B: duplicates (keep rule Q45 A), big old files, leftovers to the holding area (30 days,
  Q46 A), more caches. Then C (admin, with `Windows.old` explained per Q47 A) and D (the four switches, Q48 A).

# dev — status
Updated: 2026-12-19 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.10.0 in progress on `v0.10` (all parts built and green at `6e45907`, run 50493250806: 735 unit, 77 Windows,
20 screen tests).** Now: cold helper review, then fixes, version 0.10.0, release files, website pictures, hand-over.
Nothing published. Turn status: keep going (rule 2).

**In plain words, what 0.10.0 holds so far:**
- **Step 12, duplicates (37):** every copy of a group is now listed. A copy Cetox may never touch (OneDrive, Windows or
  program folders) says "never removed: …" on its line instead of silently having no tick box. My best explanation
  for your case: the Documents copy was in OneDrive (Windows often moves Documents there), which Cetox never touches.
  The rules are tested over every pair of places, both directions, copied folders, 2 and 3 copies, "Keep this one" on
  each copy; a screen test runs a copied folder like yours and passes.
- **Step 13, leftovers (38):** likely cause found: a single AppData folder Windows does not let a normal account read
  made the whole place "unreadable", shown with nothing in it. Now that folder is skipped, and a place Cetox cannot
  read says so in words.
- **Step 19, animations (39):** now switches what Windows' own "Animation effects" switch does (minimise and
  maximise sliding, menus, lists, tips, inside apps); Undo restores each value.
- **Standard account (40, D-056):** the admin buttons work there too; Windows asks for an administrator's name and
  password; No gives "Nothing was changed" and the note for IT. Leftovers in Program Files are not moved into the
  administrator's own Recycle Bin (you could not restore them); they need an administrator signed in.
- **Clean up bar (41):** always visible at the bottom with "3 selected · 1.2 GB", Show selected (untick) and Review;
  Back returns to the same place with the same ticks.
- **PDF report (42):** Save as PDF with cover, coconut, contents with links and page numbers, cards in Cetox's
  colours; same privacy as the text report. Library: PDFsharp/MigraDoc (MIT); Windows' own printing cannot make links.
- **Website pictures (35):** made by the real app from the invented Example PC at 1280 × 800 (the CI screen is
  smaller, so Cetox draws its own window). They will be pushed to `previews/website/` with the final version.
## Changes on GitHub
- New branch `v0.10` (from `main`). `sessions`: this status. No releases, tags or visibility changes.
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

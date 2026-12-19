# dev — status
Updated: 2026-12-19 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.10.0 is handed over: built, reviewed, green on `v0.10` at `dd8a054` (run 50496601104: 735 unit, 78 Windows,
20 screen tests, package built); docs-only commit `f982aba` on top. Not published.** Turn status: ended because the
release is handed over and needs the owner (rule 2 a, b).

**To publish (Project Lead, after the owner's yes):** merge `v0.10` into `main` (0.10.0 has no `-` suffix, so the
release job uploads it after the `release` environment approval). Release notes: the 0.10.0 entry of `CHANGELOG.md`.
Checklist: `docs/TESTING.md`, v0.10.0, 10 steps (step 4 asks the owner which of two things he saw).

**In plain words:**
- **Step 12, duplicates:** every copy is listed; a copy Cetox may never touch (OneDrive, Windows or program folders)
  says "never removed: …" instead of silently having no tick box. Most likely your Documents copy was in OneDrive.
  Tested over every pair of places, copied folders, 2 and 3 copies, "Keep this one" on each copy, plus a screen test
  of a copied folder like yours.
- **Step 13, leftovers:** one AppData folder a normal account may not read made the whole section unreadable. Fixed:
  that folder is skipped; a place Cetox cannot read says so in words.
- **Step 19, animations:** now the same set as Windows' own switch; you see it when minimising a window. Undo restores
  each value.
- **Standard account (D-056):** Windows asks for an administrator's name and password; No gives "Nothing was changed"
  and the note for IT. Leftovers in Program Files are not offered that way (they would land in the administrator's
  Recycle Bin); Cetox says so before any prompt.
- **Clean up bar, PDF report, website pictures:** built as asked. Pictures: `docs/sessions/dev/previews/website/`
  (8 PNGs, 1280 × 800, Example PC, version 0.10.0) for the Project Lead to check and move to the website.
- **Helper review:** no blockers; 7 should-fix and 5 nits, all fixed or recorded with tests
  (`docs/reviews/2026-12-19-code-review-0.10.md`). One accepted risk is written in `docs/SECURITY.md` and belongs in
  D-056: on a standard account an administrator's password runs Cetox's program file, which that account can change
  (true of every per-user app asking for administrator rights).
- **Not checked automatically:** the real standard-account prompt (CI has no such account; steps 7 and 8) and how it
  looks on your PC.
- **New dependency:** PDFsharp/MigraDoc 6.2 (MIT), with Microsoft's System.Security.Cryptography.Pkcs pinned to 10.0.13
  (PDFsharp's own version has known vulnerabilities). `THIRD-PARTY-NOTICES.md` updated.
## Changes on GitHub
- Branch `v0.10` (new, from `main`), at `f982aba`. `sessions`: this status and the website pictures. No releases,
  tags or visibility changes; nothing on `main`.
## Needs the owner
1. **Yes to publish 0.10.0** (through the Project Lead), then the 10-step checklist.
2. **Project Lead:** add the accepted risk above to D-056; check the 8 website pictures.
## Inbox items handled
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

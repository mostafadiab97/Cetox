# dev — status
Updated: 2026-12-13, 16:55 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.9.0 in progress on `v0.9` (green at `c96c620`, run 49118317904: 431 unit, 62 Windows, 10 screen tests).**
Merged: part 0 (safer updates), part E (your 0.5.1 notes), the About text and licence, part B step 1 (temp folders of
running tools), and part A (startup apps off and on, closing heavy apps). Next: part B (duplicates, big old files, leftovers, more caches), then C (admin) and D
(Windows switches). Nothing published.

**In plain words, new since the last update:**
- **Your answers (Q44–Q50)** are in the plan. Q50 (no own signature): dropped from the plan, and `docs/SECURITY.md` now
  says plainly that there is none and that the GitHub account should keep two-step sign-in on.
- **About text** (Brand, inbox 28): "Cetox changes nothing without your approval and sends nothing anywhere." The
  unused old note is removed.
- **`LICENSE.md`** (inbox 29): our required notice line, then the official PolyForm Shield 1.0.0 text, unchanged
  (checked byte for byte against the PolyForm project's own file). README: "source available", not "open source".
- **Temp files of running tools (Q49 A):** a temp sub-folder is left alone as a whole when anything in it changed in
  the last 24 h, or when it is named after a running program (e.g. `claude-…`). Measuring and the review use the same
  rule, so the numbers match.
- **Startup apps** (merged): tick apps → "Turn off at startup (n)" or "Turn on …", with Undo. Cetox uses
  Windows' own switch (the same as Settings → Apps → Startup), so you can also undo it there. Entries for all users
  need admin and wait for part C.
- **Closing heavy apps (Q44 A)** (merged): "Close" on apps with a window, exactly like clicking their X; never
  by force. Apps without a window say "No window". After closing: "Start again". Windows' own taskbar and Explorer
  are never offered. Every app with a window is listed, not only the 40 heaviest.
## Done since last update
- Branches `v0.9-texts`, `v0.9-deeper` (step 1) and `v0.9-startup`: green and merged into `v0.9`.
- On the way, CI found real layout problems:
  - the new Close column was cut off at the right edge of the list, invisible to you too, so it moved next to the
    app name;
  - empty notes in rows were flagged by the accessibility check, so they are hidden;
  - the sandbox test's own temp folders were fresh, so the new rule (rightly) left them alone; the test now dates
    them back.
## Changes on GitHub
- New branches `v0.9-texts`, `v0.9-startup`, `v0.9-deeper` (from `v0.9`); merges into `v0.9`: `5752860`, `67f182c`, `c96c620`.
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
- [x] 2026-12-13 31. Q44–Q49 all A: in the plan; Q49 built and merged, Q44 built (branch), Q45–Q48 in parts B–D
- [x] 2026-12-13 32. Q50: no signature; plan and SECURITY.md updated (merged)

## Next
- Part B: duplicates (keep rule Q45 A), big old files, leftovers to the holding area (30 days,
  Q46 A), more caches. Then C (admin, with `Windows.old` explained per Q47 A) and D (the four switches, Q48 A).

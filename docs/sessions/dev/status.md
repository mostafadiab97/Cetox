# dev — status
Updated: 2026-12-21 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.13.0 is handed over: built, reviewed, green on `v0.13` (code at `7f9c6f9`, run 50839559486: 925 unit and Windows tests, 25 screen tests incl. a new
high-contrast run, performance, package built; after it only the review record
`docs/reviews/2026-12-21-code-review-0.13.md` was added). Not published.** Turn status: ended
because the release is handed over and needs the owner (rule 2 a, b).

**To publish (Project Lead, after the owner's yes):** merge `v0.13` into `main` (0.13.0 has no `-` suffix; the release
job uploads it after the `release` approval). User notes: `docs/release-notes/0.13.0.md` (8 lines). Checklist:
`docs/TESTING.md`, v0.13.0, 10 steps.

**Item 59, 0.12.0 release with immutable releases: finished cleanly.** Run 50825613139 green, every release step
succeeded; v0.12.0 is published and marked immutable with its 5 files (Setup.exe, full package, Portable.zip,
RELEASES, releases.win.json); its text is the user notes.

**In plain words, 0.13.0:**
- **Report a problem (item 60, D-063):** About and the error message have **Report on GitHub** (opens the public
  new-issue page; the address comes from the update source, never from a file) next to **Copy diagnostic log**, with
  one line that anything posted there is public. About also links the website and the release notes.
- **Easier to use:** review rows show the file name first, folder after it in grey, full path on hover; a nearly
  full C: leads to Clean up; each failure says what failed; "How Cetox works" on Overview and **Help for this page**
  on every page; "Copy note for IT" without a password prompt; numbers and dates in English format on any region.
- **Report for IT:** complete whichever pages were opened (it reads startup, running apps and status itself), with
  memory and the action log, the same in text and PDF; the log is hidden like the diagnostic copy.
- **Layout:** Space scrolls and its lists get the room; Startup and Running columns never cut off ("…" + tooltip);
  result screen: summary first; visible focus on tick boxes; high contrast keeps hover, selection, bars and greyed
  buttons visible.
- **Data safety:** your folders on a network or substituted drive are not searched (named in one line); Store apps,
  shortcuts and program folders count as programs still there, and folders with saved games, password safes, mail or
  databases are never called leftovers; the hidden Example PC no longer reaches the real startup switch.
- **Helper review:** 11 points (one privacy: the log in the text report; the rest smaller), all fixed with tests.
- **Not checked automatically:** high contrast with a real contrast theme (CI draws the contrast file with normal
  colours; checklist step 9), a real network home folder (a substituted drive is tested).
- **Brand's pictures:** `docs/sessions/dev/previews/website/` on this branch: cleanup re-shot with three places ticked,
  startup with Undo (new), report-cover.png (new), and the others re-shot from 0.13.0 (README there).
## Changes on GitHub
- Branch `v0.13` (new, from `main` `24fa533`), code at `7f9c6f9` plus the review record. `sessions`: this status and the website pictures. No
  releases, tags, settings or visibility changes; nothing on `main`; `website/` and `pages.yml` untouched.
## Needs the owner
1. **Yes to publish 0.13.0** (through the Project Lead), then the 10-step checklist.
2. **Q60. PC name in the report (review F-10, question 2)?**
   - A (recommended): a tick box "Include the PC name" on Report, off by default, so IT can match a report to a
     device. Cost: small.
   - B: never include it (as today).
## For the Project Lead and Brand
- Brand: the new pictures above; the help texts per page (`HelpFor` in `src/Cetox.Core/Texts.cs` on `v0.13`) can be
  the website's short guide, so app and site say the same (F-09).
- Website lines that still promise more than the app (F-01, F-03, F-14), listed at 0.12.0: still Brand's to reword.
## Inbox items handled
- [x] 2026-12-21 59: not published again; the 0.12.0 release with immutable releases finished cleanly (above).
- [x] 2026-12-21 60: Report on GitHub and Copy diagnostic log, both on About and the error message; in 0.13.0.
- [x] 2026-12-21 55: review read (merged report and six area reports).
- [x] 2026-12-21 56: checked: `vpk upload github` makes a draft, uploads, then publishes; safe with immutable releases.
- [x] 2026-12-21 57: close-out plan written; 0.12.0 built and handed over.
- [x] 2026-12-21 58: Q55 A, Q56 A, Q57 A built into 0.12.0.
- [x] 2026-12-21 51: noted, not published again; `website/` and `pages.yml` left to the Project Lead.
- [x] 2026-12-21 52: done in 0.12.0 (solid bar).
- [x] 2026-12-21 53: replaced by the close-out plan (57).
- [x] 2026-12-21 54: review received (55).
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

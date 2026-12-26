# dev — status
Updated: 2026-12-26 · Chat: Dev team (code, tests, CI, releases)
## State
**0.13.0 is handed over with the owner's fixes (inbox 70–78): green on `v0.13` at `748834d` (run 52001817773: 970 unit,
97 Windows, 29 + 29 screen tests, performance, package built). Not published.** 0.14.0 follows on its own branch
`v0.14` from `v0.13`, data safety first.

**To publish (Project Lead, after the owner's yes):** merge `v0.13` into `main`; the release job waits for the
`release` approval. User notes: `docs/release-notes/0.13.0.md` (8 lines). Checklist: `docs/TESTING.md`, v0.13.0, 10 steps.
## Done since last update
- **70 Bar and cards:** cause as you suspected (cards centred without the scroll bar, the bar with it); the Review button
  also stood 8 px short. Fixed; a screen test compares both edges at three window widths.
- **71 Log after a reinstall:** confirmed: Velopack empties `%LOCALAPPDATA%\Cetox` on uninstall, and also when Setup runs
  over an existing Cetox. A second copy in `%LOCALAPPDATA%\Cetox history` now brings the log back at start. Not beside
  the held files: that drive may be unencrypted, and the log names the user's files. It works from 0.13.0 on; what
  0.12.0 lost cannot come back. The copy stays after uninstalling; Cetox says so under the log, SECURITY.md too.
- **72 Checklist:** every step works on a standard account and says which places to tick; steps 4 and 5 show how to see
  whether a drive is encrypted. Windows status shows every fixed drive.
- **73** This file cleaned (15, 18 and 30 were done in 0.9.0 and 0.10.0).
- **74 Sign-in check (Q61 A):** opens below the level and 30 GB, or below 5 GB; says why; "Remind me in 7 days". README
  says what Windows shows for an unsigned program (Q62 A).
- **75 a, c:** each drive's encryption state in the diagnostic log; places named in the checklist.
- **76 Warning card (Q63 A):** icon and "worth a look" colours above the choices; temporary files warn too, the holding
  area stays selected. The same card for: a kept copy ticked, nothing fits, an app that is open. Explanations stay quiet.
- **77:** with nothing ticked the holding area's line says nothing about space; tested with nothing, C:, D: and both.
- **Helper review of these changes:** 10 points, all fixed (`docs/reviews/2026-12-21-code-review-0.13.md`, third part).
## Evidence
- Pictures of the card in Light, Dark and high contrast and in the smallest window looked at; the buttons stay in view.
- Not checked: a real BitLocker drive (the screen test pretends the state), a real uninstall and reinstall (the test
  deletes the folder as the uninstaller does; checklist step 10), a real sign-in (step 9), a real contrast theme, Narrator.
## Changes on GitHub
- Branch `v0.13`: pushed to `748834d` (with `main` merged in). `sessions`: this status, website pictures made again.
  No releases, tags, settings or visibility changes; nothing on `main`.
## Needs the owner
1. **Yes to publish 0.13.0** (through the Project Lead), then the 10-step checklist. 0.12.0 still lets the Recycle Bin
   take a web page's "_files" folder along (item 61), so sooner is better.
## For the Project Lead and Brand
- Brand: pictures from 0.13.0 in `docs/sessions/dev/previews/website/`; the README's words on the unsigned program can be
  used on the website. The "Updated:" line in Brand's status may still name a place: worth a look (public repository).
## Inbox items handled
- [x] 2026-12-26 70, 71, 72, 73, 74, 75, 76, 77: done in 0.13.0 (above).
- [x] 2026-12-26 78: 1–5 done (0.13.0 handed over, not published); 0.14.0 started after it.
- [x] 2026-12-22 61–69 and Q60 A: done in 0.13.0. 2026-12-21 51–60: done in 0.12.0 and 0.13.0.
- [x] Everything older: done (0.4.0 to 0.11.0; details in this file's history).
## Next
- 0.14.0 on `v0.14`, in the order of `docs/reviews/2026-12-21-closeout-plan.md`: data-safety topics of the second review,
  then speed and tests, then the medium usability points.

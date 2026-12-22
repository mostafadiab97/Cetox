# dev — status
Updated: 2026-12-22 · Chat: Dev team (code, tests, CI, releases)
## State
**0.13.0 is handed over again: built, reviewed twice, green on `v0.13` at `130f58a` (run 51057313514: 941 unit, 91
Windows, 25 + 25 screen tests incl. high contrast, performance, package built). Not published.** It now also holds
inbox 61–69 and Q60 A. Turn status: ended because the release is handed over and needs the owner (rule 2 a, b).

**To publish (Project Lead, after the owner's yes):** merge `v0.13` into `main` (0.13.0 has no `-` suffix; the release
job uploads it after the `release` approval). User notes: `docs/release-notes/0.13.0.md` (8 lines). Checklist:
`docs/TESTING.md`, v0.13.0, 10 steps. The daily privacy workflow starts running once it is on `main`.

**Items 61–64, tests first (run 51044860375 held two fixes back):** the Recycle Bin test failed before the fix: Windows
really took `a_files` along with `a.htm`; the internet-cache test failed too. Both fixed (`FOF_NO_CONNECTED_ELEMENTS`;
only `INetCache\IE` and `Low\IE`, older than a day). 63: a holding batch whose list could not be read back is refused
before anything moves (room counted for fingerprints and copied folders). 64, all five hold and are fixed: ways judged
on what is ticked, at every tick, D-060 kept; duplicates compared byte for byte just before (Stop works, unreadable =
kept); copied-folder files listed; failed device and event readings "could not be read"; Overview green only after a
full reading (neutral while reading, its own card when a part failed).
**66:** `SetAutoApplyOnStartup(false)`, test reads the start-up chain. **67:** "switching, nothing is deleted"; report
heading corrected; `LiveRegionChanged` raised for every live text, a screen test hears it (Narrator itself not tried).
**68:** cause found: a layout outside the window's own pass never told the bars their new width, and later never
reached their fill. Fixed; the app checks every bar in a picture and the screen test fails on a wrong one. New
pictures pushed to `docs/sessions/dev/previews/website/` (overview with right bars, cleanup, review, startup, about,
report-cover.png). **69:** `.github/workflows/privacy-daily.yml`, daily and on demand, read-only, main + sessions.
**65:** the 53 topics are in `docs/reviews/2026-12-21-closeout-plan.md` (section "Second review"): 14 done in 0.13.0,
data-safety ones first in 0.14.0, each with a test, holds/likely/no longer marked; checked by a script that none is
missing. **Q60 A:** "Include the PC name" on Report, off by default each time; test.

**Helper review (second, of this work):** 11 points, all fixed; record in `docs/reviews/2026-12-21-code-review-0.13.md`.
Point 1 was privacy: my new workflow's comment named the owner's time zone and city. Fixed in `30bb79a`; the earlier
commit `af4a8a8` on `v0.13` still holds it in history (no history rewriting). The same city word is in the "Updated:"
line of `docs/sessions/brand/status.md` (Brand's file; I removed it from mine).

**Not checked automatically:** a real Windows contrast theme and Narrator (checklist step 9 covers contrast), a real
network home folder, a company policy that blocks the administrator prompt.
## Changes on GitHub
- Branch `v0.13` at `130f58a` (plus the merged second-review docs from `main`). `sessions`: this status and the
  website pictures. No releases, tags, settings or visibility changes; nothing on `main`; `website/` and `pages.yml`
  untouched. One new workflow file on `v0.13` (privacy-daily.yml), active only after the merge.
## Needs the owner
1. **Yes to publish 0.13.0** (through the Project Lead), then the 10-step checklist.
2. **Q61. The sign-in check (second review F R-08):** today it runs once at each sign-in and warns below a percentage.
   - A (recommended): also warn only when the drive is below the percentage **and** below 30 GB (or below 5 GB at any
     size), and add "Remind me in 7 days". Cost: small.
   - B: keep it as it is.
3. **Q62. Code signing (second review F R-10):** unsigned programs are refused by Smart App Control and many company
   allow-lists; SmartScreen warns on every download.
   - A (recommended): stay unsigned for now; the download page and README say plainly what users will see. Cost: none
     (Brand rewords the page).
   - B: buy a code-signing certificate (yearly cost, needs the owner's account and money).
## For the Project Lead and Brand
- Brand: new pictures (above); the help text per page is `HelpFor` in `src/Cetox.Core/Texts.cs` on `v0.13`.
- Brand's status "Updated:" line names a place in brackets: worth removing (public repository).
## Inbox items handled
- [x] 2026-12-22 61–64: done in 0.13.0, tests first (61 and 62 failed before their fix on CI).
- [x] 2026-12-22 65: the 53 topics placed in the close-out plan.
- [x] 2026-12-22 66, 67, 68, 69: done in 0.13.0 (details above).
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

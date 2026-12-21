# dev — status
Updated: 2026-12-21 14:10 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.12.0 is handed over: built, reviewed, green on `v0.12` at `e6498aa` (run 50793537799: 897 unit, 87 Windows,
24 screen tests, 24 performance, package built). Not published.** Turn status: ended because the release is handed
over and needs the owner (rule 2 a, b).

**To publish (Project Lead, after the owner's yes):** merge `v0.12` into `main` (0.12.0 has no `-` suffix; the release
job uploads it after the `release` approval). User notes: `docs/release-notes/0.12.0.md`. Checklist: `docs/TESTING.md`,
v0.12.0, 10 steps.

**Close-out plan (inbox 57):** `docs/reviews/2026-12-21-closeout-plan.md` on `v0.12`: all 99 findings and the older
open items, each with its test, in 0.12.0 (groups 2, 3, item 52), 0.13.0 (usability), 0.14.0 (speed and tests),
0.15.0 (security), 0.16.0 (structure, docs), 0.17.0 (polish), then 1.0.0. Checked by a script: no finding left out.

**Item 56, immutable releases: safe to switch on.** Velopack 1.2.161 (`vpk upload github --publish`, source read at
that tag): it creates the release as a **draft**, uploads every file, and only then publishes it
(`CreateDraftReleaseAsync` with `Draft = true`, `UploadAssetAsync` per file, `PublishReleaseAsync`). That is the
order GitHub recommends for immutable releases. Our next step only edits the release notes (`gh release edit
--notes-file`), which immutable releases still allow. One caution: if an upload ever fails half-way, a draft is left;
a rerun then stops at "release exists", and the draft must be deleted by hand (drafts are not immutable).

**In plain words, 0.12.0:**
- **Honesty (D-059):** every Clean up place without a tick box says why, with Windows' own way where there is one
  (Recycle Bin, Downloads, Storage settings); no "comes later"; admin and driver reviews show only their one way with
  the reason; the error message no longer claims "Cetox changed nothing"; About, README, SECURITY, TESTING corrected.
- **Held files (D-060, D-061):** found again after uninstall and reinstall (from the checked copy beside the files);
  a drive that is not connected and a folder that was removed are told apart (the latter can be forgotten); "Show
  files" and "Restore selected"; encrypted files bound for an unencrypted drive: warning, Recycle Bin pre-selected;
  failures at start, leftovers and old drivers' outcomes in Show log.
- **Reliability:** no update while files are being worked on (download progress shown); an 8 MB reserve so a full
  Windows drive can still be cleaned; one Cetox window per account; the solid Clean up bar (item 52).
- **Helper review:** no blockers; 6 should-fix, 5 nits, all fixed with tests (`docs/reviews/2026-12-21-code-review-0.12.md`).
- **Screen tests:** an accessibility error now counts when a second scan a moment later finds it too (a self-refreshing
  list was caught half rebuilt once); a real error is there both times.
- **Not checked automatically:** uninstall and reinstall on a real PC (checklist step 8), BitLocker on the test PC
  (step 7).
## Changes on GitHub
- Branch `v0.12` (new, from `main` `b10158f`), at `e6498aa`. `sessions`: this status. No releases, tags, settings or
  visibility changes; nothing on `main`; `website/` and `pages.yml` untouched.
## Needs the owner
1. **Yes to publish 0.12.0** (through the Project Lead), then the 10-step checklist.
2. **Q59. Where should people send a problem (F-08)?** Today About and the error message say: copy the diagnostic log
   and send it to whoever helps you.
   - A (recommended): keep it so for now (colleagues and friends send it to the owner; no public channel).
   - B: add a link to the repository's public issue page (anyone could read what is posted there).
## For the Project Lead and Brand
- Website lines that still promise more than the app (F-01 Check first / old downloads, F-03 "never pre-selected"
  for Windows' own files, F-14 "red warnings"): Brand's to reword (the Dev team does not touch `website/`).
- The README now points to "the project website (linked in the About box of this page)": the owner may add the
  website address in the repository's About box (a setting).
## Inbox items handled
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

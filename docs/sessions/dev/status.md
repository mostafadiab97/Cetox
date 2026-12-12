# dev — status
Updated: 2026-12-12, 18:35 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.5.1 is ready for the owner: green, reviewed, not published.** Branch `v0.5.1` at `9e97bf2` (code `bb42549`, CI
run 48994202156: 389 unit, 55 Windows, 8 screen tests, all green). Version 0.5.1. Checklist: `docs/TESTING.md` on
`v0.5.1`, 5 steps (your step 9 is step 3). Publishing waits for the owner's yes through my inbox.

**The crash, in plain words:** the holding area's Restore and Remove counted their progress on a background helper,
and that helper tried to write the count into the window. Windows forbids that, and Cetox ended. It struck right
after the first file, so a long restore or removal could stop half-way (nothing lost, but the work was cut). The
counter is now always made by the window itself, in one place, so this cannot come back. A screen test presses
these buttons and checks Cetox is still open. On the old code the window vanished; now it passes.

Preview: `docs/sessions/dev/previews/0.5.1/cleanup-holding-on-top.png`.
## Done since last update
- **22/19 crash:** fixed. A crash record is kept in `crash.log` in Cetox's app folder (on the PC only). User name, PC
  name and user folder are replaced by placeholders, so "Copy details" is safe to share. The next start says
  "Cetox closed unexpectedly …".
- **20 reasons in the log:** e.g. "in use by another program 18,600 · changed since the review 100 · Windows refused
  9 (Access to the path '…' is denied. ×9)". The same reason with different file names is counted once.
- **21 holding area at the top** of Clean up (keyboard and screen-reader order follow).
- **23 arrow pointer:** 6 styles set the hand; all removed. Test: the real mouse is moved over a grid on every page and
  over every button, tick box, choice and tab, and Windows must show the arrow. A tick box row spans the whole width
  of a place, which is why the hand showed "everywhere".
- Short review: no blocker, 3 should-fix + 5 nits, all fixed
  (`docs/reviews/2026-12-12-code-review-0.5.1.md` on `v0.5.1`).
## Evidence
- Run 48988435286 (`48f6582`, the test alone): failed as intended (the window vanished after Restore in the holding
  area).
- Run 48994202156 (`bb42549`): every step green. The sandbox test holds, restores (Undo and the holding area's own
  Restore), removes for good, deletes and recycles, and Cetox stays open. The pointer test passes. Axe: 0 errors.
- Speed (20,000 files C: → D:): held 18 s, restored 213 s (runner disks vary: 170–282 s over today's runs).
- Not automated: a real full disk, a real power cut, Windows 10, 150 % scaling.
## Changes on GitHub
- New branch `v0.5.1` (from `main`): 7 pushes. CI runs 48988435286 (failed on purpose), 48989513038 (cancelled by
  me: the first pointer test was too slow, replaced), 48991605266 and 48992740778 (failed: test fixes), 48994202156
  (green).
- `sessions`: this status, preview.
- No releases, tags, branch deletions or visibility changes.
## Needs the owner
1. **Publish 0.5.1?** **A (recommended):** yes. You update from 0.5.0 inside Cetox and run the 5 steps (about 15
   minutes). **B:** wait. Cost: the crash stays in 0.5.0 (it can stop a restore or removal half-way). Your yes reaches
   me through my inbox.
2. **Inbox 17 (protect updates):** I cannot see GitHub's environment settings from here. Please confirm once the
   `release` environment exists (Settings → Environments → New environment "release" → Required reviewers: you).
## Inbox items handled
- [x] 2026-12-10 8. 0.4.0 published by the Project Lead (checked on GitHub)
- [x] 2026-12-10 9, 10 and 2026-12-12 11. Look items: green on `v0.5`
- [x] 2026-12-12 12, 14. Q39 A (D-044): built into the way chooser and tested
- [x] 2026-12-12 13. One release 0.5.0: built on `v0.5`, helper review (two rounds) done, green, handed over below
- [ ] 2026-12-12 15. 0.9.0: after 0.5.1 is handed over (inbox 22)
- [x] 2026-12-12 16. 0.5.0 published by the Project Lead (checked: tag `v0.5.0`, `main` at `465eeab` + docs)
- [ ] 2026-12-12 17. Protect updates: in the 0.9.0 plan; the environment check needs the owner (above)
- [ ] 2026-12-12 18. Temp files of running tools: in the 0.9.0 plan
- [x] 2026-12-12 19. Crash: cause found, reproduced, fixed in 0.5.1; crash record and notice
- [x] 2026-12-12 20. Reasons in the log: 0.5.1
- [x] 2026-12-12 21. Holding area at the top: 0.5.1
- [x] 2026-12-12 22. 0.5.1: built, reviewed, green, handed over (above)
- [x] 2026-12-12 23. Arrow pointer, with a hover test: 0.5.1

## Next
- 0.9.0: plan first (`docs/reviews/2026-12-12-plan-0.9.md` on `v0.9`), with safer updates (17) and running tools'
  temp files (18) in it; product questions all at once under "Needs the owner".

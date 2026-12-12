# dev — status
Updated: 2026-12-12, 17:40 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.5.1 (crash fix) is built on `v0.5.1` (`10a42c7`); CI is running, and a short helper review is running.** Not
published. 0.9.0 work waits until 0.5.1 is handed over (inbox 22).

**The crash, in plain words (inbox 19/22):** the Project Lead's reading is right.
- *Cause:* the holding area's Restore and Remove made their progress counter on a background thread. The counter
  then tried to update the window from that background thread, which Windows forbids, and the program ended.
- *Could it leave files half-done?* Yes. It strikes right after the first file, so a long restore or removal can stop
  half-way. No file is lost (each file is copied, checked and only then deleted; the next start works out the rest),
  but the work is cut. That is why it is 0.5.1 now.
- *Your run:* the 6-file removal finished before the crash.
- *Reproduced first:* the screen test now presses those buttons. On 0.5.0 code the window vanished mid-test (run
  48988435286).
## Done since last update
- **22 crash:** the counter is now always made by the window itself (one place, `Locked`, so it cannot happen
  again). The whole app was searched for the same pattern; none other found. Recovery after a kill in the middle of
  a restore and of a removal is tested on real files.
- **19 crash never silent:** an error nobody caught goes to `crash.log` in Cetox's app folder (stays on the PC). The
  next start shows "Cetox closed unexpectedly …" with **Copy details** (it warns that the details may contain folder
  names). Errors that were shown and kept Cetox open are recorded too.
- **20 reasons:** each log line now says why files were not done, e.g. "in use by another program 18,600 · changed
  since the review 100 · Windows refused 9 (Access is denied. ×9)". The result screen already counted each reason;
  the log now does the same. Your log line can only be read again after the update (older lines get the reasons
  too, because they were stored).
- **21 holding area at the top** of Clean up (keyboard and screen-reader order follow).
- **23 pointer:** found 6 styles that set the hand (buttons, tabs, tick boxes, choices, the look switch). A tick box
  row covers the whole width of each place, which is why the hand showed "everywhere". All removed. A screen test
  moves the real mouse over a grid on every page and fails if Windows shows the hand anywhere but a link. (A visual-
  tree walk is not possible from the screen tests: they run Cetox as a separate program; this checks what you see.)
- Version 0.5.1, `CHANGELOG.md`, `docs/TESTING.md` (5 steps, your step 9 included), `STATUS.md`.
## Evidence
- Run 48988435286 (`48f6582`, test only): failed as intended (Cetox's window vanished after Restore in the holding
  area).
- Run for `10a42c7`: in progress.
## Changes on GitHub
- New branch `v0.5.1` (from `main`): 2 pushes. No releases, tags or visibility changes.
- `sessions`: this status.
## Needs the owner
1. **Inbox 17 (protect updates):** I cannot see GitHub's environment settings from here (the proxy blocks that page),
   so I cannot check whether the `release` environment exists. Please confirm once you have created it (Settings →
   Environments → New environment "release" → Required reviewers: you). Until then, the release job will not be
   switched to it.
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
- [x] 2026-12-12 22. 0.5.1: built; CI and short review running
- [x] 2026-12-12 23. Arrow pointer, with a hover test: 0.5.1

## Next
- 0.5.1: CI green + review → hand over (do not publish). Then 0.9.0: plan first (`docs/reviews/2026-12-12-plan-0.9.md`
  on `v0.9`), with safer updates (17) and running tools' temp files (18) in it.

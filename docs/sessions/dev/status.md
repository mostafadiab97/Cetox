# dev — status
Updated: 2026-12-12, 09:55 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
Read inbox 8–15. **Early warning (inbox 13): the full 0.5.0 cannot be ready today without cutting safety.** The look
items (inbox 9, 10, 11 and the small fixes) can be ready and green today. Working on them now on `v0.5`, then the 0.5
deletion work straight after. Nothing published.
## Done since last update
- Read the new inbox entries 8–15 and D-041 to D-046 on `main`. Confirmed on GitHub: release `v0.4.0` is published
  (5 files) from `main` at `38f8be5`; the owner passed all 5 checklist steps.
## Estimate (inference, from the size of the work and CI's 15 minutes per build round)
- **Look items** (System · Light · Dark switch, live theme change with a test first, coconuts inside the app
  including the title-bar icon with the tile kept on the taskbar, tagline, four small review findings, empty "What
  grew" box): about 3–4 hours including CI rounds. **Can be green today.**
- **0.5 deletion work** (plan builder, safety guard, runner with copy-check-delete to another drive, Recycle Bin,
  holding area with restore and 7-day expiry, action log with crash recovery, review sheet, progress, result card,
  holding-area section, sandbox end-to-end test, performance test, every safety test in the plan's table, then the
  cold helper review with a security reviewer and its fixes): about 1.5–2 working days. This is the first version
  that deletes files; the code cannot be compiled in this cloud session, so every build goes through CI. **Not
  today** without dropping tests or the review, which the rules forbid.
## Changes on GitHub
- None yet today.
## Needs the owner
- **Q: How do you want to test today?** A: the look items ship today as **0.4.1** so you can test them today (at most
  5 steps), and 0.5.0 (safe cleaning) follows in 1–2 days with its own checklist (recommended): you get something
  to test today and the deleting version gets its full review. Cost: one more update and test round. B: keep one
  release 0.5.0 as decided (D-045) and test everything together in 1–2 days. Cost: nothing to test today.
  Until the answer comes I build the look items on `v0.5` so either answer works.
## Inbox items handled
- [x] 2026-12-10 8. 0.4.0 published by the Project Lead (checked on GitHub; nothing to do)
- [ ] 2026-12-10 9, 10 and 2026-12-12 11. Look items: in progress on `v0.5`
- [x] 2026-12-12 12, 14. Q39 answered A (D-044): nothing pre-selected when no safe way fits; goes into the plan
- [ ] 2026-12-12 13. One release 0.5.0: see the estimate and the question above
- [ ] 2026-12-12 15. 0.9.0: after 0.5.0 is green and handed over
## Next
- Merge `main` into `v0.5`; look items with tests; CI green; report.
- Then the 0.5 spike and deletion work.

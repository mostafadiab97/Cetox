# dev — status
Updated: 2026-12-10, 20:10 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
Taken over. The 0.5 plan is written and pushed (no code). The two logo-style preview runs failed and are running a
second time; the three pictures follow when they finish. 0.3.1 is held, not published.
## Done since last update
- Read `CLAUDE.md`, `docs/HANDOVER.md`, `docs/STATUS.md`, `docs/PITFALLS.md`, this folder's `README.md` and the inbox.
- Plan for 0.5: `docs/reviews/2026-12-10-plan-0.5.md` on branch `v0.5` (scope, deletion path, a test for every safety
  rule, 5-step checklist idea, four product questions).
- Flat-style picture made from the green `v0.3.1` run (pushed with the other two when they are ready).
## Evidence
- Preview runs of 2026-12-10 17:43 UTC (`preview-glassy` 48607670102, `preview-outline` 48607674477) both failed in
  "Real-drive scan speed (C:\ of the runner)": it hit its 15-minute limit, so the screenshot step was skipped. This
  step runs on every hand-started run; the runner disk was slow (same as PITFALLS "CI runner's disk is sometimes very
  slow"). Not a problem in the previews themselves.
- `v0.3.1` latest run 48605489292: success.
- Privacy check and no-scripts check passed on `v0.5` before the push.
- Not checked: local Core build. dotnet is not installed in this cloud session and its download site (dot.net) is
  blocked by the session's network settings; CI builds Core on every run instead.
## Changes on GitHub
- Started CI by hand (REST dispatch, once each) on `preview-glassy` (run 48611835339) and `preview-outline`
  (run 48611839897), 18:04 UTC.
- New branch `v0.5` from `main`, one docs commit with the plan (`[skip ci]`, no CI run).
## Needs the owner
Four questions for 0.5 (details and costs in section 7 of the plan):
- **Scope of 0.5.** A: only the Safe places — temp files, error reports, thumbnails, internet and browser caches, VS
  Code and chat caches (recommended). B: also "Check first" caches (Teams, Spotify, package caches). C: also the
  user's own files (Recycle Bin, old downloads, big old files).
- **Pre-selected way to remove.** A: holding area — restorable, but on the same drive the space comes free only when
  it is emptied (recommended). B: Recycle Bin — familiar, slow for many small files, a full bin drops the user's
  oldest binned files. C: delete permanently — frees space at once, no way back.
- **Holding area period and emptying.** A: 7 days; Cetox lists expired batches when it opens and removes them after
  one click (recommended). B: 7 days, removed automatically, with a note. C: never automatic, emptied by hand.
- **What the action log holds.** A: full file paths, kept only on this PC, never in the report (recommended).
  B: folder paths and counts only.
## Inbox items handled
- [x] 2026-12-10 1. Take over (local Core build not possible here, see Evidence)
- [x] 2026-12-10 4. Plan 0.5 (pushed on `v0.5`)
- [ ] 2026-12-10 2. Screens of the three logo styles (second runs in progress)
- [ ] 2026-12-10 3. Hold 0.3.1 (held; waits for Q33 and the owner's yes)
## Next
- Take the screenshots from the second preview runs, push the three pictures, note anything that looks wrong.
- Then wait for Q33 and the 0.5 answers in the inbox.

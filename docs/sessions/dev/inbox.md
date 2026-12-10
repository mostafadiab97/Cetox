# dev — inbox (written by the Project Lead)

Newest at the top. Do the unticked entries from the oldest; tick them in your `status.md`.

## 2026-12-10

- [ ] **4. Plan 0.5, the first version that deletes (no code yet).** Read `docs/design/requirements.md`,
  `docs/design/roadmap.md` (0.5 row), the safety rules in `CLAUDE.md` (scan → report → approval → action, user chooses
  permanent / Recycle Bin / holding area, log every deletion, never fail silently, one elevation prompt per batch) and
  `docs/process/lessons-adopted.md`. Write `docs/reviews/2026-12-xx-plan-0.5.md` on a new branch `v0.5`: scope, design
  of the deletion path, how each safety rule is tested automatically, the checklist idea (0.5 ships alone, at most 5
  steps). Product questions under "Needs the owner" in your status, with a recommended option first.
  *Done:* the plan is pushed and listed in your status.
- [ ] **3. Hold 0.3.1, do not publish.** Branch `v0.3.1` is built and green (fixes from the owner's 0.3.0 test, coconut
  logo, colours from the logo). It waits for the owner's logo-style choice (Q33) and his yes. When the answer is in
  this inbox: apply the chosen style on `v0.3.1` (take it from the matching preview branch if glassy or outlined),
  update `CHANGELOG.md` and step 5 of the 0.3.1 checklist in `docs/TESTING.md`, get CI green, report. Never publish
  until the inbox says the owner said yes.
- [ ] **2. Screens of the three logo styles.** CI runs on `preview-glassy` and `preview-outline` were started by hand
  on 2026-12-10 and were still running at handover. Check them (`gh api .../actions/runs?branch=...`). If a run failed
  or hung, start it once more with the REST dispatch call (lesson L-13) and say so in your status. From each run's UI
  test log take the `SHOT dark-1-TabOverview.png` and `SHOT light-1-TabOverview.png` lines (base64), and stack Dark
  above Light, 900 px wide. Do the same for the latest green run of `v0.3.1` (the flat style). Save them on this
  branch as `docs/sessions/dev/previews/flat.png`, `glassy.png`, `outlined.png`. Look at each one and note in your
  status anything that looks wrong (unreadable text, logo hard to see, broken layout).
  *Done:* three pictures pushed, listed in your status with one line each. Brand & Marketing uses them for Q33.
- [ ] **1. Take over.** Read `CLAUDE.md`, `docs/HANDOVER.md`, `docs/STATUS.md`, `docs/PITFALLS.md`, then this
  folder's `README.md`. Check you can build Core locally (`dotnet build src/Cetox.Core`; WPF and tests build only in
  CI). Write your first `status.md`. Do not delete the preview branches or any other branch.

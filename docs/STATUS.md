# Status

- **Current version:** 0.16.0 (published 2026-12-31). **0.17.0** is in work on `v0.17`: map on Space, Store apps and scheduled tasks in Startup apps, and the
  polish of group 8 are built; the "Check first" places (CHK) follow after the blind test. Released before: 0.15.0 (2026-12-31), 0.14.0 (2026-12-31),
  0.13.0 (2026-12-27), 0.12.0 (2026-12-21), 0.11.0, 0.10.0, 0.9.0, 0.5.1, 0.5.0, 0.4.0, 0.3.0.
- **Owner's last report (2026-12-31):** 0.16.0 passed all ten steps. Notes: Startup apps did not follow Task Manager (APP-05) and the two cards of a
  narrow Clean up were uneven (inbox 150); both are changed on `v0.17`.
- **Whole-project review of 0.11.0:** 99 findings, each assigned to 0.12.0–0.17.0; 1.0.0 follows when all are closed
  (D-062).
- **Phase:** actions (0.5+).
- **Tests (CI, windows-latest):** unit (copied folders over every pair of user folders, the diagnostic copy's
  masking and rolling, border and bar contrast, duplicate rules over many cases, report outline privacy, admin rules), Windows
  (switches round-trip, PDF opens with links and bookmarks, driver store, planner), end-to-end report, self-test and
  PDF, UI: every page light/dark, pointer check, sandbox cleaning, your own files, a copied folder with "Keep"
  on every copy, the categories and side panel of Clean up (Light and Dark, narrow), the one-line update banner with a made-up offer,
  the diagnostic copy without user or PC name, startup off/on, closing an app, Windows temp through the real helper, the helper's
  refusals, entries for everyone, a Program Files leftover, Windows settings, website pictures (Axe.Windows 0 errors).
- **Not yet in place:** the standard-account prompt and driver removal are tested on the test PC only (checklist); "Check first" places (CHK).
- **Next:** the blind test of 0.16.0 (D-086) and its faults; then CHK, the review and the checklist of 0.17.0.

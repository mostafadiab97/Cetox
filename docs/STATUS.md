# Status

- **Current version:** 0.14.0 (published 2026-12-31; the owner's test is open). **0.15.0** (security hardening, group 6) is on `v0.15`,
  waiting for the owner's yes to publish. Released before: 0.13.0 (2026-12-27), 0.12.0 (2026-12-21),
  0.11.0, 0.10.0, 0.9.0, 0.5.1, 0.5.0, 0.4.0, 0.3.0.
- **Owner's last report (2026-12-21):** 0.11.0, 8 of 8 steps passed; the bar should be solid (done in 0.12.0).
- **Whole-project review of 0.11.0:** 99 findings, each assigned to 0.12.0–0.17.0; 1.0.0 follows when all are closed
  (D-062).
- **Phase:** actions (0.5+).
- **Tests (CI, windows-latest):** unit (copied folders over every pair of user folders, the diagnostic copy's
  masking and rolling, border and bar contrast, duplicate rules over many cases, report outline privacy, admin rules), Windows
  (switches round-trip, PDF opens with links and bookmarks, driver store, planner), end-to-end report, self-test and
  PDF, UI: every page light/dark, pointer check, sandbox cleaning, your own files, a copied folder with "Keep this one"
  on every copy, the selection bar floating over the list (Light and Dark), the one-line update banner with a made-up offer,
  the diagnostic copy without user or PC name, startup off/on, closing an app, Windows temp through the real helper, the helper's
  refusals, entries for everyone, a Program Files leftover, Windows settings, website pictures (Axe.Windows 0 errors).
- **Not yet in place:** the never-do guard is on, but was not loaded in a chat that added the repository after starting (2026-12-31); the standard-account prompt and driver removal are tested
  on the test PC only (checklist); Store-app and scheduled-task startup entries.
- **Next:** owner tests 0.14.0; owner's yes → publish 0.15.0 → owner runs its checklist (8 steps) → 0.16.0 (structure and documents).

# Status

- **Current version:** 0.15.0 (published 2026-12-31). **0.16.0** (structure, documents, update check, error codes, hardware advice) is on `v0.16`,
  waiting for the owner's yes to publish. Released before: 0.14.0 (2026-12-31), 0.13.0 (2026-12-27), 0.12.0 (2026-12-21),
  0.11.0, 0.10.0, 0.9.0, 0.5.1, 0.5.0, 0.4.0, 0.3.0.
- **Owner's last report (2026-12-31):** the update check is slow (UPD-07, in 0.16.0). The report on 0.15.0's checklist is open.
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
- **Not yet in place:** the standard-account prompt and driver removal are tested on the test PC only (checklist); Store-app and
  scheduled-task startup entries (0.17.0).
- **Next:** owner's yes → publish 0.16.0 → owner runs its checklist (10 steps); the blind test of 0.15.0 → 0.17.0.

# Status

- **Current version:** 0.17.0 (published 2027-01-02): map on Space, Store apps and scheduled tasks in Startup apps, "Check first" places and old downloads
  can be removed, the 19 faults of the first blind test. Released before: 0.16.0, 0.15.0, 0.14.0 (all 2026-12-31),
  0.13.0 (2026-12-27), 0.12.0 (2026-12-21), 0.11.0, 0.10.0, 0.9.0, 0.5.1, 0.5.0, 0.4.0, 0.3.0.
- **Owner's last report (2027-01-02):** 0.17.0 passed steps 1 to 5, 9 and 10; step 8 skipped; from step 6: a place with more than 100,000 files could not be held.
- **In work:** 0.17.1 on branch `v0.17.1`: HLD-12, WAY-09, CHK-02, DUP-08, DUP-11, SPC-03, then the remaining faults of the second blind test.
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
- **Not yet in place:** the standard-account prompt and driver removal are tested on the test PC only (checklist).
- **Next:** the second blind test (`docs/process/blind-test.md`); its faults go into 0.17.1; the owner's checklist of 0.17.1 (`docs/TESTING.md`); then 1.0.0 (D-062).

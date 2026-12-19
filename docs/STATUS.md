# Status

- **Current version:** 0.10.0 (built 2026-12-19 on `v0.10`, waiting for the owner's yes to publish): the three
  steps of the 0.9.0 test that failed (duplicates "Keep this one", the empty leftovers section, animations), admin
  actions on a standard account (D-056), the Clean up selection bar, the PDF report, and website pictures from the
  invented Example PC (D-055). Released before: 0.9.0 (2026-12-14), 0.5.1, 0.5.0, 0.4.0, 0.3.0.
- **Owner's last report (2026-12-19):** 0.9.0, 17 of 20 steps passed (12, 13, 19 fixed in 0.10.0).
- **Phase:** actions (0.5+).
- **Tests (CI, windows-latest):** unit (duplicate rules over many cases, report outline privacy, admin rules), Windows
  (switches round-trip, PDF opens with links and bookmarks, driver store, planner), end-to-end report, self-test and
  PDF, UI: every page light/dark, pointer check, sandbox cleaning, your own files, a copied folder with "Keep this one"
  on every copy, the selection bar, startup off/on, closing an app, Windows temp through the real helper, the helper's
  refusals, entries for everyone, a Program Files leftover, Windows settings, website pictures (Axe.Windows 0 errors).
- **Not yet in place:** never-do hook switched on (owner); the standard-account prompt and driver removal are tested
  on the test PC only (checklist); Store-app and scheduled-task startup entries.
- **Next:** owner's yes → publish 0.10.0 → owner runs its checklist (10 steps).

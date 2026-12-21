# Status

- **Current version:** 0.11.0 (built 2026-12-21 on `v0.11`, waiting for the owner's yes to publish): copied folders
  found and removed whole (step 4 of the 0.10.0 test), the floating Clean up bar (step 2), a diagnostic log with a
  masked copy, user release notes with a build check, a one-line update banner, the approved border and bar colours.
  Released before: 0.10.0 (2026-12-19), 0.9.0, 0.5.1, 0.5.0, 0.4.0, 0.3.0.
- **Owner's last report (2026-12-21):** 0.10.0, steps 1, 3, 5, 6, 7, 9, 10 passed; 8 not testable; 2 and 4 fixed in 0.11.0.
- **Phase:** actions (0.5+).
- **Tests (CI, windows-latest):** unit (copied folders over every pair of user folders, the diagnostic copy's
  masking and rolling, border and bar contrast, duplicate rules over many cases, report outline privacy, admin rules), Windows
  (switches round-trip, PDF opens with links and bookmarks, driver store, planner), end-to-end report, self-test and
  PDF, UI: every page light/dark, pointer check, sandbox cleaning, your own files, a copied folder with "Keep this one"
  on every copy, the selection bar floating over the list (Light and Dark), the one-line update banner with a made-up offer,
  the diagnostic copy without user or PC name, startup off/on, closing an app, Windows temp through the real helper, the helper's
  refusals, entries for everyone, a Program Files leftover, Windows settings, website pictures (Axe.Windows 0 errors).
- **Not yet in place:** never-do hook switched on (owner); the standard-account prompt and driver removal are tested
  on the test PC only (checklist); Store-app and scheduled-task startup entries.
- **Next:** owner's yes → publish 0.11.0 → owner runs its checklist (8 steps).

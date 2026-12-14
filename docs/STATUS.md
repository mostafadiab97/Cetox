# Status

- **Current version:** 0.9.0 (built 2026-12-14 on `v0.9`, waiting for the owner's yes to publish): 0.6–0.9 together
  (D-046): safer updates, the 0.5.1 notes, startup apps off/on and closing heavy apps, deeper cleanup of your own files
  (duplicates, big old files, leftovers), admin actions through Windows' prompt (Windows' own leftovers, Program Files
  leftovers, old drivers, startup entries for everyone, report for IT), and the Windows settings page. Released before:
  0.5.1, 0.5.0 (2026-12-12), 0.4.0, 0.3.0.
- **Helper review (0.9):** 1 blocker (copied duplicates never removed: wrong time rule), 8 should-fix, 6 nits; all
  fixed or recorded, with tests (`docs/reviews/2026-12-14-code-review-0.9.md`). CI then found one more: the admin-only
  folder check had a wrong TrustedInstaller SID (nothing offered; safe), fixed.
- **Phase:** actions (0.5+).
- **Owner's last report (2026-12-12/13):** 0.5.1 all 5 steps passed; notes on the log, "already gone" and the pointer
  (in 0.9.0).
- **Tests (CI, windows-latest):** unit, Windows (real files, registry stand-ins, the driver store), 2 performance,
  end-to-end report and self-test, UI: every page light/dark, glass/solid, pointer check, sandbox cleaning, your own
  files, startup off/on, closing an app, Windows temp through the real administrator helper, the helper's refusals
  (changed list, file outside the list, link, no log line), entries for everyone, a Program Files leftover, the Windows
  settings page (Axe.Windows 0 errors).
- **Not yet in place:** never-do hook switched on (owner), Store-app and scheduled-task startup entries; driver removal
  is tested on the test PC only (checklist step 16); website screenshots (inbox 30).
- **Next:** owner's yes → publish 0.9.0 → owner runs its checklist (20 steps).

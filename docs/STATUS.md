# Status

- **Current version:** 0.1.0 (released 2026-12-08). **0.2.0** (new look + Windows status + the three 0.1 fixes) is
  built and reviewed (branch `v0.2`); published 2026-12-10 after the owner's yes (D-034).
- **Phase:** scan and report features first (0.1–0.4), actions after (0.5+) (D-017).
- **Owner's last report (2026-12-09):** 0.1.0 all 5 steps passed; C: scanned in 89 s. Found: second Scan did nothing,
  scan summary not copyable, "Copy report" copied the self-test after one ran. All three fixed on branch v0.1.1.
- **Tests (CI, windows-latest):** 79 unit, 12 Windows, 1 performance, end-to-end report and self-test, page test in light
  and dark (screenshots, Axe.Windows 0 errors, second scan, separate copy buttons, opt-in network check).
- **Not yet in place:** never-do hook, helper-agent definitions (`docs/AGENT-WORKFLOW.md`), third-party notices file,
  Store-app and scheduled-task startup entries.
- **Next:** owner runs the 0.2.0 checklist (first real auto-update from 0.1.0); then 0.3 + 0.4 as one release (D-033).

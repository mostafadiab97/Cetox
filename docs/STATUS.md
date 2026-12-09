# Status

- **Current version:** 0.0.1 — smoke test (2026-12-07), passed. Repository recreated 2026-12-08 with a clean history;
  0.0.1 is not re-released. **0.1.0 ("Look: space and speed") is built, reviewed and ready**; it is released on 2026-12-08 after the owner's yes (D-023).
- **Phase:** scan and report features first (0.1–0.4), actions after (0.5+) (D-017).
- **Owner's last report (2026-12-09):** 0.1.0 all 5 steps passed; C: scanned in 89 s. Found: second Scan did nothing,
  scan summary not copyable, "Copy report" copied the self-test after one ran. All three fixed on branch v0.1.1.
- **Tests (CI, windows-latest):** 43 unit, 11 Windows, 1 performance (50,000 files in 0.22 s), end-to-end report and
  self-test, page test with screenshots and Axe.Windows (0 errors). Real scan of the runner's C: 1.2 M files in ~7 min.
- **Not yet in place:** never-do hook, helper-agent definitions (`docs/AGENT-WORKFLOW.md`), third-party notices file,
  Store-app and scheduled-task startup entries.
- **Next:** 0.2 = new look (D-026..D-031) + the three 0.1 fixes + Windows status page + ticket-ready report +
  "hide file names" (D-022). One release at the end; screenshots to the owner midway.

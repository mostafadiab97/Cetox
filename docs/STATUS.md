# Status

- **Current version:** 0.0.1 — smoke test (2026-12-07), passed. Repository recreated 2026-12-08 with a clean history;
  0.0.1 is not re-released. **0.1.0 ("Look: space and speed") is built and in review** (`0.1.0-dev`).
- **Phase:** scan and report features first (0.1–0.4), actions after (0.5+) (D-017).
- **Owner's last report (2026-12-07):** 0.0.1 all 5 steps passed on the test PC; no Windows or antivirus warnings.
- **Tests (CI, windows-latest):** 37 unit, 9 Windows, 1 performance (50,000 files in 0.22 s), end-to-end report and
  self-test, page test with screenshots and Axe.Windows (0 errors). Real scan of the runner's C: 1.2 M files in ~7 min.
- **Not yet in place:** never-do hook, helper-agent definitions (`docs/AGENT-WORKFLOW.md`), third-party notices file,
  Store-app and scheduled-task startup entries.
- **Next:** helper review of 0.1, then release 0.1.0 (merge to main; CI publishes Setup.exe) and the owner's checklist.

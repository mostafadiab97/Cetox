# Status

- **Current version:** 0.5.0 (built 2026-12-12 on `v0.5`, waiting for the owner's yes to publish): safe cleaning (FR-10..13, D-040, D-044) and the look notes of the 0.4.0 test (D-045). Released before: 0.4.0 (2026-12-10), 0.3.0.
- **Helper review (0.5, two rounds):** first round 2 blockers in the holding area (trusted list on the drive, shared
  folder) and should-fix points; second round on the fixes, no blocker, 6 should-fix. All fixed with tests
  (`docs/reviews/2026-12-12-code-review-0.5.md`). Green at `cc9512a` (run 48958422344).
- **Phase:** actions (0.5+): 0.5 is the first version that removes files (Safe places only) (D-017).
- **Owner's last report (2026-12-12):** 0.4.0 all 5 steps passed; Cetox did not follow Windows' light/dark change until restarted (fixed in 0.5.0, with a test); coconut everywhere inside the app (done).
- **Tests (CI, windows-latest):** unit (with the 0.5 safety rules on fake file operations, the glass rule, text
  contrast), Windows (with the 0.5 file operations on real files on C: and D:), 2 performance (scan; 20,000 files held
  and restored), end-to-end report and self-test, UI: pages in light and dark, glass and solid, live mode change, the
  mode switch, and a full cleaning in a sandbox profile (Axe.Windows 0 errors).
- **Not yet in place:** never-do hook, helper-agent definitions (`docs/AGENT-WORKFLOW.md`), third-party notices file,
  Store-app and scheduled-task startup entries.
- **Next:** owner's yes → publish 0.5.0 → owner runs its checklist (10 steps). Then 0.9.0 = 0.6–0.9 (D-046).

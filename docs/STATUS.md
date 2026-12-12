# Status

- **Current version:** 0.5.1 (built 2026-12-12 on `v0.5.1`, waiting for the owner's yes to publish): fixes the crash of the 0.5.0 test (progress line updated from a background thread), crash record and notice, reasons in the log, holding area at the top, arrow pointer. Released before: 0.5.0 (2026-12-12), 0.4.0, 0.3.0.
- **Helper review (0.5, two rounds):** first round 2 blockers in the holding area (trusted list on the drive, shared
  folder) and should-fix points; second round on the fixes, no blocker, 6 should-fix. All fixed with tests
  (`docs/reviews/2026-12-12-code-review-0.5.md`). Green at `cc9512a` (run 48958422344).
- **Short review (0.5.1):** no blocker; 3 should-fix and 5 nits fixed (`docs/reviews/2026-12-12-code-review-0.5.1.md`). Green at `bb42549` (run 48994202156).
- **Phase:** actions (0.5+): 0.5 is the first version that removes files (Safe places only) (D-017).
- **Owner's last report (2026-12-12):** 0.5.0 all 10 steps passed; Cetox closed by itself after "Remove for good" in the holding area (fixed in 0.5.1, reproduced in a screen test first); log without reasons, holding area at the bottom, hand pointer everywhere (all in 0.5.1).
- **Tests (CI, windows-latest):** unit (with the 0.5 safety rules on fake file operations, the glass rule, text
  contrast), Windows (with the 0.5 file operations on real files on C: and D:), 2 performance (scan; 20,000 files held
  and restored), end-to-end report and self-test, UI: pages in light and dark, glass and solid, live mode change, the
  mode switch, and a full cleaning in a sandbox profile (Axe.Windows 0 errors).
- **Not yet in place:** never-do hook, helper-agent definitions (`docs/AGENT-WORKFLOW.md`), third-party notices file,
  Store-app and scheduled-task startup entries.
- **Next:** owner's yes → publish 0.5.1 → owner runs its checklist (5 steps). Then 0.9.0 = 0.6–0.9 (D-046), with safer updates (D-048) first.

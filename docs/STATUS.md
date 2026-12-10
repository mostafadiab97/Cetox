# Status

- **Current version:** 0.4.0 (built 2026-12-10 on `v0.4`, waiting for the owner's yes to publish): the glass look (D-039) with the 0.3.1 fixes; 0.3.1 is not published on its own. Released before: 0.3.0 (= 0.3 + 0.4, D-033).
- **Phase:** scan and report features first (0.1–0.4), actions after (0.5+) (D-017).
- **Owner's last report (2026-12-10):** 0.3.0 steps 1–5, 7, 9 passed; 6 needed "Look again"; 8 history row showed no change; report had no cleanup section (fixed in 0.3.1).
- **Tests (CI, windows-latest):** unit (with the glass rule and text contrast of Light and Dark), 12 Windows, 1 performance,
  end-to-end report and self-test, page test in light and dark, glass and solid (screenshots, Axe.Windows 0 errors,
  second scan, separate copy buttons, opt-in network check).
- **Not yet in place:** never-do hook, helper-agent definitions (`docs/AGENT-WORKFLOW.md`), third-party notices file,
  Store-app and scheduled-task startup entries.
- **Next:** owner's yes → publish 0.4.0 → owner runs its checklist (5 steps). Then 0.5 (first deleting version, alone; plan on `v0.5`, D-040).

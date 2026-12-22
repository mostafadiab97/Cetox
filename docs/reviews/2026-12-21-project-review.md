# Whole-project review of 0.11.0 (2026-12-21)

**Scope.** Release 0.11.0, `main` at `d44ab63`: about 21,000 lines of C# and XAML; tests 862 Core, 82 Windows,
23 screen, 2 performance (CI run 50765190986). Six reviewers, each reading the code, the documents and the CI log
(47 screenshots): data safety (`D-`), security and privacy (`X-`), reliability on real PCs (`R-`), usability and
honesty (`F-`), UI and accessibility (`U-`), code, tests and speed (`S-`, `T-`, `P-`). Nothing could be run on
Windows; claims about real-PC behaviour are marked **I** (inference), checked ones **F** (fact). The six full reports
are in `2026-12-21-review/`. No code was changed during the review.

## Summary

- **Safety holds.** The data-safety reviewer found no way for a file the user did not see listed to be removed, and
  no way for a restore to overwrite a file. *Corrected 2026-12-22: too strong. A second review found that files of a
  copied folder are not listed one by one, and that the Recycle Bin call may take a connected folder along (see
  `2026-12-22-second-review/`).* Core builds with 0 warnings; Axe and the pointer check are clean.
- **Honesty is the weakest area.** Texts in the app, on the website and in the README promise things that are no
  longer true or never were (F-01, F-02, F-04, F-14, X-02, F-18). These are cheap to fix and matter most for "Ready to
  share".
- **Three real gaps before sharing:** uninstall deletes the list of held files (R-01); "Update now" can restart
  Cetox in the middle of a cleaning (D-01 = R-03 = F-11); the update protections the decisions rely on are not
  switched on (X-01, owner's settings).
- **Tests and docs are behind the code in places:** 23 screen tests "pass" in the unit step without running, the
  architecture document misses 14 parts added since 0.5, and nothing tests small windows, 150 % or high contrast.

Counts: High 5, Medium 49, Low 45 (99 findings, a few overlapping; overlaps are named below). *Corrected 2026-12-22:
first written as 4, 45 and 50.*

## Project Lead's grouping (recommended order for 1.0)

| Group | Findings | Why first | Effort |
| --- | --- | --- | --- |
| 1. Owner settings (no code) | X-01 (protect `main`, immutable releases), X-02 (private vulnerability reporting) | Protect updates and the repository today | minutes |
| 2. Honesty fixes | F-01, F-02, F-03 (admin "only way" explained instead of a silent pre-selection), F-04, F-08, F-14, F-18, X-02 text, D-14 | False promises to users | S |
| 3. Data safety and reliability | R-01 (keep the held-files list outside the install folder), D-01/R-03/F-11 (block update while busy), D-02 (unreachable holding drive), D-03 (list files before final removal), D-05/R-02 (full drive reserve), D-06, D-07, R-08 (single instance), D-04 (encrypted file to unencrypted drive: warn) | Never lose track of the user's files | S–M |
| 4. Usability | F-05 (full C: leads to Clean up), F-06/U-04 (review list shows file names), F-09 (short guide and help link), F-10 (report complete regardless of pages opened), F-12, F-07, U-01, U-02, U-03, U-05 (owner's note), U-06, U-08 | What a friend or IT person trips over | S–M |
| 5. Speed and tests | P-01/P-02 (cache the duplicate search, say when the 20 GB limit is hit), P-03/R-06 (stoppable restore, 13× slower than hold), T-01 (empty test passes), T-02, U-09 (small window, 150 %, high contrast in CI), D-09, R-07 (install → update → uninstall test) | Keep 1.0 trustworthy | M |
| 6. Security hardening | X-03 (helper approval proof; SECURITY.md wording), X-04/T-03 (pin versions, lock file), X-05, X-06, X-07, X-10..X-12 | Smaller attack surface | S–M |
| 7. Structure and docs (for a future team, Arabic) | S-01 (reason texts in Core as keys), S-02 (split `CleanupPage`), T-04, T-05, S-05 | Maintainability | M–L |
| 8. Polish (Low) | remaining U-, F-, R-, D- Low items | 1.0 finish | S |

## High findings

| ID | Finding | Evidence | Project Lead's note |
| --- | --- | --- | --- |
| R-01 | Uninstall deletes the only list of held files and the action log; held files stay on the other drive with no way back through Cetox | `HoldingStore.cs:46-47` (store under `%LOCALAPPDATA%\Cetox`, Velopack removes it) | Real; checked the path. Keep the list beside the held files too |
| X-01 | Immutable releases off, `main` unprotected, no rulesets | GitHub API: `protected: false`, 0 rulesets | Checked. Owner's settings, steps given |
| F-01 | Website and tiles promise removal of "Check first", old downloads, Recycle Bin, hibernation file; the app cannot remove them and does not say so | `Planning.cs:33`, `YourFilesPlanner.cs:20-21`, `website/index.html:318-319` | Fix words now; actions are a product question |
| F-02 | Overview still says "turning them off comes later", "Removing them comes in a later version" | `Texts.cs:555`, `:923` | Checked |
| F-03 | Admin review pre-selects "Delete permanently"; one option has no label, one a false reason | `CleanupPage.xaml.cs:566-573`, screenshot `light-14-AdminReview` | Checked: for Windows' own files permanent is the only possible way, so the safety rule holds, but the screen must say so and show correct labels (U-01). Medium in effect |

## Owner decisions needed (product)

1. F-01: should 1.0 add removal for "Check first" places and old downloads, or should the words promise only what
   exists?
2. D-04: a file from an encrypted C: held on an unencrypted drive: warn and let the user choose, or never hold such
   files?
3. R-01: after a reinstall, should Cetox find held batches by itself on the other drive?
4. Colleague test before a wider release (from the 1.0 plan).

## What works well — keep it

From all six reports: no unlisted file can be removed; restore never overwrites; the fingerprint check before
restore; holding per Windows account; review → approval → action everywhere; strict Axe and the pointer test in CI;
the build check on user release notes; Core free of Windows calls and warning-free; the approval click on releases
(now working); texts in one file; the diagnostic-log masking tested over many path forms.

## Discussion log

- 2026-12-21: owner switched on the `main` ruleset (no deletion, no force push) and private vulnerability reporting
  (X-01 part, X-02 part; checked through the GitHub API). Immutable releases wait for the Dev team's check.
- Q55 A: words promise only what exists (F-01 by wording). Q56 A: warn and pre-select the Recycle Bin (D-04).
  Q57 A: holding list copy beside the held files (R-01). Q58 B: no colleague round; 1.0 public once every point is
  closed; until then 0.x versions; colleagues' notes into later versions.

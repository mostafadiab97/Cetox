# dev — status
Updated: 2026-12-10, 20:20 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
All four inbox items handled. The three logo-style pictures are pushed for Brand & Marketing (Q33). 0.3.1 is held,
green, not published. The 0.5 plan waits for four product answers. Nothing running.
## Done since last update
- Three pictures, Dark above Light, 900 px wide, Overview page (`docs/sessions/dev/previews/`):
  - `flat.png` (v0.3.1, run 48605489292): layout and text fine. **The logo is hard to see in Dark**: a dark navy
    coconut on a near-black sidebar (the owner asked for this half in Dark; in Light it reads well).
  - `glassy.png` (preview-glassy, run 48611835339): logo clear in both modes, text readable, soft glow on cards and
    bars; nothing wrong seen.
  - `outlined.png` (preview-outline, run 48611839897): text and layout fine, but **the logo's thin lines look jagged
    at sidebar size and are very faint as the title-bar icon**; the selected menu item and the Yes/No buttons are
    outlines only, so the main choice stands out less than in the other two.
  - Same in all three, not a style issue: the screenshot catches a strip of the CI desktop on the right and bottom
    (the capture is a bit larger than the window); "Windows Server…" and "Host Process for…" are cut with "…"
    because the runner is a Windows Server; one tile has a hover border where the test's mouse rests.
- 0.3.1 checked: last code commit `5fe56b3` green (run 48605489292); the tip `0cb5ed2` adds only docs merged from
  `main` (`[skip ci]`).
- Plan for 0.5: `docs/reviews/2026-12-10-plan-0.5.md` on branch `v0.5` (pushed earlier today).
## Evidence
- Second preview runs: both success (the real-drive scan finished in time this time; first runs hit its 15-minute
  limit on a slow runner disk, see PITFALLS).
- Screenshots taken from the build-job logs (`SHOT dark-1-TabOverview.png`, `SHOT light-1-TabOverview.png`); each
  picture opened and looked at, logos also at double size.
- Privacy check (main's `tools/check-privacy.mjs`) passed on the sessions files; the pictures show only the CI
  runner's window.
- Not checked: local Core build (dotnet cannot be downloaded in this session; CI builds it on every run).
## Changes on GitHub
- Started CI by hand once each on `preview-glassy` (48611835339) and `preview-outline` (48611839897): both green.
- New branch `v0.5` with the 0.5 plan (docs only, `[skip ci]`).
- On `sessions`: this status and the three pictures.
## Needs the owner
- **Q33 logo style** (from Brand & Marketing; pictures above). Dev note, not a recommendation on taste: if flat is
  chosen, the Dark-mode logo needs a lighter version to be visible; if outlined, the small icon sizes need thicker
  lines.
- Four questions for 0.5 (details and costs in section 7 of the plan):
  - **Scope of 0.5.** A: only the Safe places — temp files, error reports, thumbnails, internet and browser caches,
    VS Code and chat caches (recommended). B: also "Check first" caches (Teams, Spotify, package caches). C: also the
    user's own files (Recycle Bin, old downloads, big old files).
  - **Pre-selected way to remove.** A: holding area — restorable, but on the same drive the space comes free only
    when it is emptied (recommended). B: Recycle Bin — familiar, slow for many small files, a full bin drops the
    user's oldest binned files. C: delete permanently — frees space at once, no way back.
  - **Holding area period and emptying.** A: 7 days; Cetox lists expired batches when it opens and removes them
    after one click (recommended). B: 7 days, removed automatically, with a note. C: never automatic, emptied by hand.
  - **What the action log holds.** A: full file paths, kept only on this PC, never in the report (recommended).
    B: folder paths and counts only.
## Inbox items handled
- [x] 2026-12-10 1. Take over (local Core build not possible here, see Evidence)
- [x] 2026-12-10 2. Screens of the three logo styles (pictures pushed, notes above)
- [x] 2026-12-10 3. Hold 0.3.1 (held and green; applying the style waits for Q33, publishing for the owner's yes)
- [x] 2026-12-10 4. Plan 0.5 (pushed on `v0.5`)
## Next
- When Q33 is answered in the inbox: apply the style on `v0.3.1`, update `CHANGELOG.md` and checklist step 5, CI
  green, report. No publishing before the inbox says the owner said yes.
- When the 0.5 answers are in: adjust the plan, then start with the Recycle Bin spike.

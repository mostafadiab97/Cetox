# dev — status
Updated: 2026-12-12, 10:15 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**The look items of 0.5.0 are built and green on `v0.5`** (commit `89f46e9`, run 48950106260). The 0.5 deletion work
has started on its own branch `v0.5-clean` (Core logic and tests done, Windows file operations under way). As said at
09:55: the full 0.5.0 (first deleting version) is **not ready today** without cutting safety; the look items could
ship today as 0.4.1 if the owner wants (question below). Nothing published.
## Done since last update
- `v0.5`: `main` merged in (D-041..D-046).
- **Live light/dark change (inbox 11, owner's 0.4.0 step 2):** reproduced first by a UI test that switches Windows'
  app mode with Cetox open and reads the window's pixels: it failed on the 0.4.0 code ("waited 10 s in vain", run
  48948599995). Cause: Cetox chose its colour file once at start and never listened for Windows' mode change. Fix:
  the colour mode is worked out again on every Windows settings change (and on the user's choice) and the colour
  file is swapped while open; glass, title-bar icon and rows that carry colours follow. The test now passes (2 s).
- **System · Light · Dark switch (inbox 9)** at the bottom of the menu: System pre-selected, repaints at once,
  remembered in settings.json, `--theme` still wins for tests, high contrast wins over everything. One named group;
  arrow keys move and select. First built inside the menu's template, where screen readers cannot reach it (the UI
  test found that); moved into the window over the bottom of the menu.
- **Coconuts inside the app (inbox 10, 11):** menu logo 36 px (blue in Light, glowing in Dark, cropped to the
  coconut so it is as big as the tile was), About as before, **title-bar icon** = the coconut of the mode. Only the
  window's small icon is changed (WM_SETICON, ICON_SMALL), made at the window's DPI; the big icon, which the taskbar
  and Alt+Tab use, stays the exe's light tile, as do Start, shortcuts and the installer. The UI test checks that the
  small icon is Cetox's own, changes with the mode, and the big one does not. High contrast: glowing coconut on a
  dark theme, blue on a light one.
- **Tagline (inbox 10):** "Feeling C sick? Cetox." under "Cetox PC" on the About banner, in `Texts.cs`, same ink as
  the name (checked at 4.5 : 1 on every banner colour).
- **Review 0.4 leftovers:** the "Today: … free" line moved into Core with 4 unit tests; a UI check that Overview shows
  a new warning level at once (no "Look again"); a new warning level redraws the drive rows from the drives already
  read (no Windows reading on the UI thread). Finding 6 (battery saver) no longer applies (D-042).
- **Empty "What grew" box:** after the first scan of a folder it now says "First scan of this folder. Scan it again
  another day to see which folders grew."
- **0.5 deletion work, branch `v0.5-clean`** (merged into `v0.5` when its tests are green): plan builder (Safe places
  only), independent safety guard, way chooser (Q35 A outside C:, Q39 A nothing pre-selected when nothing fits, never
  permanent), 7-day expiry (Q36 A), action log with crash reconcile (Q37 A), runner; 50 unit tests with fake file
  operations covering the plan's safety table (nothing unlisted touched, whole list logged before the first file, no
  log no action, changed files left alone, in-use retried twice then left, full holding drive stops the rest, Stop,
  guard before any operation, every file exactly one outcome). Windows file operations written (exclusive open
  without following links, checks and delete through the same handle, copy-check-delete for the holding area);
  their Windows tests, the Recycle Bin, the holding store, the screens and the review come next.
## Evidence
- Run 48950106260 on `89f46e9`: every step green; 317 unit, 16 Windows, UI: 4 page runs (Axe.Windows 0 errors), the
  live-change test, the look-switch test, warning-level check. Screens in `docs/sessions/dev/previews/0.5/`.
- New in this session: Cetox.Core builds and its tests run in the cloud session too (the .NET SDK from Ubuntu's own
  package archive, and a small local stand-in for the test library kept outside the repository), so Core work no
  longer waits 15 minutes per CI round. CI on Windows stays the judge.
- Not checked: the coconut and switch at 150 % display scaling (CI runs at 100 %), Windows 10.
## Changes on GitHub
- `v0.5`: 5 pushes today (merge of `main`, the failing test first, the look items, two fixes). CI runs 48948599995
  (failed on purpose: the test before the fix), 48949049858 and 48949606384 (failed, fixed), 48950106260 (green).
- New branch `v0.5-clean` for the deletion work (3 pushes; its pushes start no CI, Core tests run here).
- `sessions`: this status, `docs/sessions/dev/previews/0.5/`.
## Needs the owner
- **Q: How do you want to test today?** A: the look items ship today as **0.4.1** (at most 5 steps) and 0.5.0 (safe
  cleaning) follows in about 1–2 days with its own checklist (recommended): something to test today, and the first
  deleting version gets its full review. Cost: one more update and test round. B: keep one release 0.5.0 (D-045) and
  test everything together in 1–2 days. Cost: nothing to test today.
## Inbox items handled
- [x] 2026-12-10 8. 0.4.0 published by the Project Lead (checked on GitHub)
- [x] 2026-12-10 9, 10 and 2026-12-12 11. Look items: green on `v0.5`
- [x] 2026-12-12 12, 14. Q39 A (D-044): built into the way chooser and tested
- [ ] 2026-12-12 13. One release 0.5.0: deletion work in progress on `v0.5-clean`; see the question above
- [ ] 2026-12-12 15. 0.9.0: after 0.5.0 is green and handed over
## Next
- Windows tests for the file operations on the runner (C: and D:), Recycle Bin, holding store with restore and
  expiry, action log store; then the review sheet, progress, result card and holding-area section; sandbox
  end-to-end and performance test; then the cold helper review with a security reviewer.

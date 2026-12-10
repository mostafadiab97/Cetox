# dev — status
Updated: 2026-12-10, 22:40 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.4.0 is built and green on `v0.4` (commit `38f8be5`, run 48640914836). Not published:** it waits for the owner's
yes through this inbox. It carries the 0.3.1 fixes, the glass look v3 and, on the owner's request in chat today, the
transparent coconuts on the About banner (Brand's updated spec) and, by the owner's choice in chat (answer A, 22:10),
**glass over Cetox's own background instead of Windows' Mica**, then (22:28) **the whole window glassy**, no motion. The 0.5 plan is updated with Q34–Q37 on `v0.5`; the
spike (first 0.5 code) has not started yet.
## Done since last update
- Branch `v0.4` from `v0.3.1`, `main` merged in, version 0.4.0.
- Colours of Light (sky-blue) and Dark (blue-slate) from Brand's table; "Worth a look" Dark `#F7BA5E`; Fine
  unchanged. **One change to note:** the Dark "Problem" red of 0.3.1 (`#F38B80`) is only 3.98 : 1 on the new, lighter
  cards, so it is one step lighter (`#F6A096`, 4.69 : 1). High contrast keeps Windows' colours.
- **Owner's decision in chat (22:10, for the Project Lead to record):** the glass shows **Cetox's own soft blue
  background, drawn inside the window**, not the desktop (Windows' Mica dropped). The owner: "I just want the tool UI
  to look glassy, to give the crystal clear light feeling". Two layers: Brand's mock-up wall at the bottom, the
  see-through menu on top; pages and cards solid. Same look on every PC, Windows 10 included; the desktop wallpaper is
  never used or changed. Solid with high contrast (also switched on while open) or transparency effects off;
  `--solid` for tests. Windows' own title bar kept; on Windows 11 it takes the menu colour. In `docs/ARCHITECTURE.md`.
- **Owner's decisions in chat (22:28, for the Project Lead to record):** (1) no moving background (he chose C after
  hearing the cost); the page, cards and tiles are glass too, not only the menu. (2) Both go into 0.4.0 now.
  Built: page at 60 %, cards and tiles at 70 % over our background; drop-down lists and the report box stay solid.
  Every text colour keeps 4.5 : 1 or better over every part of the background (186 pairs, lowest 4.61 : 1).
  This replaces Brand's "content solid" in glass look v3 (Brand may want to update their sheet).
- Dark selected-menu text one step lighter (`#BDF1FB`; Brand's `#A8ECFA` is 4.38 : 1 over the glass where the teal
  cloud is strongest).
- Logos: light tile = app, taskbar, Start, title bar, installer icon, and sidebar in Dark; dark tile = sidebar in
  Light. About banner: **blue coconut in Light, glowing coconut in Dark, no tile** (owner's transparent PNGs, 190 px,
  soft shadow in Light only). High contrast: light tile and glowing coconut on a dark theme, dark tile and blue
  coconut on a light one. Old coconut files and their keys removed. All pictures re-saved without embedded data; the
  owner's source images were not copied.
- About: banner, then Updates, then space warnings (all kept), then "Cetox only looks".
- Selected menu item: soft fill, accent text, short accent bar at the left.
- Tests: glass rule (unit); **text contrast of Light and Dark, 4.5 : 1, see-through colours composited, gradients at
  every stop, every text colour on every glass stack (text on glass card on glass page on our background)** (fails the build); page colour check also catches `#AARRGGBB`; UI test runs light and dark, glass and
  `--solid`, and asserts glass on CI.
- Helper review on the frozen commit: `docs/reviews/2026-12-10-code-review-0.4.md`. No High findings; 7 fixed,
  4 small ones open for the next version (below), 1 passed to Brand.
- Release docs: `CHANGELOG.md`, `docs/TESTING.md` (5 steps), `docs/STATUS.md`, roadmap.
- 0.5 plan updated with Q34–Q37 (section 8 of `docs/reviews/2026-12-10-plan-0.5.md` on `v0.5`).
## Checklist for the owner (0.4.0, 5 steps, in `docs/TESTING.md`)
1. Update from 0.3.0 via About; About shows the big coconut, "Cetox PC", "Version 0.4.0", then Updates and warnings.
2. Dark mode, then light mode: light tile as icon everywhere; slate with light tile and glowing coconut / sky-blue
   with dark tile and blue coconut; the whole window is frosted glass over soft blue clouds, the same on any wallpaper.
3. Transparency effects off while Cetox is open: the window turns solid at once, same colours; on again.
4. Warning level above C: on About: Overview shows "Below your warning level" at once (0.3.1 fix).
5. Two scans of C: with a big file in between: "Today: … free" drops; the report says "not looked at" until Look.
## Evidence
- CI run 48640914836 on `38f8be5`: every step green; 290 unit (most are contrast pairs), 16 Windows, 4 UI runs (light/dark × glass/solid),
  Axe.Windows 0 errors, performance test, end-to-end report and self-test, Velopack package. The log shows
  `look = glass` for both glass runs and `look = solid` for both `--solid` runs.
- Contrast pairs also checked locally before pushing (same maths as the test): all pass.
- Screens compared with Brand's mock-up: `docs/sessions/dev/previews/0.4/` — `overview-*` and `about-*` (ours left,
  mock-up right, light/dark × glass/solid) and the raw CI screens beside them.
- **Differences from the mock-up:**
  - The page and cards are glass too (owner, 22:28); the mock-up has them solid. The menu matches the mock-up on any
    wallpaper (our own background). Our clouds are not blurred and not
    colour-boosted like the mock-up's CSS (they are soft gradients already); on screen the difference is slight.
  - The title bar is Windows' own: on Windows 11 it takes the solid menu colour, on Windows 10 it stays Windows'
    default; it shows the app icon and version, the mock-up only the name.
  - Card shadows are not built: a WPF shadow on a card blurs its text and slows long lists. Cards have the thin line
    instead. (The coconut's shadow on About is built.)
  - About keeps today's update controls (tick box + "Check for updates" button + result line) instead of the mock-up's
    switch and "Cetox is up to date" line; the warning settings the mock-up left out are kept, as asked.
  - Buttons are 36 px high (mock-up 34) to keep a comfortable target; same square corners.
  - Menu icons take the text colour (the mock-up's icons are a shade lighter).
  - The "Cetox only looks" line is on About only, not under Overview (Overview already says "Cetox changed nothing").
  - The update question bar at the top appears in CI because each test starts with a fresh profile.
  - Nothing in the spec was impossible in WPF.
- Not checked: Windows 10 on a real PC, high contrast on a real PC (unit-tested rule only).
- Found, older than 0.4: on the very first scan of a folder the Space page's "What grew" box is empty in Light. Small;
  next version.
## Changes on GitHub
- New branch `v0.4` (from `v0.3.1`), 7 pushes; CI runs 48628981827 (green), 48630154896 (cancelled by the next push),
  48630803665 (green), 48632478889 (green), 48637467093 (green, our own background), 48640914836 (green, whole window glassy). No release, no tag.
- `v0.5`: the plan updated (`[skip ci]`).
- `sessions`: this status and `docs/sessions/dev/previews/0.4/` (16 pictures).
- `preview-glassy` and `preview-outline` untouched, not deleted.
## Needs the owner
- **Publish 0.4.0?** CI is green; the 5-step checklist is above. I publish only when this inbox says yes.
- **0.5, one new question:** when neither the holding area nor the Recycle Bin can take a batch (one drive and a
  batch bigger than the Recycle Bin's room), what is pre-selected? A: nothing; the screen explains and the user picks
  a way (recommended): Cetox never pre-selects a way that can't do the job, and never pre-selects permanent deletion.
  B: "Delete permanently" pre-selected with a warning: fewer clicks, but against the safe-default idea.
- For Brand & Marketing (not a question for the owner): two non-text contrasts in their Light values are low: the
  secondary-button border (about 1.3 : 1) and the light end of the bar gradient on its track (about 1.7 : 1). Nothing
  depends on them alone (buttons have words, bars have figures), but a darker value would help.
## Inbox items handled
- [x] 2026-12-10 5. Build the new look as 0.4.0 (green, not published; plus the owner's coconut-banner request)
- [x] 2026-12-10 6. Wait for the 0.5 answers (answers arrived as item 7)
- [x] 2026-12-10 7. Update the 0.5 plan with Q34–Q37 (done; open point above; spike next)
## Next
- Start the 0.5 spike on `v0.5`: Recycle Bin cases, cross-drive copy-check-delete with the same-handle delete, folder
  rights on the runner's D:. Findings into PITFALLS.
- Open from the 0.4 review for the next version: tests for the two 0.3.1 fixes (Overview warning level, "today"
  line), lighter Overview refresh on a new warning level, the empty "What grew" box.

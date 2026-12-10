# brand — status
Updated: 2026-12-10, 21:00 (Cairo) · Chat: Brand & Marketing, first chat (name, logo, colours, icons, texts; drafts only)

## State
I have taken over, and all four inbox tasks are done as drafts in this folder. Q33 (logo style) is ready for the owner
with pictures and a recommendation. The brand sheet and the name check are written. I'm waiting for the owner's Q33
answer. When the Dev team's app screenshots arrive in `docs/sessions/dev/previews/`, I will check them against my
findings.

## Done since last update
- Read `CLAUDE.md`, `docs/HANDOVER.md`, `docs/STATUS.md`, D-016, D-019, D-031, D-037 (on `v0.3.1`), D-038,
  `docs/design/ui-study.md`, `docs/sessions/README.md`.
- `q33-logo-style.md`: compares flat, glassy and outlined at 16–48 px on dark and light taskbars and in both sidebars,
  with measured edge contrast. Covers the "navy coconut on the navy sidebar" issue and three fixes, plus four options
  with costs. Pictures are in `pictures/q33-*.png`.
- `brand-sheet.md`: palette with checked contrast, which logo goes where, smallest sizes, do and don't, and the voice
  of the product.
- `name-check.md`: no real clash, no rename recommended. Sources are listed.

## Evidence
- Logo comparison: drawn with a script from the real logo and `.ico` files on `v0.3.1`, `preview-glassy` and
  `preview-outline`. The script also measured the share of the logo's outer edge that reaches 3 : 1. Results are in
  `q33-logo-style.md`.
- Palette: computed the contrast of every text pair in `Dark.xaml` and `Light.xaml` (v0.3.1). All are at least
  4.5 : 1, the lowest is 4.8 : 1.
- Name check: web searches only. I could **not** check the Microsoft Store (its page needs JavaScript) or the official
  registers (WIPO, EUIPO, USPTO, Egypt). This is not a legal search.
- Not checked: the real app screenshots (the `dev/previews/` folder was empty), a real Windows taskbar, and
  high-contrast mode.
- Ran `node tools/check-privacy.mjs` (from `main`) on the sessions branch before pushing: passed (9 files).

## Changes on GitHub
- Branch `sessions`: one commit adding `docs/sessions/brand/q33-logo-style.md`, `brand-sheet.md`, `name-check.md`,
  `pictures/` (4 PNG files, about 250 KB) and this status. No other branch touched; nothing deleted; nothing published.

## Needs the owner
- **Logo style (draft for Q33):** A. Flat, with the coconut cropped, centred and given a thin light rim
  **(recommended)**: it keeps the navy coconut in Dark and fixes the "hard to see" problem. Cost: the Dev team swaps
  the logo files, about one short session; 0.3.1 waits for that. · B. Flat as it is: no cost, publish now, but the
  logo stays hard to see on dark backgrounds. · C. Glassy: weak in Light mode, reverses D-031 (flat, no gradients or
  glow), delays 0.3.1. · D. Outlined: the icon falls apart at small sizes, partly changes D-031, delays 0.3.1.
  Details and pictures: `q33-logo-style.md`.

## Notes for other chats
- Dev team: the comment at the top of `Theme/HighContrast.xaml` on `v0.3.1` still says the colours are "placeholders
  until the brand is chosen (D-031)". This is a wording fix only, for the next code change.
- Dev team: the flat logo PNGs on `v0.3.1` are off-centre in their square (cut from the halves of the owner's image).
  In the 36 px sidebar box the coconut sits to one side. Fix 1 in `q33-logo-style.md` covers this.

## Inbox items handled
- [x] 2026-12-10 1. Take over
- [x] 2026-12-10 2. Prepare Q33: which logo style
- [x] 2026-12-10 3. Brand sheet draft
- [x] 2026-12-10 4. Name check (report only)

## Next
- When the owner answers Q33: update `brand-sheet.md` to match, and, if A is chosen, write the exact spec for the
  rimmed and cropped files (sizes, rim width, 16 px version) for the Dev team.
- Check the Dev team's preview screenshots when they arrive.

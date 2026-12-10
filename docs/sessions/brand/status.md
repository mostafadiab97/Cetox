# brand — status
Updated: 2026-12-10, 23:45 (Cairo) · Chat: Brand & Marketing, first chat (name, logo, colours, icons, texts; drafts only)

## State
**Now (v3):** the owner answered: the darker small icon with a thin outline, a larger source image, version 1's
blue-slate Dark, and glass only on the title bar and sidebar with solid content. `glass/v3/` is the final proposal (looks,
colours, icons including `cetox.ico`), ready for the Project Lead to record and the Dev team to build. Earlier:
The owner asked us directly (not through the inbox) for a lighter, glassy look in both modes and for tile logos with
fixed rules. The proposal is ready in `glass/`: mock-ups of the app in Light, blue-slate Dark and grey Dark, each with
and without transparency; the tile icons; and short research on how Apple does it and how Windows can. Four questions
for the owner are below. Q33 (logo style) is answered by his message, so my Q33 draft is marked as replaced.

## Done since last update
- Owner sent the coconut as layered pieces (back half, straw, umbrella, front half). Done: `assets/parts-layered/`,
  with the front half fitted to the back (scale 1.08–1.09, matched by pixels), straw and umbrella placed inside the
  opening (owner's correction: the umbrella was first placed behind the front wall), exact positions in
  `assembly-*.json`, and assembled pictures. Idea note updated.
- Owner sent the logo as separate parts for a possible animation later. Done: `assets/parts/` (coconut,
  straw and umbrella in glow and blue styles, each with only its own glow, plus `layout.json`), a metadata-free copy of
  the source, and the idea note `ideas/icon-animation.md` (where it could play, Windows' animation setting, sound
  options and licence). Not planned yet; no question for the owner until he decides.
- Owner sent transparent PNGs of both coconuts for the banners. Done: `assets/` for the Dev team (coconut
  cut-outs in one shared frame, 64–590 px; final tiles; `cetox.ico`; the source images without embedded metadata;
  a which-file-where README). The About banner mock-ups now use the coconut without a tile (readability 4.9 : 1 or
  better).
- Owner: remove the tile outline, and show the coconut + name as a banner on the About page. Done: plain light
  tile everywhere and a new `cetox.ico`; About page mock-ups in Light and Dark (`glass/v3/about-*.png`), checked
  for readability (lowest 4.65 : 1).
- **Version 3:** `glass/v3/` with the final Light and Dark mock-ups (glass and solid), tiles from the owner's
  1408 × 704 image, the light tile with a thin dark **tile** outline (owner's correction; the first try outlined the
  coconut and is kept as superseded), `cetox.ico`, colour table
  and readability results (all text 5.1 : 1 or better). `brand-sheet.md` colours and logo sizes updated to v3.
- **Version 2 (owner's feedback: "exactly what I wanted"; use his glassy coconut image, lighter blues):**
  `glass/v2/` with Light and Dark mock-ups (glass and solid), tiles made from his image, a deeper-blue small icon
  variant, colour table and readability results (`glass/v2/README.md`). All text is 4.7 : 1 or better.
  Finding: the light tile on a light taskbar is soft (below Microsoft's 3 : 1 guidance), so there's a question below.
- `glass/glass-proposal.md`: what the owner asked, pictures, research summary with sources, colours, readability
  checks, what it changes (D-031, D-037), the Dev team work, and the questions.
- `glass/*.png`: app mock-ups (glass and solid, three palettes), before/after against 0.3.1, icon sheet.
- `glass/icons/`: light and dark tile at 16–1024 px plus two `.ico` files (mock-up quality, from the 512 px cut-outs).
- `glass/mockup/`: the HTML the pictures were made from (open `app.html?mode=dark&solid=1` and so on).
- `brand-sheet.md`: logo section rewritten to the owner's tile rules; colours marked as waiting for the glass decision.
- `q33-logo-style.md`: marked as replaced.
- Research by a helper agent (Fable model, which the owner allowed): Apple glass guidance, dark-mode base colours,
  Mica/Acrylic on Windows, WPF options, icon guidance. Its sources are in the proposal.

## Evidence
- Contrast measured on the rendered mock-ups and on the solid fallback colours: lowest text 5.1 : 1 (Light),
  5.9 : 1 (blue-slate Dark), 7.0 : 1 (grey Dark); button text 6.8–9.6 : 1; bars against tracks 4.7–6.0 : 1.
- Not checked: a real WPF window with Mica (only the Dev team can build that); real wallpapers (the mock-up uses a
  made-up soft gradient, and real Mica is subtler than the blur in the pictures); high-contrast mode.
- Privacy check (`tools/check-privacy.mjs` from `main`) run before the push: passed.

## Changes on GitHub
- Branch `sessions`, earlier today: commit `b0bb41f` (Q33 draft, brand sheet, name check, pictures).
- Branch `sessions`, 21:15: commit `2291c1c` adding `docs/sessions/brand/glass/` (about 4.4 MB of pictures, icons and HTML)
  and updating `brand-sheet.md`, `q33-logo-style.md` and this status. No other branch touched; nothing deleted or
  published.
- Branch `sessions`, 21:45: commit `ceacb1e` adding `docs/sessions/brand/glass/v2/` (about 3.9 MB: pictures, icons, the
  owner's source image, HTML) and updating this status. Nothing deleted or published.
- Branch `sessions`, 22:15: commit `c36e938` adding `docs/sessions/brand/glass/v3/` and updating `brand-sheet.md`.
- Branch `sessions`, now: one commit adding `assets/parts-layered/` (about 1.5 MB) and
  `assets/source/owner-coconut-parts-layered.png`, and updating `assets/README.md`, `ideas/icon-animation.md` and
  this status. Nothing deleted or published.
- Branch `sessions`, 23:15: commit `78886f6` adding `assets/parts/` (about 0.7 MB), `assets/source/owner-coconut-parts.png`
  and `ideas/icon-animation.md`, and updating `assets/README.md` and this status. Nothing deleted or published.
- Branch `sessions`, 23:40: commit `9b0765d` adding `docs/sessions/brand/assets/` (about 6 MB) and updating the About
  pictures, `glass/v3/README.md`, `brand-sheet.md` and this status. Nothing deleted or published.
- Branch `sessions`, 23:10: commit `41ef59d` removing the outline (plain `cetox.ico`, re-rendered pictures), adding the
  About page banner mock-ups (`about-*.png`, `mockup/about.html`), and updating the README, brand sheet and this
  status. Nothing deleted or published.
- Branch `sessions`, 22:40: commit `d5b4535` making the tile outline one pixel wide at every size (owner: as thin as
  possible): new outlined tiles, `cetox.ico`, pictures, README, this status. Nothing deleted or published.
- Branch `sessions`, 22:30: commit `78a54b6` updating v3 to the tile outline (new `tile-light-outlined-*` files, new
  `cetox.ico`, re-rendered pictures, README) and this status. Nothing deleted or published.

## Needs the owner
- Nothing new. His answers of 2026-12-10 (v3) are recorded in `glass/v3/README.md`. The items below were the
  earlier questions, now answered: small icon: no outline (after two tries), larger image given, Dark = v1 blue-slate,
  glass = title bar and sidebar with solid content.

### Earlier questions (answered)
- **New (v2):** small app icon on light taskbars: A. light tile with a deeper-blue coconut at 16–48 px
  (recommended) · B. exactly as the owner's image (soft on light taskbars) · C. dark tile on light taskbars (always
  clear, breaks his rule, extra code). Also: a larger version of his image, if he has one.
1. **Dark mode colour:** (v2 uses a lighter, brighter blue, as the owner asked) A. Blue (recommended): keeps the navy and cyan, clearly lighter than now. · B. Neutral
   grey: closest to Windows, less brand colour. Same cost.
2. **How much glass:** A. Mica behind the window, see-through sidebar and title bar, solid content (recommended):
   readable on any wallpaper, cheap on battery. · B. See-through everywhere (Acrylic): most Mac-like, costs battery,
   text can fade on busy wallpapers.
3. **16 px icon:** A. A hand-simplified drawing for 16 and 24 px (recommended). · B. The same drawing scaled down
   (no work, blurry straw and umbrella).
4. **Original image:** can the owner add his original high-resolution coconut image (both tiles), so the final icons
   are sharp? Until then the mock-up icons are made from the 512 px cut-outs.

## Ideas for later
- Animated coconut (owner's idea): straw and umbrella move a little, with a glass-clink sound. Layered parts ready (`assets/parts-layered/`); see
  `ideas/icon-animation.md`. Needs his decision on where it plays and on sound when he wants it.

## Notes for other chats
- Dev team: final logo files and where each goes: `assets/README.md`.
- Project Lead: please record the owner's look and logo choices (`glass/v3/README.md`) as a decision replacing
  D-031's fill rule and D-037's colours and logo rules, and give the Dev team the build task.
- Project Lead: the owner's message settles Q33 (tiles, glass) and changes D-037 (tile rules) and D-031 (fills). The
  tile rules are firm (owner); the colours wait for questions 1–2.
- Dev team: Mica = `DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW)`, Windows 11 build 22621+;
  solid colours otherwise (Windows 10, transparency off, battery saver, inactive window). Solid fallback hex values are
  in `glass/mockup/app.html` (`--s-*` variables).
- Dev team (from earlier): the `HighContrast.xaml` header comment still calls the colours placeholders.

## Inbox items handled
- [x] 2026-12-10 1. Take over
- [x] 2026-12-10 2. Prepare Q33: which logo style (replaced by the owner's glass and tile request)
- [x] 2026-12-10 3. Brand sheet draft
- [x] 2026-12-10 4. Name check (report only)
- Owner's direct request 2026-12-10: glassy, light-feeling look and tile icons → `glass/glass-proposal.md`
- Owner's feedback 2026-12-10: his glassy coconut icons, lighter blues → `glass/v2/`
- Owner's answers 2026-12-10: small icon, larger image, v1 Dark, glass on sidebar only → `glass/v3/`

## Next
- After the owner's answers: final colour table in `brand-sheet.md` and a spec for the Dev team (colour keys for
  `Light.xaml`/`Dark.xaml`, tile files, .ico sizes).
- Final tile icons from the owner's original image.

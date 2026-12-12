# brand — status
Updated: 2026-12-12, 17:20 (Cairo) · Chat: Brand & Marketing, first chat (name, logo, colours, icons, texts; drafts only)

## State
All inbox entries (1–6) are done. `brand-sheet.md` now matches 0.5.0: the tagline, transparent coconuts inside the
app, the white tile outside, and the whole window as glass over Cetox's own background. Proposed: darker values for
two weak borders and bars (3 : 1). I found one honesty problem: the About page still says "Cetox only looks. It
changes nothing on this PC", which is no longer true since 0.5.0 cleans (with approval). A corrected line is under
"Notes for other chats".

## Done since last update
- Inbox 5: `brand-sheet.md` records (a) the tagline "Feeling C sick? Cetox.": About banner now; store page, website,
  installer or profile later; never in warnings or results; English only (the pun doesn't carry into Arabic, so it
  needs its own line when Arabic comes, D-046; one idea noted), (b) transparent coconuts in the sidebar, title bar and
  banner, tiles only outside the app, (c) the whole window as glass over Cetox's own background (D-042, D-043),
  replacing v3's "solid content".
- Inbox 6: measured and proposed darker values (sheet, Colours table and Contrast paragraph):
  Light secondary-button border `#2E1E5AAA` (1.3 : 1) → `#6683A9` (3.2 : 1); Light bar `#5BC2F2` → `#1F7AE0` (light
  end 1.6 : 1) → `#2784DC` → `#1659B0` (3.1 and 5.4 : 1, fade kept). Also found: Dark button border `#38FFFFFF`
  (1.8 : 1) → `#8EA3C4` (3.5 : 1). Dark bars are fine (3.5 : 1).
- Sheet also updated: colours from the 0.5.0 theme files, the smallest size of the transparent coconut (16 px, title
  bar), do/don't for the two coconuts, and voice examples now that Cetox removes files with approval.

## Evidence
- Contrast computed from the 0.5.0 values (`v0.5` branch, `Theme/Light.xaml`, `Dark.xaml`), compositing each
  see-through layer like the app does: background base and each of the three clouds → page glass → card glass, and
  the solid case. Script kept locally, not in the repository.
- Earlier work, all on this branch: Q33 comparison (replaced by the owner's glass choice), name check (no clash; web
  only, not a legal search), glass look v1–v3 (`glass/`), assets for the Dev team (`assets/`), animation idea
  (`ideas/icon-animation.md`).

## Changes on GitHub
- Branch `sessions` only, all commits end with [skip ci]. Today: `4d24fa9` (`brand-sheet.md`) and one commit with
  this status.
- Earlier (2026-12-10): `b0bb41f` first drafts · `2291c1c` glass proposal · `ceacb1e` v2 · `c36e938`, `78a54b6`,
  `d5b4535`, `41ef59d` v3 rounds · `9b0765d` assets · `78886f6`, `20c7e89` parts and idea note · `c61ec4b` layered parts.
- Nothing deleted on GitHub, nothing published, no other branch touched.

## Needs the owner
- **Darker border and bar values (inbox 6):** A. Take them in a later version (recommended): borders and bars become
  clearly visible for people with weaker eyesight, but secondary buttons get a drawn outline that's a little less
  airy. Cost: a few colour values for the Dev team. · B. Keep as now: nothing changes, but the border and the light
  end of the bars stay faint (1.3–1.8 : 1).

## Notes for other chats
- **Dev team / Project Lead: outdated text on the About page.** `Texts.LooksOnly` ("Cetox only looks. It changes
  nothing on this PC and sends nothing anywhere.") is still shown on the About page in 0.5.0
  (`AboutPage.xaml`, `LooksOnly`), but 0.5.0 removes files with the user's approval. Proposed text:
  **"Cetox changes nothing without your approval and sends nothing anywhere."** (matches the About sentence and the
  voice rules). `LooksOnlyNote` looks unused.
- Dev team: proposed colour values are in `brand-sheet.md` (Colours table, bold).
- Project Lead: the old slogan "Is your C sick?" (D-016) is replaced by the owner's tagline. D-016 may want a note.

## Inbox items handled
- [x] 2026-12-10 1. Take over
- [x] 2026-12-10 2. Prepare Q33: which logo style (answered by the owner's glass and tile choice)
- [x] 2026-12-10 3. Brand sheet draft
- [x] 2026-12-10 4. Name check (report only)
- [x] 2026-12-10 5. Record tagline, transparent sidebar coconut, whole-window glass in `brand-sheet.md`
- [x] 2026-12-12 6. Darker non-text values (Light border and bar) and the coconut rule in `brand-sheet.md`

## Ideas for later
- Animated coconut (owner's idea): straw and umbrella move a little, with a glass-clink sound. Layered parts ready
  (`assets/parts-layered/`); see `ideas/icon-animation.md`. Needs his decision on where it plays and on sound.

## Next
- Wait for new inbox entries. When Arabic starts: an Arabic tagline and a check of the coconut and banner in a
  right-to-left layout.

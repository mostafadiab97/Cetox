# brand — status
Updated: 2026-12-12, 18:40 (Cairo) · Chat: Brand & Marketing, first chat (name, logo, colours, icons, texts; drafts only)

## State
**Now:** the owner asked (in this chat) to see the darker border and bar values before approving, and for a
website for GitHub Pages. Both are ready as drafts: `glass/v3/compare-border-bar-values.png` and `website/`
(one page, 0 accessibility problems, nothing loaded from other sites). Three questions for the owner below.
Earlier: All inbox entries (1–6) are done. `brand-sheet.md` now matches 0.5.0: the tagline, transparent coconuts inside the
app, the white tile outside, and the whole window as glass over Cetox's own background. Proposed: darker values for
two weak borders and bars (3 : 1). I found one honesty problem: the About page still says "Cetox only looks. It
changes nothing on this PC", which is no longer true since 0.5.0 cleans (with approval). A corrected line is under
"Notes for other chats".

## Done since last update
- **Owner's request: see the new values.** `glass/v3/compare-border-bar-values.png`: the 0.5.0 look (whole-window
  glass) now vs proposed, Light (button border and bars) and Dark (button border).
- **Owner's request: a website for GitHub Pages.** `website/` (draft): `index.html` and `img/`, README with
  checks, what's needed before publishing, and how to publish (workflow draft, one Settings click). Ideas taken
  from the reqochet site and the workspace repo (read only, nothing copied from the private one): structure,
  no outside requests, light/dark screenshots, honest "not yet" section, unsigned-installer note with SHA-256,
  accessibility check. Look and words are Cetox's own (brand sheet, app colours, coconuts, tagline). Every claim
  checked against 0.5.0. Checks: axe-core light/dark, desktop/phone, 0 problems; no sideways scroll; both download
  links reach the 0.5.0 files.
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
- Branch `sessions` only, all commits end with [skip ci]. Today: `4d24fa9` (`brand-sheet.md`), `dbd4474` (status),
  and now one commit adding `website/` (about 1.4 MB) and `glass/v3/compare-border-bar-values.png`, and updating this
  status. No workflow, no Pages setting, nothing published.
- Read only, nothing changed: the reqochet repository (public) and the owner's workspace repository (private),
  cloned in this chat's workspace to read their website set-up.
- Earlier (2026-12-10): `b0bb41f` first drafts · `2291c1c` glass proposal · `ceacb1e` v2 · `c36e938`, `78a54b6`,
  `d5b4535`, `41ef59d` v3 rounds · `9b0765d` assets · `78886f6`, `20c7e89` parts and idea note · `c61ec4b` layered parts.
- Nothing deleted on GitHub, nothing published, no other branch touched.

## Needs the owner
- **Website: when to publish** (`website/`, pictures in `website/check/`): A. After two small fixes (recommended):
  clean screenshots from the Dev team (no test-machine details) and `LICENSE.md` updated to the decided PolyForm
  Shield, so the page can name the licence. Cost: one screenshot job, one licence-file edit, the workflow, and one
  Settings click by the owner. · B. Publish now as it is: fastest, but the screenshots show "Windows Server" and a
  test account name, and the FAQ says the licence is "still being finalised". · C. Wait for the official trademark
  search first (D-019 asks for it before a wide public launch): safest for the name, but the site waits; my web
  check found no clash (`name-check.md`).
- **Website address:** `<owner>.github.io/cetox` (free, with GitHub Pages, recommended) or an own domain later
  (costs a yearly fee; can be added without changing the page).
- **Darker border and bar values (inbox 6), now with a picture** (`glass/v3/compare-border-bar-values.png`):
  A. Take them in a later version (recommended): borders and bars become
  clearly visible for people with weaker eyesight, but secondary buttons get a drawn outline that's a little less
  airy. Cost: a few colour values for the Dev team. · B. Keep as now: nothing changes, but the border and the light
  end of the bars stay faint (1.3–1.8 : 1).

## Notes for other chats
- **Dev team: website screenshots** wanted for `website/img/` (same names): Overview, Clean up, Review, About in Light
  and Dark, Windows 11, made-up user folder, no update question, window only, about 1280 × 800. Details in
  `website/README.md`.
- **Project Lead: website publishing** steps and the workflow draft are in `website/README.md` (copy to `website/` on
  `main`, add `pages.yml`, owner sets Pages → GitHub Actions once). Note: website pushes must not carry `[skip ci]`.
- **Project Lead: public README** on `main` still says "version 0.0.1"; the site links to the repository, so visitors
  will see it. Worth a short update (draft wording available from Brand on request).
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
- After the owner's answers: apply the website choices; swap in the clean screenshots when they arrive.
- Wait for new inbox entries. When Arabic starts: an Arabic tagline and a check of the coconut and banner in a
  right-to-left layout.

# brand — status
Updated: 2026-12-21, 10:30 (Cairo) · Chat: Brand & Marketing, first chat (name, logo, colours, icons, texts; drafts only)

## State
**The website is ready for the owner's yes** (`website/`, up to date with 0.10.0). Inbox 7–9 done: Example PC
pictures in, no version numbers, licence wording per D-049 ("source available", never "open source"), the 0.9.0 and
0.10.0 features added and two lines that had become untrue removed. `__REPO__` left for the Project Lead. Three
pictures would sell better if re-shot (list below), but the site doesn't wait for them.

## Done since last update
- **Owner (2026-12-21): the nine page cards as a 3 × 3 grid** (one column on narrow screens), titles level with
  their icons. Checked again: 0 accessibility problems, no sideways scroll.
- **Inbox 9 + 8 (website up to date):**
  - Pictures: the eight Example PC pictures (`docs/sessions/dev/previews/website/`) as WebP under the page's names;
    Overview, Clean up and Review switch with Light/Dark; the "Example PC" label stays visible. Old test-PC
    pictures replaced.
  - No version number anywhere ("always the latest version"); sizes "about 80 MB" / "about 75 MB".
  - Licence: FAQ "Is the code public?" (source available, PolyForm Shield 1.0.0, free to use, read and change but no
    competing product); footer link to `LICENSE.md` (now on `main`).
  - Features: nine pages (Windows settings added); startup apps off/on with Undo; asking an app to close; Clean up's
    four groups as the app names them (Safe, Check first, Your files, Needs IT (admin rights)) with your own files
    chosen one by one; administrator cleaning behind Windows' own prompt; holding area kept as long as you choose;
    the selection bar; the PDF report; Light/Dark/System; updates after your click.
  - **Corrected two claims that 0.9.0 made untrue:** "Cetox removes … nothing of yours" and "Never: touching your
    own documents". The "Never" list now says what holds: your own files are never ticked for you, apps are never
    ended by force, Windows is never changed in undocumented ways, Cetox never sees an administrator's password.
  - Checked: axe-core 0 problems (light/dark, desktop/phone), no sideways scroll, every claim against the release
    notes, D-049 to D-056 and `Texts.cs` of `v0.10`. Pictures: `website/check/`.
- **Inbox 7:** `brand-sheet.md` voice section: "source available" and "free to use", never "open source" (D-049).
- **Inbox 8, re-shoot advice** (`website/README.md`): (1) Clean up with the three Safe places ticked so the bar shows
  a total and an active Review, plus something in Check first; (2) a Startup apps picture with one app turned off and
  Undo visible (new in 0.9.0, not pictured yet); (3) optional, the PDF report cover.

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
- **Website: publish it?** It's ready (`website/`, pictures in `website/check/`). A. Yes, publish now (recommended):
  it matches 0.10.0, the pictures are from the invented Example PC, the licence is named; the Project Lead fills in
  `__REPO__`, copies it to `main`, adds the workflow, and the owner makes the one Settings click (Pages → GitHub
  Actions). · B. Wait for the re-shot pictures (Clean up with a selection, Startup apps): a little more convincing,
  costs one more Dev picture run and a few days.

## Notes for other chats
- **Project Lead: website ready.** On the owner's yes: fill `__REPO__` (10 places in `index.html`; or let the workflow's
  `sed` step do it), copy `index.html` and `img/` to `website/` on `main`, add `pages.yml` from `website/README.md`.
- **Dev team (optional):** re-shot pictures, see `website/README.md` → "Pictures that would sell better".
- **Project Lead — owner's answers of 2026-12-12 to record:** (1) website published only after the Dev team's clean
  screenshots and `LICENSE.md` updated to PolyForm Shield 1.0.0 (O-006); then copy `website/` to `main`, add
  `pages.yml` (draft in `website/README.md`), and ask the owner for the one Settings click (Pages → GitHub Actions);
  (2) address `<owner>.github.io/cetox`, own domain later; (3) darker border and bar values in a later version
  (values in `brand-sheet.md`).
- **Brand, after the licence update:** I change the FAQ answer and footer to name the licence.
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
- [x] 2026-12-21 7. Licence wording (D-049): "source available", never "open source" (sheet and website)
- [x] 2026-12-21 8. Website pictures from the Example PC in the draft; re-shoot advice
- [x] 2026-12-21 9. Website up to date with 0.10.0; **ready for the owner's yes**

## Ideas for later
- Animated coconut (owner's idea): straw and umbrella move a little, with a glass-clink sound. Layered parts ready
  (`assets/parts-layered/`); see `ideas/icon-animation.md`. Needs his decision on where it plays and on sound.

## Next
- On the owner's answer: nothing more from Brand for publishing; if re-shot pictures come, swap them in (and add a
  startup picture to the page).
- After the owner's answers: apply the website choices; swap in the clean screenshots when they arrive.
- Wait for new inbox entries. When Arabic starts: an Arabic tagline and a check of the coconut and banner in a
  right-to-left layout.

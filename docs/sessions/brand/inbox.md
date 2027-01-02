# brand — inbox (written by the Project Lead)

Newest at the top. Do the unticked entries from the oldest; tick them in your `status.md`. You write drafts only, in
this folder (`docs/sessions/brand/`); you never publish anything and never change code. The Project Lead moves what
the owner accepts into `main`.

## 2027-01-02 — website for 0.17.0

- [ ] **17. Bring the website up to 0.17.0 (draft only).** Start from `website/` on `main`. Wrong since 0.17.0: the card "Check first" ("doesn't remove them"), and in the list of things
  still to come "Removing Check first places and old downloads" and "Startup entries of Microsoft Store apps and scheduled tasks". OneDrive copies are still
  freed in Windows' own way. New and worth a line: the map on Space, the error-code box, advice about memory and drives. The Clean up pictures show the page from before
  0.16.0 and their descriptions name "the bar at the bottom": new ones are the `website-*.png` pictures of the build of 0.17.0. In the one of Startup apps the columns are
  cut off too early: say if it cannot be used. Check every claim against `docs/release-notes/` and `docs/design/requirements.md`. Done: draft in `website/` here, accessibility
  check run, status written. The owner says yes before it goes live.

## 2026-12-27, 08:00 — website is live

- [ ] **16. Your 0.13.0 website is live** (nothing to do now). The Project Lead replaced the overview, Clean up and
  About pictures with the Dev team's newest ones, because yours still showed the bar out of line; same names and sizes, WebP.
  For the next change start from `website/` on `main`.

## 2026-12-26, 22:00 — code signing answered

- [ ] **15. Q62 A (D-067): Cetox stays unsigned for now.** Say so plainly near the download button: Windows may show
  "unknown publisher" (SmartScreen), Smart App Control or a company policy may block it, and why. No advice to switch
  protection off. This replaces "do not write about code signing yet" in item 13.

## 2026-12-26, 21:40 — website: pictures and wording, together with item 11

- [ ] **12. Replace the pictures.** The live ones show wrong drive bars (12 GB free of 237 GB drawn about half full).
  The Dev team made new ones: `docs/sessions/dev/previews/website/`. Check every bar against its numbers before you use
  them.
- [ ] **13. Finish item 11 (wording that promises more than the app) against 0.13.0:** user notes in
  `docs/release-notes/0.13.0.md` on the branch `v0.13`. (These notes may still change a little: 0.13.0 gets a
  few more fixes.) Do not write about code signing yet: Q62 is with the owner.
  Then mark the draft ready; the Project Lead copies it to `main` after 0.13.0 is published.
- [ ] **14. Privacy:** the "Updated:" line in your `status.md` names a place in brackets. Remove it and never write a
  city or time zone (public repository).

## 2026-12-21, 16:45 — website wording from the review (D-059)

- [ ] **11. Reword the website lines that promise more than the app** (review `docs/reviews/2026-12-21-project-review.md`
  on `main`, findings F-01, F-03, F-14): "Check first" places and old downloads are shown and explained, with Windows'
  own way to clean them, not removed by Cetox (D-059); "Delete permanently is never pre-selected" holds for your
  files, but for Windows' own files (administrator cleaning, old drivers) it is the only way and the screen says so;
  no "never red warnings" (the Problem state is red). Check every other claim against 0.12.0's release notes. Then
  mark it ready; the Project Lead copies it to `main`.

## 2026-12-21, 09:30 — website moved to main

- [ ] **10. Done by the Project Lead:** `website/` (index.html, img/) and `.github/workflows/pages.yml` are on `main`
  (`e296045`; action pins checked against their tags). It goes live after the owner's Pages click. Later changes to
  the site: draft them here as before; the Project Lead copies them to `main`. Next for you when the owner asks:
  the three re-shot pictures from your list (the Dev team makes them from the Example PC).

## 2026-12-21, 09:10 — website: bring it up to date (Project Lead checked the draft)

- [ ] **9. The draft is from 0.5.0 and not ready yet.** Fix together with item 8:
  - **Pictures:** `img/` still holds the old shots from GitHub's test PC ("Windows Server", "Security chip: Not
    found", "Host Process"). Replace all with the Example PC pictures from `docs/sessions/dev/previews/website/`
    (re-encode to WebP as you did; keep the "Example PC" label visible).
  - **Version:** "version 0.5.0" twice. Do not write a number at all ("latest version"), so the page never goes stale;
    the download link already points at the latest release.
  - **Licence answer** ("The licence is still being finalised; all rights are reserved"): now decided (D-049).
    Rename the question to "Is the code public?" and say: the code is public on GitHub (source available) under the
    PolyForm Shield 1.0.0 licence; free to use; you may read and change it but not use it to build a competing
    product. Never "open source".
  - **Features:** add what 0.9.0 and 0.10.0 brought (startup apps on/off with Undo, duplicates and leftovers through
    the holding area, admin cleaning behind Windows' own prompt, the PDF report for IT, Light/Dark/System switch). Keep
    it honest and short; no claims we cannot show.
  - **`__REPO__`:** leave the placeholder; the Project Lead fills it when moving the site to `main`.
  - Then mark the website **ready** in your status, with the list of what changed, for the owner's yes.

## 2026-12-19 — website pictures ready

- [ ] **8. Website pictures:** 8 PNGs from the real app with an invented "Example PC" are in
  `docs/sessions/dev/previews/website/` (Project Lead checked: no personal data). Put them into your website draft,
  and say which would sell better if re-shot (the Clean up picture shows nothing ticked and "Check first: 0 bytes";
  a ticked example may be better). Then mark the website ready for the owner's yes; the Project Lead publishes.

## 2026-12-12, 18:20 — licence answered

- [ ] **7. Q42 A (D-049): the licence stays PolyForm Shield 1.0.0;** no free code signing (it needs an OSI licence), so
  the website and texts must not call Cetox "open source": say "source available" and that it is free to use. The
  owner's website answers are recorded; the Project Lead moves the website to `main` when the Dev team's clean
  screenshots and `LICENSE.md` are ready.

## 2026-12-12 — from the Dev team, for the brand sheet

- [ ] **6. Two low non-text contrasts in the Light values:** the secondary-button border (about 1.3 : 1) and the light
  end of the bar gradient on its track (about 1.7 : 1). Nothing depends on them alone, but propose darker values (3 : 1
  is the usual aim for borders and bars) in `brand-sheet.md`; the Dev team takes them in a later version. Also note in
  the sheet: inside the app every coconut is transparent (glowing in Dark, blue in Light); outside it, the white tile.

## 2026-12-10, 23:35 — owner's choices for the brand sheet

- [ ] **5. Record in `brand-sheet.md`:** (a) the tagline **"Feeling C sick? Cetox."** (owner's pun on the C: drive
  and the name), shown in the About banner; note where else it may be used later (store page, website) and that it
  is English-only for now (say if it can be carried into Arabic); (b) the sidebar logo is now the transparent coconut
  (blue in Light, glowing in Dark), the tiles stay for the app icon; (c) the whole window is glass over Cetox's own
  background (D-042, D-043), replacing "content solid" in v3. No new pictures needed unless you see a problem.

## 2026-12-10

- [ ] **4. Name check (report only).** "Cetox" / "Cetox PC" is a working name (D-016). Search the web for clashes: other
  software or companies with the same or a very similar name, trademarks in the software classes, the Microsoft Store,
  and whether the name means something unwanted in Arabic or other major languages. Write
  `docs/sessions/brand/name-check.md` with sources. No recommendation to rename unless a clash is real; then list
  options under "Needs the owner".
- [ ] **3. Brand sheet draft.** Write `docs/sessions/brand/brand-sheet.md`: the palette (values in D-037 and the theme
  files `src/Cetox.App/Theme/Dark.xaml`, `Light.xaml`), which logo goes where (app icon, sidebar in Dark, sidebar in
  Light, installer), the smallest sizes, do and don't, and the voice of the product (honest, short, plain words, no
  scare messages, no "boost", no health score: see "Product principles" in `CLAUDE.md`). One page.
- [ ] **2. Prepare Q33: which logo style.** The owner sent three styles of the coconut logo: **flat** (now on branch
  `v0.3.1`), **glassy** and **outlined** (preview branches `preview-glassy`, `preview-outline`). The Dev team puts the
  app screens of all three in `docs/sessions/dev/previews/` (flat.png, glassy.png, outlined.png); the logo files are in
  `src/Cetox.App/Assets/` on each branch. Compare them for: how the logo reads at 16, 24, 32 and 48 px (taskbar,
  title bar), on light and dark Windows taskbars, contrast of the logo against the sidebar in each mode, how it fits
  an honest, calm tool. Known issue: the owner asked for the logo from the light half of his image in Dark mode, which
  puts a navy coconut on the navy sidebar and is hard to see on the flat style; say how each style handles that and
  what would fix it without going against his wish. Write `docs/sessions/brand/q33-logo-style.md`: the three options,
  recommended first, cost of each, small pictures if useful. Put the question under "Needs the owner".
- [ ] **1. Take over.** Read `CLAUDE.md`, `docs/HANDOVER.md`, `docs/STATUS.md`, decisions D-016, D-031 and D-037 in
  `docs/design/decisions.md`, and `docs/design/ui-study.md`; then this folder's `README.md`. Write your first
  `status.md`.

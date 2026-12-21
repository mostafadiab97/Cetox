# Cetox PC website (Brand & Marketing; first draft 2026-12-12, brought up to 0.10.0 on 2026-12-21)

The product website, meant for GitHub Pages: `https://<owner>.github.io/cetox/` (the owner's GitHub account name in front).
**Ready for the owner's yes (2026-12-21); not published.**
Publishing is the owner's decision; the Project Lead and the Dev team move it (Brand never publishes).

## What it is

- One page, `index.html`, plus `img/`. Plain HTML and CSS with one small script for the colour-mode switch; it also
  works without the script.
- **Nothing is loaded from other sites:** no web fonts (Windows' own Segoe UI, or the visitor's system font), no
  analytics, no cookies. The only links out go to the GitHub repository and its releases.
- **Cetox's own look, not reqochet's:** the app's sky-blue and blue-slate colours and its glass over soft clouds
  (`../brand-sheet.md`), the coconuts (blue in Light, glowing in Dark), the app's outline icons, and the tagline as the
  headline. Follows the visitor's light/dark setting, with System · Light · Dark at the top, like the app.
- Sections: tagline and download · three promises (looks first, says it plainly, asks before it touches) · the nine
  pages with a screenshot · how cleaning works (four groups, 4 steps, the three ways) · what it never does and what it doesn't do
  yet · privacy · download (installer, portable, unsigned note with SHA-256) · questions · footer.
- Every claim was checked against the released app (release notes, `Texts.cs`, decisions, product principles), e.g. the
  two cases where the app goes online (update check: GitHub; internet check: Microsoft's test page, only on a click).

## Ideas taken from the reqochet and workspace sites (structure, not look)

A `website/` folder published by a GitHub Actions workflow; no outside requests; screenshots that switch with the
colour mode; an honest "not yet" section; plain instructions for an unsigned installer with SHA-256; a "questions
people ask first" list; an accessibility check in light and dark at phone and desktop width.

## Checks (2026-12-12)

- axe-core (WCAG 2.1 A and AA), light and dark, desktop (1280 px) and phone (390 px): **0 problems**. The first
  run found one: the small "Safe" label in Dark (3.85 : 1), now drawn as an outline label.
- No sideways scrolling on a phone. Links: both download links lead to the 0.5.0 files (checked with the real
  repository name).
- **Links say `__REPO__`:** no account name is stored in the repository (privacy rule). The workflow replaces it
  with the repository name when it publishes; in a local preview the GitHub links don't work.
- Pictures of the result (updated 2026-12-21): `check/light-desktop.webp`, `check/dark-desktop.webp`, `check/light-phone.webp`,
  `check/dark-phone.webp`.

## Up to date with 0.10.0 (2026-12-21, inbox 7–9)

- **Pictures:** all eight from the real app on the invented Example PC (`docs/sessions/dev/previews/website/`, D-055),
  as WebP, 1280 × 800, with the "Example PC" label. Overview, Clean up and Review in Light and Dark follow the
  visitor's mode; About pictures are kept in `img/` for later use. No test-machine pictures are left.
- **No version number anywhere** ("always the latest version"); sizes as "about 80 MB" and "about 75 MB".
- **Licence (D-049):** "Is the code public?": source available on GitHub under PolyForm Shield 1.0.0, free to use,
  read and change it but don't build a competing product. Never "open source". Footer links to `LICENSE.md`.
- **0.9.0 and 0.10.0 features:** nine pages (Windows settings added), startup apps off/on with Undo, asking an app to
  close (never by force), the four groups in Clean up (Safe, Check first, Your files, Needs IT) with your own files
  chosen one by one, administrator cleaning behind Windows' own prompt (Cetox never sees the password), the holding
  area kept as long as you choose, the selection bar, the PDF report, Light/Dark/System. "Never" and "Not yet" lists
  rewritten (the old "never touches your documents" was no longer true since 0.9.0).
- **`__REPO__`** left in the links (10 places) for the Project Lead to fill in.
- Checked: axe-core light/dark, desktop/phone: 0 problems; no sideways scroll; every claim against the 0.9.0/0.10.0
  release notes, decisions D-049 to D-056 and `Texts.cs` of `v0.10`; network wording unchanged (still only the
  update check and the button-press internet check).

## Pictures that would sell better if re-shot (inbox 8)

1. **Clean up with a selection** (most useful): the three Safe places ticked, so the bar at the bottom shows the
   total and an active **Review** button (the 0.10.0 selection bar). Today's picture shows nothing ticked and a
   greyed Review, which reads as "nothing happens". Also give the Example PC a little in **Check first** (for example
   an offline-music cache), so all four totals have a number instead of "0 bytes".
2. **Startup apps** (new in 0.9.0, not pictured at all): a few apps, one turned off with the **Undo** button
   visible. This is the feature people ask for most in a PC tool.
3. Optional: the **PDF report** cover, for the Report card.
If re-shot under the same names, the page needs no change; a startup picture needs one small addition (Brand).

## Owner's choices (2026-12-12), still valid

- Publish only when ready (now: screenshots and licence done). Address: the free GitHub Pages address, own domain
  later.

## How to publish (Project Lead / Dev team; owner once in Settings)

1. Copy this folder's `index.html` and `img/` to `website/` on `main` (not `README.md` or `check/`).
2. Add `.github/workflows/pages.yml` (below, the same pinned actions as reqochet's):

```yaml
# The product website (website/) on GitHub Pages. Needs Settings → Pages → Source: "GitHub Actions" once.
name: Website
on:
  push:
    branches: [main]
    paths: ['website/**', '.github/workflows/pages.yml']
  workflow_dispatch:
permissions:
  contents: read
concurrency:
  group: pages
  cancel-in-progress: false
jobs:
  deploy:
    runs-on: ubuntu-latest
    permissions:
      pages: write
      id-token: write
    environment:
      name: github-pages
      url: ${{ steps.deployment.outputs.page_url }}
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7
        with:
          persist-credentials: false
      # links in the page say __REPO__, so no account name is stored in the repository (privacy rule P-002)
      - run: sed -i "s#__REPO__#${GITHUB_REPOSITORY}#g" website/index.html
      - uses: actions/configure-pages@45bfe0192ca1faeb007ade9deae92b16b8254a0d # v6.0.0
      - uses: actions/upload-pages-artifact@fc324d3547104276b827a68afc52ff2a11cc49c9 # v5.0.0
        with:
          path: website
      - id: deployment
        uses: actions/deploy-pages@368f82528645a54fb793d4d04e342629a3f51346 # v5.0.1
```

3. The owner, once: repository **Settings → Pages → Source: GitHub Actions**. The `github-pages` environment is
   separate from the `release` environment (D-048), so publishing the site doesn't need the release approval.
4. A push of `website/` to `main` then publishes the site within a minute or two.

Workflow-only change on `main`: no app code. **Website pushes must not carry `[skip ci]`:** GitHub then skips every
workflow for that push, the Pages one too. If the Windows build workflow should not run for website-only pushes,
give it `paths-ignore: ['website/**']` instead (Dev team's choice).

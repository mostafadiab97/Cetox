# Cetox PC website (draft, Brand & Marketing, 2026-12-12)

The product website, meant for GitHub Pages: `https://<owner>.github.io/cetox/` (the owner's GitHub account name in front). **Draft: not published.**
Publishing is the owner's decision; the Project Lead and the Dev team move it (Brand never publishes).

## What it is

- One page, `index.html`, plus `img/`. Plain HTML and CSS with one small script for the colour-mode switch; it also
  works without the script.
- **Nothing is loaded from other sites:** no web fonts (Windows' own Segoe UI, or the visitor's system font), no
  analytics, no cookies. The only links out go to the GitHub repository and its releases.
- **Cetox's own look, not reqochet's:** the app's sky-blue and blue-slate colours and its glass over soft clouds
  (`../brand-sheet.md`), the coconuts (blue in Light, glowing in Dark), the app's outline icons, and the tagline as the
  headline. Follows the visitor's light/dark setting, with System · Light · Dark at the top, like the app.
- Sections: tagline and download · three promises (looks first, says it plainly, asks before it touches) · the eight
  pages with a screenshot · how cleaning works (4 steps, the three ways) · what it never does and what it doesn't do
  yet · privacy · download (installer, portable, unsigned note with SHA-256) · questions · footer.
- Every claim was checked against 0.5.0 (release notes, `Texts.cs`, decisions, product principles), for example the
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
- Pictures of the result: `check/light-desktop.webp`, `check/dark-desktop.webp`, `check/light-phone.webp`,
  `check/dark-phone.webp`.

## Owner's choices (2026-12-12)

- **When:** publish after the two fixes below (clean screenshots, licence file), not before.
- **Address:** the free GitHub Pages address, `https://<owner>.github.io/cetox/`. An own domain may come later; it
  can be added without changing the page.

## Before publishing

1. **Clean screenshots (Dev team).** The screenshots are real 0.5.0 screens from the test machine (CI). They show
   "Windows Server", a test account name in file paths, and "0.4.0" in two title bars, so I cropped the title bar and
   left out the Review and Result screens. Wanted: Overview, Clean up, Review and About in Light and Dark, on Windows
   11, with a made-up user folder and without the update question, at 1280 × 800 (window only). They replace
   `img/*.webp` under the same names; the page needs no other change.
2. **Licence wording.** The licence is decided (PolyForm Shield 1.0.0, O-006), but `LICENSE.md` on `main` still says
   "all rights reserved", so the page says the licence "is still being finalised". Once `LICENSE.md` is updated, the
   FAQ answer and footer should name the licence.
3. **Per release:** update "version 0.5.0" (3 places) and the two file sizes. The download links always point to
   the newest release, so they don't change.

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

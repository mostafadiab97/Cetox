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

## Up to date with 0.13.0 (2026-12-26, inbox 11, 12, 13, 15)

**Publish only after 0.13.0 is out:** the page describes 0.13.0 (for example "Copy note for IT" without a password).

- **Pictures:** Overview, Clean up, Review, About replaced, Startup apps added, all in Light and Dark. Bars measured in
  pixels, same in both modes: memory 56.5 % (should be 56.2), C: 95.0 % (94.9), D: 57.0 to 57.2 % (57.0). The other pictures
  have no bars. The report cover isn't used: a mostly white page with a version number on it. The About pictures
  are in `img/` but not on the page (they show a version number).
- **Wording, by review finding:**
  - F-01: "Check first" places, old downloads and the Recycle Bin are "shown", not "removed"; also under "Not yet".
  - F-03: "Delete permanently" is never pre-selected *for your own files*; for Windows' own files and old drivers it's the only way.
  - F-14: "red warnings" is gone from the "Never" list (the Problem state is red).
  - Found while checking: leftovers in Program Files need an administrator signed in, a password isn't enough; only apps
    with a window can be asked to close; a copied folder goes with one tick, so "you choose each file" is gone.
- **Signing (D-067):** a note under the download buttons, linked from the top of the page and the questions: SmartScreen,
  Smart App Control, company policy, why, and the SHA-256 check. Nobody is told to switch a protection off. Source for
  "no exception for a single app": Microsoft's Smart App Control FAQ.
- `__REPO__` is still in 10 places.
- Checked: axe-core light/dark, desktop/phone: 0 problems; no sideways scroll; claims against `v0.13` (release notes,
  `Texts.cs`, `CleanupWays.cs`, `CleanupCatalog.cs`, `AdminCatalog.cs`). If 0.13.0's last fixes change a text, check again.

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

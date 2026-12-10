# Cetox PC brand assets for the Dev team (Brand & Marketing, 2026-12-10)

Final logo files, approved by the owner. Copy them into `src/Cetox.App/Assets/` in a version branch. They replace
`cetox.ico`, `logo-dark-coconut.png` and `logo-light-coconut.png`. Design and colours: `../glass/v3/README.md`.

## Which file goes where

| Place | File | Notes |
| --- | --- | --- |
| App icon: exe, window, taskbar, Start, desktop shortcut, installer (`ApplicationIcon`, Velopack icon) | `tiles/cetox.ico` | light tile, frames 16, 20, 24, 32, 40, 48, 64, 256 px |
| Sidebar logo, **Dark** mode (36 px box) | `tiles/tile-light-256.png` | light tile |
| Sidebar logo, **Light** mode (36 px box) | `tiles/tile-dark-256.png` | dark tile |
| About banner, **Dark** mode (about 190 px) | `coconut/coconut-glow-512.png` | glowing coconut, no tile; the glow is part of the picture |
| About banner, **Light** mode (about 190 px) | `coconut/coconut-blue-512.png` | deeper blue coconut, no tile |

Rule (owner): the coconut on the screen always contrasts with what is behind it. Dark backgrounds get the light tile
or the glowing coconut. Light backgrounds get the dark tile or the blue coconut. The app icon is always the light tile.

## The files

- `coconut/coconut-glow*.png`, `coconut/coconut-blue*.png`: the owner's coconuts with a transparent background. The
  full size is 590 × 590 px; 512, 256, 128 and 64 px copies are included. Both share **the same frame**: the coconut
  sits at the same place and scale in both, so switching modes doesn't make it jump. The extra space in the frame
  is for the glow.
- `tiles/tile-light-*.png`, `tiles/tile-dark-*.png`: rounded-square tiles at 16–1024 px (transparent corners).
- `tiles/cetox.ico`: the app icon.
- `parts-layered/` (**use this one for an animation**): the owner's layered pieces: coconut back half, straw,
  umbrella, coconut front half (glow and blue). Draw back, then straw and umbrella, then front, and they sit
  *inside* the coconut. `assembly-glow.json` / `assembly-blue.json` give each piece's exact position;
  `coconut-front-*-fitted.png` is the front half already sized and edge-softened to fit; `assembled-*.png` shows
  the result.
- `parts/`: first set of pieces (one-piece coconut); kept, superseded by `parts-layered/`. Earlier text:
  the logo as separate pieces (coconut, straw and umbrella; glow and blue styles) for a possible animation
  later. `parts/layout.json` gives each piece's place in the original picture. Not used in the app yet; see
  `../ideas/icon-animation.md`.
- `source/`: the owner's original images (also `owner-coconut-parts.png`, the pieces picture) (`owner-coconuts-transparent.png`, 1408 × 704 with both coconuts;
  `owner-coconut-tiles.png`, both tiles). Use these if a size is ever missing. They're saved without the AI tool's
  embedded content-credential metadata; the pixels are unchanged.

## Notes

- In WPF, show the PNGs with `RenderOptions.BitmapScalingMode="HighQuality"` so the 512 px pictures scale smoothly
  to 190 px (technical suggestion; the Dev team decides).
- High-contrast mode: use the light tile on a dark contrast theme and the dark tile on a light one (same idea as
  the rule above).
- No personal data in any of these files. The pictures were checked by eye, and the folder passed the privacy check.

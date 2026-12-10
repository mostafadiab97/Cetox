# Glass look, version 3 (Brand & Marketing, 2026-12-10)

## Owner's answers (2026-12-10)

1. **Small app icon:** after trying an outline (first on the coconut, then a 1 px line around the tile), the owner
   decided: **no outline**. The new coconut colour shows well enough on light backgrounds. The light tile is exactly
   his image, at every size.
2. **Larger source image:** given (`icons/owner-coconut-source.jpg`, 1408 × 704: left = dark tile, right = light tile).
3. **Dark mode:** the blue-slate of version 1 (`../app-glass-dark.png`), not the brighter blue of version 2.
   **Glass:** behind the window and on the sidebar; content solid.

Light mode keeps version 2's sky-blue glass. Version 3 is the proposal for the Project Lead to record and the Dev
team to build. Versions 1 and 2 stay in the folders above for the record.

## Files

| File | Shows |
| --- | --- |
| `app-glass-light.png`, `app-glass-dark.png` | the final look: glass title bar and sidebar over Mica, solid content and cards |
| `app-solid-light.png`, `app-solid-dark.png` | the same with no transparency (Windows 10, transparency off, battery saver, inactive window) |
| `icons-tiles.png` | the two tiles, where each goes, the app icon at 16–48 px on light and dark taskbars, real sizes |
| `icons/tile-light-*.png`, `icons/tile-dark-*.png` | tiles at 16–1024 px from the owner's new image |
| `icons/cetox.ico` | **app and installer icon:** light tile, no outline, 16–256 px |
| `icons/tile-light-outlined-*.png`, `icons/tile-light-small-*.png` | superseded outline tries (tile outline, coconut outline); kept for the record |
| `about-glass-light.png`, `about-glass-dark.png` (+ `about-solid-*`) | **About page with the brand banner** (owner, 2026-12-10) |
| `icons/cetox-dark-tile.ico` | dark tile, in case it's ever needed as a file icon (not used by the rules) |
| `mockup/` | HTML source (`app.html?mode=light`, `?mode=dark`, add `&solid=1`) |

## Icon rules (owner, final)

| Place | Tile |
| --- | --- |
| Desktop shortcut, taskbar, Start, title bar, installer | light tile (`cetox.ico`) |
| Sidebar logo, app in Dark mode | light tile (`tile-light-256.png`, shown at 36 px) |
| About banner, app in Dark mode | glowing coconut, **no tile** (`coconut-glow-512.png`, about 190 px) |
| About banner, app in Light mode | blue coconut, **no tile** (`coconut-blue-512.png`, about 190 px) |
| Sidebar logo, app in Light mode | dark tile (`tile-dark-256.png`, shown at 36 px) |

**Light tile on a light taskbar:** about 11–12 % of the icon reaches 3 : 1 (on a dark taskbar about 99 %). It reads
by its blue coconut. Microsoft asks for half; the owner accepted this for the look (2026-12-10).

## About page banner (owner, 2026-12-10: "show the coconut and the name")

The top of the About page is a large banner: the owner's coconut without a tile (about 190 px; the owner sent
transparent PNGs, 2026-12-10), "Cetox PC" in 46 px bold, the
product sentence ("An honest PC health tool: …", the app's own text) and a small version pill. Below it: the
Updates card (status, "Check for updates", the start-up check switch) and the "Cetox only looks" line.

| | Light | Dark |
| --- | --- | --- |
| Coconut | blue coconut, soft shadow | glowing coconut (glow is in the picture) |
| Banner background | `#F3F9FF` → `#DCEEFF` → `#CBE6FB` (diagonal), soft blue glow behind the tile | `#2F4A78` → `#2A426E` → `#22395F`, soft cyan glow |
| Name / sentence | `#0E2747` / `#34506F` | `#F3F8FC` / `#DCE6F2` |
| Version pill | text `#0F4F9E` on `rgba(30,130,230,.11)` | text `#E6FAFF` on `rgba(76,203,234,.18)` |

Readability on the banner, measured next to the text: lowest 5.4 : 1 (Light) and 4.9 : 1 (Dark). All pass 4.5 : 1. The banner uses a soft gradient and glow. It's the one decorative place in the app.

## Colours (final proposal)

| | Light | Dark (blue-slate) |
| --- | --- | --- |
| Window background | Mica (Windows 11 22H2+), else solid sidebar colour | same |
| Title bar and sidebar (glass) | `rgba(232,244,255,.42)` over Mica · solid `#EAF3FC` | `rgba(52,68,108,.50)` over Mica · solid `#25345A` |
| Content (solid) | `#F4F9FE` | `#213A5E` |
| Cards (solid) | `#FFFFFF`, line `#E1ECF7`, soft blue shadow | `#2E4573`, line `#3D5584` |
| Text / second text / labels | `#0E2747` / `#46607F` / `#36506F` | `#F3F8FC` / `#C3CFE0` / `#CBD6E6` |
| Accent button | `#1A6BC9`, white text | `#4CCBEA`, text `#0C142B` |
| Selected menu item | `rgba(30,130,230,.11)`, text `#0F4F9E`, accent bar at the left | `rgba(76,203,234,.18)`, text `#A8ECFA` |
| Bars (fill on track) | `#5BC2F2` → `#1F7AE0` on `rgba(30,110,210,.13)` | `#5CCFEA` on `rgba(255,255,255,.14)` |
| "Worth a look" | `#A84B05` | `#F7BA5E` |
| Fine / Problem | unchanged from 0.3.1 | unchanged from 0.3.1 |

**Readability (measured on the rendered pictures, many points per area):** lowest text contrast 5.4 : 1 (Light,
glass), 5.7 : 1 (Light, solid), 5.1 : 1 (Dark, glass), 5.5 : 1 (Dark, solid); button text 5.3 : 1 and 9.6 : 1.
All pass 4.5 : 1. With solid content, text never sits on the wallpaper. Only the sidebar does, and its glass is
thick enough even on a bright wallpaper (checked in v2).

## For the Project Lead and the Dev team

- **Ready-to-use files and a which-file-where table: `../../assets/README.md`.**

- New decision needed (replaces D-031's "solid flat fills, no gradients, no glow" and D-037's colours and logo
  rules): glass title bar and sidebar over Mica, solid content, the colours above, tile logos by the rules above.
- Mica: `DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW)`, Windows 11 build 22621+. Solid
  colours everywhere else. Documented API, no library needed. Details and sources: `../glass-proposal.md`.
- High-contrast mode keeps Windows' own colours. The sidebar logo there should be the light tile on a dark theme
  and the dark tile on a light theme (inference: same idea as the owner's rule).
- The `.ico` is mock-up quality but made from the owner's full-size image, so it can be used as is or refined.

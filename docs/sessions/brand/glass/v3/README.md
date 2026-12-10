# Glass look, version 3 (Brand & Marketing, 2026-12-10)

## Owner's answers (2026-12-10)

1. **Small app icon:** A, with a thin dark outline **around the tile** (owner's correction: the outline is for the
   tile, not the coconut). Done: the light tile has a dark outline (#1C3660) **one pixel wide at every size** (owner: as thin as possible); the coconut is
   exactly as in his image.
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
| `icons/tile-light-outlined-*.png` | **the light tile in use:** with a thin dark tile outline, 16–1024 px |
| `icons/cetox.ico` | **app and installer icon:** outlined light tile, 16–256 px |
| `icons/tile-light-small-*.png` | superseded (first try: coconut outlined instead of the tile); kept for the record |
| `icons/cetox-dark-tile.ico` | dark tile, in case it's ever needed as a file icon (not used by the rules) |
| `mockup/` | HTML source (`app.html?mode=light`, `?mode=dark`, add `&solid=1`) |

## Icon rules (owner, final)

| Place | Tile |
| --- | --- |
| Desktop shortcut, taskbar, Start, title bar, installer | outlined light tile (`cetox.ico`) |
| Sidebar logo, app in Dark mode | outlined light tile (`tile-light-outlined-256.png`, shown at 36 px) |
| Sidebar logo, app in Light mode | dark tile (`tile-dark-256.png`, shown at 36 px) |

**Outlined light tile, measured:** the outline gives the tile a clear edge on light taskbars and wallpapers, so its
shape always shows. Share of the icon reaching 3 : 1 on a light taskbar: 34 % (16 px), 26 % (24), 22 % (32), 21 % (48)
(without the outline 11–12 %); on a dark taskbar 79–92 %. That's below Microsoft's "half on both" on light taskbars,
because the coconut stays light as the owner drew it. A slightly darker coconut at small sizes would add about
20 points, if ever wanted.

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

- New decision needed (replaces D-031's "solid flat fills, no gradients, no glow" and D-037's colours and logo
  rules): glass title bar and sidebar over Mica, solid content, the colours above, tile logos by the rules above.
- Mica: `DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW)`, Windows 11 build 22621+. Solid
  colours everywhere else. Documented API, no library needed. Details and sources: `../glass-proposal.md`.
- High-contrast mode keeps Windows' own colours. The sidebar logo there should be the light tile on a dark theme
  and the dark tile on a light theme (inference: same idea as the owner's rule).
- The `.ico` is mock-up quality but made from the owner's full-size image, so it can be used as is or refined.

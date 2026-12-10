# Glass look, version 2 (Brand & Marketing, 2026-12-10)

**Owner's feedback on version 1:** "exactly what I wanted". He asked to use his glassy coconut image for the icons,
to try lighter blues so it looks more glassy, and said `app-glass-light` and `app-glass-dark` matter most.
Version 1 stays in the folder above for the record. The research and build notes in `../glass-proposal.md` still apply.

## Files

| File | Shows |
| --- | --- |
| `app-glass-light.png` | Light mode: sky-blue frosted glass, dark-tile logo |
| `app-glass-dark.png` | Dark mode: lighter, brighter blue glass, light-tile logo |
| `app-solid-light.png`, `app-solid-dark.png` | the same without transparency (Windows 10, transparency off, battery saver, inactive window) |
| `icons-tiles.png` | the two tiles from the owner's image, where each goes, sizes on light and dark taskbars |
| `icon-small-deeper.png` | top: the light tile at 16/24/32/48 px; bottom: the same with a deeper blue coconut for small sizes |
| `icons/` | tiles at 16–1024 px, two `.ico` files, the deeper small versions, and the owner's source image |
| `mockup/` | the HTML (open `app.html?mode=light`, `?mode=dark`, add `&solid=1` for the solid version) |

## Tiles (owner's image)

Top half of his image = **dark tile** (navy, glowing glass coconut); bottom half = **light tile** (pale, light-blue
glass coconut). Each is cut square around the coconut, rounded, and given a thin glass rim. Rules as before:
desktop, taskbar, Start, title bar and installer = light tile; sidebar = light tile in Dark mode, dark tile in Light mode.
His image is about 400 × 320 px per half, so the 1024 px tile is enlarged and slightly soft. The 16–256 px sizes
are sharp enough.

## Colours

| | Light | Dark |
| --- | --- | --- |
| Sidebar (glass over Mica) | white-blue `rgba(232,244,255,.42)` | blue `rgba(46,82,150,.56)` |
| Content | `rgba(246,251,255,.74)` | `rgba(38,68,124,.68)` |
| Cards | white `rgba(255,255,255,.64)`, white rim, soft blue shadow | `rgba(255,255,255,.09)`, light-blue rim |
| Text / second text | `#0E2747` / `#46607F` | `#F7FBFF` / `#D6E3F3` |
| Accent (buttons) | `#1A6BC9`, white text | `#7FDBF5`, navy text `#0B1E3A` |
| Selected menu item | `rgba(30,130,230,.11)`, text `#0F4F9E` | `rgba(255,255,255,.13)`, white text |
| Bars | `#5BC2F2` → `#1F7AE0` | `#B3EEFB` → `#6FD3F2` |
| "Worth a look" | `#A84B05` | `#FFDDA6` |
| Solid fallback: sidebar / content / card | `#EAF3FC` / `#F4F9FE` / `#FFFFFF` | `#31508A` / `#2B4677` / `#34528B` |

Bars now have a light-to-deeper blue fade, which D-031 ("no gradients") ruled out. That's part of the new glass
decision.

## Readability (measured on the rendered pictures, many points per area)

| | Lowest text contrast | Button text |
| --- | --- | --- |
| Light, glass | 5.4 : 1 | 5.3 : 1 |
| Light, solid | 5.7 : 1 | 5.3 : 1 |
| Dark, glass | 4.7 : 1 | 10.6 : 1 |
| Dark, solid | 5.7 : 1 | 10.6 : 1 |

All pass the 4.5 : 1 minimum. Lighter glass lets more of the wallpaper through, and on the first try three spots
failed: the selected menu item, the grey second text and the amber "worth a look" over a bright wallpaper patch.
I fixed them with a slightly thicker sidebar and content glass and lighter text colours.
**Lesson for the Dev team:** the glass layers need these minimum thicknesses, and the app must be tested on a
very bright wallpaper.

## Finding: the light-tile icon on a light taskbar

On a dark taskbar the light tile stands out fully (100 % of the icon reaches 3 : 1). On a light taskbar (Windows
light theme), almost none of it does (0 %; 3–5 % with the deeper small version). The reason is a pale tile with a
light-blue coconut on a pale bar. Microsoft's guidance is that at least half of an icon should reach 3 : 1 on both.
It still reads by its shape (see `icons-tiles.png`), just softly.

## Needs the owner

1. **Small app icon on light taskbars:** A. Keep the light tile, use the deeper-blue coconut for 16–48 px
   (`icon-small-deeper.png`) (recommended): it follows your rule and is clearly better, but still softer than
   Microsoft's guidance on light taskbars. · B. Keep it exactly as your image: no work, soft on light taskbars.
   · C. Let the Dev team switch to the dark tile when Windows uses a light taskbar: always clear, but it breaks your
   "always the light tile" rule and needs extra code.
2. **A larger source image:** your image is about 400 px per tile. If you have a bigger version (1024 px or more),
   the final icons will be sharper.
3. Still open from version 1: dark-mode colour (now the lighter blue, unless you prefer grey) and how much glass
   (recommended: glass behind the window and on the sidebar, solid content).

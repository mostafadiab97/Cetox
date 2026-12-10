# Glass look and tile icons: proposal (Brand & Marketing, 2026-12-10)

**What the owner asked (2026-12-10):** the interface should feel light in both modes (the current colours are too
dark); a glassy look like macOS, with a matching dark mode. The coconut is never a cut-out: it always sits on a tile.
The app in Dark mode shows the light-tile logo, the app in Light mode shows the dark-tile logo, and the desktop icon is
always the light tile.

This draft shows how that can look and how it can be built on Windows. It is a mock-up, not app code: drawn in HTML
(`mockup/app.html`, `mockup/icons.html`) with Inter standing in for Windows' Segoe UI. All figures in it are made up.

## Pictures

| File | Shows |
| --- | --- |
| `app-glass-light.png` | Light mode, glass: pale frosted sidebar, near-white content, white cards, dark-tile logo |
| `app-glass-dark.png` | Dark mode, glass: blue-slate instead of near-black navy, cyan accent, light-tile logo |
| `app-glass-graphite.png` | Dark mode alternative: neutral grey (like Windows' own dark mode) |
| `app-solid-*.png` | the same three without transparency: what Windows 10 shows, and Windows 11 with transparency off, in battery saver or when the window is not active |
| `before-after.png` | today's 0.3.1 (flat) next to the proposal, both modes (the 0.3.1 screenshots are at 150 % zoom, the mock-up at 100 %) |
| `icons-tiles.png` | the two tiles, where each goes, the app icon at 16–48 px on light and dark taskbars, desktop and sidebar at real size |
| `icons/` | tile images at 16–1024 px and two `.ico` files (mock-up quality, made from the current 512 px cut-outs) |

## Research in short (sources at the end)

- **How Apple does it.** The glass is used for navigation (sidebar, toolbars) floating above the content, not for
  the content itself, and "sparingly". The sidebar uses the frosted version, which blurs and evens out what is behind
  it so text stays readable. [A2] Apple tests with "Reduce transparency" and "Increase contrast" and asks for at least
  4.5 : 1 text contrast. [A3][A4] Critics measured text fading to about 1.5 : 1 on busy backgrounds in early versions. [C1]
- **Why the current dark mode feels heavy.** Published dark bases are near-neutral greys: Windows 11 #202020 with
  cards #2A2A2A [W5], Material #121212 with lighter surfaces for raised items [M1]. Saturated colours on dark
  backgrounds look tiring [M2]. Our navy #0C142B is darker and far more saturated than any of them (inference).
- **What Windows can do.** Windows 11 22H2 and later (build 22621+) has a documented switch that gives a window
  **Mica**: a soft tint taken from the wallpaper, cheap to draw. [W1][W2][W3] **Acrylic** (the stronger see-through
  blur) is costly on battery and meant for menus and pop-ups, not main windows. [W4] Windows turns both off by
  itself (solid colour) when transparency effects are off, in battery saver, on weak hardware and when the window is
  not active. [W3][W4] Windows 10 has no Mica at all. So **the solid version is the real design and the glass is
  extra.**
- **How to build it.** One documented Windows call (DwmSetWindowAttribute) switches Mica on; no library is needed.
  WPF-UI (MIT licence) wraps the same call if the Dev team prefers. [W2][L1] WPF's built-in Fluent theme (.NET 9/10)
  also handles light, dark and backdrop, but parts are still marked experimental. [N1][N2][N3]
- **Icons on a tile.** Microsoft prefers icons without a tile but accepts a tile when the brand needs one. An icon
  should keep at least half of its shape at 3 : 1 contrast on both light and dark backgrounds. The .ico needs
  16, 24, 32, 48 and 256 px. [I1][I2] A tile can't change colour with the taskbar theme, so one light tile must work on
  both (inference). The mock-up handles that with a thin darker edge.

## How the proposal works

- **Light mode:** frosted white sidebar over Mica, content near-white (#F6F9FC solid), white cards with a soft shadow,
  navy text #0F1E45, blue accent #2453C4 (a little brighter than today's #1F3E91 so it feels lighter).
- **Dark mode (recommended: blue-slate):** sidebar #26355A, content #1F2E4F, cards #2B3B61, near-white text, cyan
  accent #4CCBEA. It's still recognisably the owner's navy-and-cyan, just lifted from near-black to slate.
  Alternative: neutral grey (#232428 / #2E3035), closest to Windows itself, with the brand colour only in the accent.
- **Glass where Apple puts it:** Mica behind the whole window, a see-through sidebar and title bar. The content area
  and cards are mostly solid, so text never sits on a busy background.
- **Readability checked:** every text colour against the rendered glass and against the solid fallback: lowest
  5.1 : 1 in Light, 5.9 : 1 in blue-slate Dark, 7.0 : 1 in grey Dark (minimum is 4.5). Bars against their tracks:
  4.7–6.0 : 1. High-contrast mode keeps using Windows' own colours.
- **Logo (owner's rule):** light tile = pale blue-grey with the navy coconut; dark tile = navy with the light cyan
  coconut. Desktop, taskbar, Start, title bar and installer: light tile. Sidebar: light tile in Dark mode, dark tile
  in Light mode. Either way the tile contrasts with the sidebar, so the "navy on navy" problem is gone.

## What it changes

- D-031 said "solid flat fills, no gradients, no glow". The proposal keeps flat cards, bars and outline icons, but
  adds see-through layers (Mica) and a soft shine on the tile. This needs a new decision that replaces D-031's fill
  rule and D-037's colour values (Project Lead).
- Q33 (logo style) is answered by the owner's message: tiles, glass. My Q33 draft is replaced by this one.
- Dev team work (estimate, inference): new colour files for both modes, the Mica switch with a solid fallback, new
  tile icons, screenshots in all modes. That makes it one version, not a quick swap. It fits best as its own small
  look release or together with 0.5.

## Needs the owner

1. **Dark mode colour:** A. Blue-slate (`app-glass-dark.png`) (recommended): keeps your navy-and-cyan and is clearly
   lighter than now. · B. Neutral grey (`app-glass-graphite.png`): closest to Windows and calmest, but less "Cetox"
   colour. Cost: the same for both.
2. **How much glass:** A. Mica behind the window, see-through sidebar and title bar, solid content (recommended):
   readable on any wallpaper, cheap on battery, as Apple and Microsoft advise. · B. See-through everywhere (Acrylic):
   closest to the Mac pictures, but costs battery, text can fade on busy wallpapers, and Windows still shows solid
   colours in the cases above.
3. **The 16 px icon:** A. A hand-simplified drawing for 16 and 24 px (umbrella dropped, coconut larger)
   (recommended): it stays clear in the title bar. · B. The same drawing scaled down: no extra work, but the straw
   and umbrella blur at 16 px.
4. **The final tile icons** should be made from your original high-resolution image. Mine are made from the 512 px
   cut-outs in the app. Can you add the original image (both tiles) to the project, or should the Dev team use these
   mock-up files for now?

## Sources

- [A2] Apple HIG, Materials: https://developer.apple.com/design/human-interface-guidelines/materials
- [A3] Apple HIG, Dark mode: https://developer.apple.com/design/human-interface-guidelines/dark-mode
- [A4] Apple HIG, Accessibility: https://developer.apple.com/design/human-interface-guidelines/accessibility
- [C1] Liquid Glass accessibility critique: https://infinum.com/blog/apples-ios-26-liquid-glass-sleek-shiny-and-questionably-accessible/
- [M1] Dark theme with Material: https://medium.com/androiddevelopers/dark-theme-with-mdc-4c6fc357d956
- [M2] Dark theme tips: https://uxplanet.org/8-tips-for-dark-theme-design-8dfc2f8f7ab6
- [W1] DWM_SYSTEMBACKDROP_TYPE: https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwm_systembackdrop_type
- [W2] DWMWINDOWATTRIBUTE: https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute
- [W3] Mica: https://learn.microsoft.com/windows/apps/design/style/mica
- [W4] Acrylic: https://learn.microsoft.com/windows/uwp/style/acrylic
- [W5] Windows 11 colour values (third-party table): https://abacktools.com/fr/tools/design/color-tools/windows-11-colors
- [N1] WPF in .NET 9: https://learn.microsoft.com/dotnet/desktop/wpf/whats-new/net90
- [N2] WPF in .NET 10: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net100
- [N3] Window.ThemeMode: https://learn.microsoft.com/dotnet/api/system.windows.window.thememode
- [L1] WPF-UI (MIT): https://github.com/lepoco/wpfui
- [I1] Windows app icon construction: https://learn.microsoft.com/en-us/windows/apps/design/iconography/app-icon-construction
- [I2] Windows app icon design: https://learn.microsoft.com/windows/apps/design/iconography/app-icon-design

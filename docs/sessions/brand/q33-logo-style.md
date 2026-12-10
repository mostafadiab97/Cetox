# Q33 draft: which logo style (Brand & Marketing, 2026-12-10)

> **Replaced (2026-12-10):** the owner chose tiles and a glassy look. See `glass/glass-proposal.md`. Kept for the record.

**The question:** which of the three coconut styles should Cetox PC use: **flat** (on branch `v0.3.1`), **glassy**
(`preview-glassy`) or **outlined** (`preview-outline`)?

**One thing to know first:** each preview branch changes more than the logo. Glassy also gives the whole window
gradients, see-through cards and a glow. Outlined turns cards into empty boxes with lines and makes the main button
an outline too. So choosing a logo style also chooses the look of the app.

**How this was checked:** I used the logo files and the `.ico` icon from each branch and drew them at the sizes Windows
uses (16, 24, 32, 48 px) on a dark and a light taskbar, and in the sidebar at 36 px (100 % zoom) and 54 px (150 % zoom)
on each style's own sidebar colour. Then I measured how much of the logo's outer edge reaches 3 : 1 contrast against the
background. 3 : 1 is the accessibility minimum for graphics. Like a road sign, a shape is easy to spot when its outline
stands out.
Not checked yet: real app screenshots (the Dev team's `previews/` folder was empty at the time of writing), the
real Windows taskbar (the colours here are close to Windows 11's: dark #202020, light #F3F3F3) and high-contrast mode.

## The pictures

| Picture | Shows |
| --- | --- |
| `pictures/q33-taskbar-sizes.png` | the app icon of each style at 16–48 px on a dark and a light taskbar (enlarged ×3) |
| `pictures/q33-sidebar.png` | the sidebar logo of each style in Dark and Light |
| `pictures/q33-flat-fixes-sidebar.png` | the flat logo in the Dark sidebar: as it is now, and three fixes |
| `pictures/q33-flat-fixes-icon.png` | the flat app icon on both taskbars: as it is now, and three fixes |

## Measured: share of the logo's outer edge that reaches 3 : 1

| Style | Sidebar Dark | Sidebar Light | Icon, dark taskbar (32 / 16 px) | Icon, light taskbar (32 / 16 px) |
| --- | --- | --- | --- | --- |
| Flat (now) | **24 %** (navy on navy) | 62 % | **17 % / 33 %** | 100 % / 100 % |
| Glassy | 100 % | **0 %** (pale on pale) | 95 % / 100 % | **19 % / 0 %** |
| Outlined | 100 % | 100 % | 100 % / **0 %** | **0 % / 0 %** |

What these numbers mean in practice. These are inferences, so check them against the pictures:
- **Flat:** strong on light backgrounds. In the Dark sidebar and on a dark taskbar only the white rim of the coconut
  shows (the owner's known issue). The icon also fills only about 57 % of its square, because the files were cut from
  the halves of the owner's image and not cropped. Most Windows app icons fill most of their square, so ours
  looks smaller than the icons next to it.
- **Glassy:** best on dark backgrounds. On light ones its pale rim and soft shadow melt away, so it looks blurred on a
  light taskbar and faint in the Light sidebar.
- **Outlined:** clean in the sidebar at 36 px and bigger. At 16 and 24 px (title bar, taskbar at 100 % zoom) the thin
  lines turn into a pale smudge, and on a light taskbar it almost disappears.

## The known issue: navy coconut on the navy Dark sidebar

The owner asked for the light-tile half of his image (navy coconut) in Dark mode (D-037).
- **Flat** is the only style where this wish is followed exactly, so it is the only one where the problem appears.
- **Glassy** and **outlined** avoid the problem because their Dark-mode logo is *light* (light cyan glass, cyan lines). That
  is a quiet move away from his wish. In glassy the problem moves to Light mode instead (pale logo on a pale sidebar).

**Fixes that keep the navy coconut** (see `pictures/q33-flat-fixes-*.png`):
1. **Crop and centre** the coconut so it fills its square. The icon gets clearly bigger (about 1.6 times as wide), but the contrast stays the same.
   Needed in every case.
2. **Put it on its own light tile** (the pale square from the owner's image, rounded corners). Very faithful to his
   picture and clear everywhere. But it adds a box in the sidebar and on the taskbar, and the tile almost vanishes on
   a light taskbar.
3. **Give it a thin light rim** (1 px at 16 px, like a sticker's edge) **(recommended with 1)**. The coconut stays navy
   and readable on dark and light alike, and it adds almost nothing to the look. The same file can serve as app icon,
   installer icon and Dark sidebar logo.

My mock-ups were made from the existing 512 px files. The final files should be made from the owner's original image,
with a simpler hand-tuned 16 px version (straw and umbrella slightly thicker).

## Options

**A. Flat, with fixes 1 + 3 (crop, centre, thin light rim) (recommended)**
- Why: it keeps the owner's navy coconut and fixes the only real weakness. It matches the agreed element style (D-031:
  solid flat fills, no gradients, no glow), and the calm, honest look fits a tool that says "no scare messages".
  It also reads at every size.
- Cost: the Dev team swaps the logo files and the icon (no theme or code change) and runs one more build of 0.3.1.
  This takes about one short work session. 0.3.1 waits for that.

**B. Flat as it is now**
- Why: nothing to change, so 0.3.1 can be published as soon as the owner says yes.
- Cost: the logo stays hard to see in the Dark sidebar and on dark taskbars, which is the Windows 11 default. It also
  stays smaller than the icons next to it. The fix can come in a later version.

**C. Glassy**
- Why: the most eye-catching, and the best on dark taskbars.
- Cost: weak in Light mode (0 % in the sidebar) and blurred on light taskbars. It reverses D-031, and the interface
  study says gradients "read as marketing" (`docs/design/ui-study.md`). See-through cards and glow are riskier in
  high-contrast mode and for the accessibility check. It needs a new decision, the preview theme merged into 0.3.1 and
  a new test round, so 0.3.1 is delayed. Its Dark logo is light, not navy.

**D. Outlined**
- Why: calm, and the sidebar is readable in both modes.
- Cost: the app icon falls apart at 16–24 px and nearly vanishes on light taskbars, so a separate filled small icon
  would be needed anyway. Empty cards and an outlined main button make the main action stand out less. It partly
  changes D-031 and delays 0.3.1 like C. Its Dark logo is cyan lines, not navy.

## Needs the owner

Q33: Which logo style? A. Flat with crop, centre and a thin light rim (recommended) · B. Flat as it is · C. Glassy ·
D. Outlined.

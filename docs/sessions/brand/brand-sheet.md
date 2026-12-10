# Cetox PC — brand sheet (draft, Brand & Marketing, 2026-12-10)

Sources: D-016, D-019 (name), D-031 (element style), D-037 (logo and colours), theme files on branch `v0.3.1`
(`src/Cetox.App/Theme/Dark.xaml`, `Light.xaml`, `Tokens.xaml`). Look and logo: owner's choices of 2026-12-10, see
`glass/v3/README.md`; waiting for the Project Lead to record them as a decision.

## Name
- Shown to people: **Cetox PC**. Program, files and repository: **Cetox** (D-019). Working name until the name check
  and a trademark search are done (D-016, `name-check.md`).
- Write it with a capital C and no other capitals: never "CETOX", "CeTox" or "cetox" in running text.
- Slogan "Is your C sick?" is kept for later (D-016); not used yet — it leans towards a scare message, so test it first.

## Colours (owner's choice 2026-12-10: glass title bar and sidebar, solid content; details `glass/v3/README.md`)

| Role | Dark (blue-slate) | Light (sky-blue) |
| --- | --- | --- |
| Title bar and sidebar | glass `rgba(52,68,108,.50)` over Mica; solid `#25345A` | glass `rgba(232,244,255,.42)` over Mica; solid `#EAF3FC` |
| Content (solid) | `#213A5E` | `#F4F9FE` |
| Cards (solid) | `#2E4573`, line `#3D5584` | `#FFFFFF`, line `#E1ECF7` |
| Ink / second text | `#F3F8FC` / `#C3CFE0` | `#0E2747` / `#46607F` |
| **Accent** (the one action colour) | `#4CCBEA` cyan, text `#0C142B` | `#1A6BC9` blue, white text |
| Bars | `#5CCFEA` | `#5BC2F2` → `#1F7AE0` |
| Worth a look | `#F7BA5E` | `#A84B05` |
| Fine · Problem | unchanged (0.3.1) | unchanged (0.3.1) |

Checked: all text at least 5.1 : 1 (glass and solid). High-contrast mode uses Windows' own colours.

## Logo: always on a tile (owner, 2026-12-10)

The coconut always sits on a rounded-square tile, except in the About banner (owner, 2026-12-10).

| Place | Tile |
| --- | --- |
| Desktop shortcut, taskbar, Start, title bar, installer | **light tile** (pale blue-grey, navy coconut), always |
| Sidebar, app in Dark mode | light tile |
| Sidebar, app in Light mode | **dark tile** (navy, light cyan coconut) |

- **Smallest sizes:** app icon 16 px (title bar at 100 % zoom). No outline (owner, 2026-12-10). Sidebar logo 36 px. Below 16 px, use the name only.
- **Space around it:** at least a quarter of the tile's width on every side.
- **About page banner:** the coconut without a tile (about 190 px) with the name "Cetox PC" beside it: the blue
  coconut in Light mode, the glowing one in Dark mode (`glass/v3/about-glass-*.png`). It's the only place where the
  logo is shown large, and the only place without a tile.
- **Files for the Dev team:** `assets/` (see its README).
- Pictures and files: `glass/v3/icons-tiles.png`, `glass/v3/icons/` (app icon: `cetox.ico`).

## Do and don't

| Do | Don't |
| --- | --- |
| Use the tile files as they are, at full opacity | Show the coconut without its tile; stretch, rotate or recolour it |
| One accent colour for actions; status colours only for status | Use red, amber or green for decoration or to create alarm |
| Bars for amounts (D-029) | Rings, gauges, scores or percent "health" |
| Windows' own font (Segoe UI Variable); figures in steady width | Other fonts, all-capital headings |
| Outline icons, 2 px stroke (D-031) | Filled, 3-D or emoji icons |
| Show the real app in screenshots | Mock-ups that show features not yet released |

## Voice: how Cetox PC talks

Honest, calm, short, plain words. It says what it saw, why it matters, and what it did (usually: nothing). Like a good
mechanic: shows you the worn part, tells you the cost of waiting, lets you decide.

- **Facts first, no verdicts.** "C: has 8 GB free of 256 GB (3.1 %)" — not "Your PC is in danger!".
- **Say what Cetox did not do.** "Cetox only looks. It changes nothing on this PC and sends nothing anywhere."
- **Explain why in one sentence.** "Below 10 % free, Windows updates can fail and the PC can slow down."
- **Admit limits.** "Could not check", "not listed yet", "the sizes cover only what was scanned".
- **The user decides.** Recommended choice pre-selected, never forced (P-001).
- **Short.** One idea per sentence; any technical term explained in a few words.

**Words we use:** worth a look, free (space), starts with Windows, could not check, changed nothing, review, remove, undo.
**Words we never use:** boost, speed up ×%, optimise, junk, threats/infected (for files), critical/urgent (unless it is),
health score, "your PC is at risk", "fix all", free trial, limited offer. No exclamation marks, no countdowns, no ads
(product principles, `CLAUDE.md`).

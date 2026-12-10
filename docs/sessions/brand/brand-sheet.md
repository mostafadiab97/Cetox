# Cetox PC — brand sheet (draft, Brand & Marketing, 2026-12-10)

Sources: D-016, D-019 (name), D-031 (element style), D-037 (logo and colours), theme files on branch `v0.3.1`
(`src/Cetox.App/Theme/Dark.xaml`, `Light.xaml`, `Tokens.xaml`). The owner asked for a lighter, glassy look and tile logos
(2026-12-10): colours below are today's (0.3.1) until he chooses from `glass/glass-proposal.md`.

## Name
- Shown to people: **Cetox PC**. Program, files and repository: **Cetox** (D-019). Working name until the name check
  and a trademark search are done (D-016, `name-check.md`).
- Write it with a capital C and no other capitals: never "CETOX", "CeTox" or "cetox" in running text.
- Slogan "Is your C sick?" is kept for later (D-016); not used yet — it leans towards a scare message, so test it first.

## Colours (from the owner's coconut image, D-037)

| Role | Dark | Light | Used for |
| --- | --- | --- | --- |
| Paper (window) | `#0C142B` navy | `#F3F7FA` | page background |
| Sidebar | `#08101F` | `#E1EAF1` pale blue-grey | left menu |
| Card / Tile | `#121D3A` / `#17254A` | `#FFFFFF` / `#E8EFF6` | blocks |
| Ink (text) | `#EAF6FB` | `#0F1E45` | main text |
| Muted (text) | `#A8BCD4` | `#43536F` | second line, notes |
| **Accent** (the one action colour) | `#3FC6E8` cyan | `#1F3E91` navy | buttons, selected menu item, links |
| Bar fill / back | `#5CCFEA` / `#24345E` | `#2C58B9` / `#D5E0EC` | amounts (bars only, D-029) |
| Fine · Worth a look · Problem | `#6FD39A` · `#F5B04A` · `#F38B80` | `#17723A` · `#A84B05` · `#B42318` | status, always with icon and word |

Checked today: every text pair reaches at least 4.5 : 1 (lowest: Light "worth a look" text on its soft background,
4.8 : 1; main text 13–17 : 1). High-contrast mode uses Windows' own colours, never ours.

## Logo: always on a tile (owner, 2026-12-10)

The coconut is never shown as a cut-out; it always sits on a rounded-square tile.

| Place | Tile |
| --- | --- |
| Desktop shortcut, taskbar, Start, title bar, installer | **light tile** (pale blue-grey, navy coconut), always |
| Sidebar, app in Dark mode | light tile |
| Sidebar, app in Light mode | **dark tile** (navy, light cyan coconut) |

- **Smallest sizes:** app icon 16 px (title bar at 100 % zoom), with its own simpler drawing (proposed); sidebar logo
  36 px. Below 16 px, use the name only.
- **Space around it:** at least a quarter of the tile's width on every side.
- Pictures and files: `glass/icons-tiles.png`, `glass/icons/`.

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

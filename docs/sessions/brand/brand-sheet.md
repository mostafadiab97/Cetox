# Cetox PC — brand sheet (Brand & Marketing; updated 2026-12-12 to 0.5.0)

Sources: D-016, D-019 (name), D-029 (bars), D-031 (element style), D-039, D-042, D-043 (glass look), D-045 (coconuts
and tagline in 0.5.0), theme files on `v0.5` (`src/Cetox.App/Theme/Light.xaml`, `Dark.xaml`). Pictures and files:
`glass/v3/`, `assets/`.

## Name and tagline

- Shown to people: **Cetox PC**. Program, files and repository: **Cetox** (D-019). Still a working name until an
  official trademark search (D-016, `name-check.md`: no clash found on the web).
- Capital C, no other capitals: never "CETOX", "CeTox" or "cetox" in running text.
- **Tagline: "Feeling C sick? Cetox."** (owner, 2026-12-10). It's a pun: "C sick" sounds like "seasick", C is the
  drive, and Cetox answers it. Shown under the name on the About banner. Later it may also go on the Microsoft Store
  page, a website, the installer's first screen or a social-media profile. It never goes in a warning or a result:
  there it would sound like a scare message, which the voice rules below forbid. The old "Is your C sick?" (D-016)
  is replaced by it.
- **English only for now.** The pun doesn't carry into Arabic: there the drive is "القرص C" and "seasick" (دوار البحر)
  has no link to C. When Arabic comes (0.10, D-046), it needs its own line, not a translation; one idea for then:
  «جهازك تعبان؟ Cetox.» ("Is your PC tired? Cetox."). Owner to choose at that time.

## Look: glass over Cetox's own background (D-042, D-043)

The whole window is glass: title bar, sidebar, page, cards and tiles are see-through over a soft blue background
that Cetox draws inside its own window. The desktop wallpaper is never used, so it looks the same on every PC,
Windows 10 included. Nothing moves. With Windows' transparency effects off, or in high contrast, everything turns
solid. This replaces "glass sidebar, solid content" from `glass/v3/`.

| Role | Light (sky-blue) | Dark (blue-slate) |
| --- | --- | --- |
| Background (inside the window) | `#E2EFFB` with soft clouds `#A9D4FF`, `#C9E2FF`, `#B4EBF8` | `#1A2440` with clouds `#2B4C8C`, `#3B3F86`, `#1E6B86` |
| Sidebar glass · solid | `#E8F4FF` at 42 % · `#EAF3FC` | `#34446C` at 50 % · `#25345A` |
| Page glass · solid | `#F4F9FE` at 60 % · `#F4F9FE` | `#213A5E` at 60 % · `#213A5E` |
| Cards and tiles glass · solid | white at 70 % · `#FFFFFF`, line `#D6E4F2` | `#2E4573` at 70 % · `#2E4573`, line `#3D5584` |
| Text · second text · labels | `#0E2747` · `#46607F` · `#36506F` | `#F3F8FC` · `#C3CFE0` · `#CBD6E6` |
| **Accent** (the one action colour) | `#1A6BC9`, white text | `#4CCBEA`, text `#0C142B` |
| Secondary button border | **`#6683A9`** (owner's yes 2026-12-12, for a later version) (now navy at 18 %, 1.3 : 1) | **`#8EA3C4`** (owner's yes) (now white at 22 %, 1.8 : 1) |
| Bars (fill on track) | **`#2784DC` → `#1659B0`** (owner's yes) (now `#5BC2F2` → `#1F7AE0`, light end 1.6 : 1) | `#5CCFEA` (3.5 : 1, fine) |
| Worth a look · Problem · Fine | `#A84B05` · `#B42318` · `#17723A` | `#F7BA5E` · `#F6A096` · `#6FD39A` |
| About banner | `#F3F9FF` → `#DCEEFF` → `#CBE6FB`, soft blue glow | `#2F4A78` → `#2A426E` → `#22395F` |

**Contrast:** every text colour is at least 4.5 : 1 over every part of the background (the Dev team's test fails
the build otherwise). Borders and bars should reach **3 : 1** against what's next to them. Two Light values didn't,
and neither did the Dark button border; the proposals in bold fix that (measured over the base colour and all three
clouds, glass and solid). **Owner, 2026-12-12: yes, in a later version** (picture:
`glass/v3/compare-border-bar-values.png`):
- border `#6683A9`: 3.2 : 1 (glass), 3.7 : 1 (solid); Dark `#8EA3C4`: 3.5 : 1.
- bar `#2784DC` → `#1659B0`: light end 3.1 : 1, dark end 5.4 : 1; the fade stays visible.
Nothing in the app depends on these alone (buttons have words, bars have numbers), so a later version is fine.

## Logo: where each coconut goes

**Inside the app every coconut is transparent, without a tile. Outside the app it's the white (light) tile.**

| Place | Light mode | Dark mode |
| --- | --- | --- |
| Sidebar (36 px), title-bar icon, About banner (about 190 px) | blue coconut (`assets/coconut/coconut-blue-*.png`) | glowing coconut (`coconut-glow-*.png`) |
| Taskbar, Alt+Tab, Start, desktop shortcut, installer | white tile (`assets/tiles/cetox.ico`) | the same |

- **Smallest sizes:** 16 px for both the app icon and the transparent coconut (the title-bar icon; there the straw
  and umbrella are only a pixel or two wide). Below 16 px, use the name only.
- **Space around it:** at least a quarter of the coconut's (or tile's) width on every side.
- **No outline** on the tile (owner, 2026-12-10). The coconut colours are the owner's; don't recolour them.
- Layered pieces for a possible animation later: `assets/parts-layered/`, `ideas/icon-animation.md`.

## Do and don't

| Do | Don't |
| --- | --- |
| Use the coconut and tile files as they are, at full opacity | Stretch, rotate, recolour or crop into the coconut |
| Blue coconut on light backgrounds, glowing coconut on dark ones | The glowing coconut on white, or the blue one on navy |
| One accent colour for actions; status colours only for status | Red, amber or green for decoration or to create alarm |
| Bars for amounts (D-029) | Rings, gauges, scores or percent "health" |
| Windows' own font (Segoe UI Variable); figures in steady width | Other fonts, all-capital headings |
| Outline icons, 2 px stroke (D-031) | Filled, 3-D or emoji icons |
| Glass and the banner gradient as built | New glows, gradients or moving backgrounds elsewhere |
| Show the real app in screenshots | Mock-ups that show features not yet released |

## Voice: how Cetox PC talks

Honest, calm, short, plain words. It says what it saw, why it matters, and what it will do. It does nothing without a
yes. Like a good mechanic: it shows you the worn part, tells you the cost of waiting, and lets you decide.

- **Facts first, no verdicts.** "C: has 8 GB free of 256 GB (3.1 %)" — not "Your PC is in danger!".
- **Say what Cetox will and won't do.** "Cetox changes nothing without your approval and sends nothing anywhere."
- **Explain why in one sentence.** "Below 10 % free, Windows updates can fail and the PC can slow down."
- **Admit limits.** "Could not check", "not listed yet", "the sizes cover only what was scanned".
- **The user decides.** The recommended choice is pre-selected, never forced (P-001); permanent deletion is never
  pre-selected for the user's own files (D-044). For Windows' own files it's the only way, and the text says so.
- **Short.** One idea per sentence; any technical term explained in a few words.
- **Playful only in the brand line.** The tagline may wink; screens, results and warnings never do.

**Licence wording (D-049):** say "source available" and "free to use"; the code is public under PolyForm Shield 1.0.0
(read it, change it, but don't build a competing product with it). **Never "open source"**: that term means an
OSI-approved licence, which Cetox doesn't have.

**Promise only what exists (D-059):** "shows" and "removes" are different words. Say "removes" only for places with a
tick box.

**Signing (D-067):** say plainly that Cetox isn't signed and what Windows may do. Never advise switching a protection off.

**Words we use:** worth a look, free (space), starts with Windows, could not check, holding area, Recycle Bin, review,
remove, undo, with your approval.
**Words we never use:** open source (see above), boost, speed up ×%, optimise, junk, threats/infected (for files), critical/urgent (unless it
is), health score, "your PC is at risk", "fix all", free trial, limited offer. No exclamation marks, no countdowns, no
ads (product principles, `CLAUDE.md`).

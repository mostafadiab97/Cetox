# Interface study (0.1.1 look)

Status: proposal for the owner (2026-12-09). The survey is from public reviews and product pages, not hands-on use. Answers go to `decisions.md`. Order of work, as the owner set it:
**what data → which page → which block → how each item looks → colours last** (colours depend on the brand and
must work in light, dark and high contrast).

Starting point: the owner liked C's look (warm, roomy, friendly) but A's amount of information, and rejected C's
big verdict sentence ("Your PC is fine…") — it is also close to the health score we ruled out.

## 1. Lessons from the earlier project (read-only look)

| Lesson | What it means here |
| --- | --- |
| Every colour, size and radius in one theme file; a test fails on literal colours | Already our rule; keep the theme in `Theme.xaml` and add a check |
| Light, dark and a warm dark mode were all wanted; each new colour must exist in every mode | Design every element for light, dark and high contrast from the start |
| The owner chose a readable outlined button over a light filled one (5.7 : 1 contrast) | Contrast decides, not prettiness; outlined secondary buttons |
| A tooltip-only explanation is never seen; nine ungrouped top-bar buttons confused | Say things on the screen in one line; group actions per page |
| The same message twice (toast and dialog) annoyed | One place per message |
| "Copy results" next to every self-test | Done in 0.1.1 |
| Screens are checked from screenshots by a UI reviewer before release | Keep: the CI already photographs every page |

## 2. Survey: 22 Windows (and two Mac) tools

| # | Tool | Layout pattern | Worth taking | Avoid |
| --- | --- | --- | --- | --- |
| 1 | Windows 11 Settings → Storage | Left menu, stacked usage bar, rows with size and bar, "Cleanup recommendations" | Rows with a bar per item; plain labels | — |
| 2 | Windows Security (home) | Tiles per area with a green / yellow / red badge and one line | Status tiles for checks (updates, TPM, disk) | — |
| 3 | Task Manager (Windows 11) | Collapsible left menu, command bar per page, summary panel | Actions at the top of each page; summary first | Icon-only menu |
| 4 | PC Health Check | Expandable sections, one per topic | One topic per block | Ageing guesses |
| 5 | Microsoft PC Manager | Home with "Boost" and shortcuts, left menu, fixed window size | Shortcuts from home to pages | "Boost" (RAM clean) |
| 6 | PowerToys dashboard (0.93) | Card grid in the style of Windows Settings, module states | Cards that link to their page | — |
| 7 | Dev Home (retired 2025) | Widget dashboard (CPU, memory, network) | Small figure tiles | Live graphs nobody reads |
| 8 | CleanMyMac 5 | One scan ("Smart Care"), then a few result cards; review before deleting | Plain-word result cards; review step (for 0.5+) | Subscription push |
| 9 | DaisyDisk | Sunburst map plus a sorted list, linked | Map + list together | Hard to read at first |
| 10 | WizTree | Tree list with bars + treemap + file types | Folder rows with share bars | Dense, developer look |
| 11 | WinDirStat | Tree + treemap + extension list | File-type colours | 2000s look |
| 12 | SpaceSniffer | Labelled treemap squares, sober colours | Labels inside squares | — |
| 13 | TreeSize | Explorer-like tree with bars | Familiar tree | Ribbon clutter |
| 14 | CCleaner | Left menu, "Health Check" summary | Left menu | One-click fix, upsell |
| 15 | IObit Advanced SystemCare | Big scan button, gauges, red alerts | — | Gauges, scare colours |
| 16 | Avast / AVG Cleanup | Category tiles, big percentages | Category tiles | Alarm wording |
| 17 | Norton Utilities | Status dashboard | — | Big status verdict |
| 18 | Ashampoo WinOptimizer | Module dashboard, many tools | Grouping by goal | 30+ modules on one screen |
| 19 | Glary Utilities | Checklist of tasks | Checklist for actions (0.5+) | Registry cleaning |
| 20 | Wise Care 365 | Score + "Fix" button | — | One-click fix of unknowns |
| 21 | Fortect | Scan result summary by area | Area summary | Alarm wording |
| 22 | BleachBit | Plain checklist, preview first | Preview before delete | Bare look |

**Top 5 for Cetox** (reason in one line):

1. **Windows 11 Settings → Storage** — rows with a bar per item are the clearest way to show "what takes space".
2. **Windows Security home** — a tile per check with a badge and one line fits our status checks (TPM, updates).
3. **CleanMyMac 5** — friendly result cards in plain words, and a review step before anything is deleted.
4. **Task Manager** — summary at the top, actions in one bar per page, a list below.
5. **WizTree / DaisyDisk** — the folder list linked to a map; we start with the list, the map can follow.

## 3. Pages and blocks (proposal)

Left menu, same on every page. One page per question the user has.

| Page | Question it answers | Blocks, top to bottom |
| --- | --- | --- |
| **Overview** | "Is anything worth my attention?" | 1 Header: "This PC", one factual line (when it looked, that nothing changed). 2 **Worth a look**: up to three cards, most important first (icon, fact as title, one plain sentence why, small bar if it is an amount, one button to the page). Empty: "Nothing to look at." 3 **At a glance**: four small tiles: C: free, Startup apps, Memory in use, Windows version. 4 **Drives**: one row per drive with a bar. |
| **Space** | "What fills my drive?" | 1 Command bar: drive/folder, Scan, Stop. 2 Summary strip: size, files, time, notes (selectable). 3 Biggest folders: rows with a share bar, open one level at a time. 4 Biggest files: rows with size and date. Later: a map view beside the list. |
| **Startup apps** | "What starts with Windows?" | 1 Summary tile: how many, how many on. 2 List rows: name, publisher, on/off label, where it comes from. Later: impact, turn off (0.6). |
| **Running apps** | "What is heavy right now?" | 1 Summary: memory in use of total (bar), processor. 2 List rows with a memory bar, grouped by program. |
| **Windows status** (new, 0.2–0.4) | "Is Windows healthy?" | Tiles like Windows Security: Updates, Security chip (TPM), Disk health, Recorded problems, Battery. Badge + one line each; open for details. |
| **Report** | "How do I send this to IT?" | 1 Report box + Copy report + "hide file names" (0.2). 2 Self-test box + Copy self-test results. |
| **About** | "Which version, any update?" | Version, update check, the one setting. |

## 4. How items look (proposal; colours come last)

| Question | Proposal | Why |
| --- | --- | --- |
| Shape of blocks | Rounded rectangles (cards), roomy spacing as in C | Windows 11 style; calm |
| Amounts (space, memory) | **Bars**, not rings or gauges | Bars compare well in lists and read exactly; gauges look like scores |
| Status | Small round badge + icon + word (never colour alone) | Readable for colour-blind users and in high contrast |
| Fill | **Solid, flat**; no gradients, no glow | Clear in light, dark and high contrast; gradients read as marketing |
| Colour count | Neutral surfaces, **one accent** for actions, three status colours (fine / worth a look / problem) | Few colours = calm; status colours keep their meaning |
| Charts with categories (file types, later) | Up to six hues, each also labelled | More hues blur together |
| Icons | Outline icons, one set (Fluent System Icons, MIT) | Matches Windows 11 |
| Text | Windows' own font (Segoe UI Variable); figures in a steady width | Native feel; numbers line up |
| Toolkit | Try WPF's built-in Windows 11 (Fluent) theme first; fallback: own styles | Free and native; must survive high contrast (a .NET 9 crash with high contrast was reported, to be tested on .NET 10) |

## 5. Open questions for the owner

See the chat of 2026-12-09 (Q24–Q28); answers are recorded in `decisions.md`.

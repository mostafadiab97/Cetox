# Cleanup tool – product study (200 tools)

Frozen 2026-12-04 · prepared for the owner. The full catalogue is `research/catalogue.csv` (and `.json`, `.xlsx`). The live copy is the shared Docs page.

## Summary

There is room for one honest, safe Windows cleanup tool. Users trust the free tools but find them scattered and often abandoned. They distrust the polished paid suites.

- **Fact:** of 200 tools, 114 are free, 43 freemium and 41 paid. 51 are slow or discontinued. 27 have a recorded security, privacy or regulator incident.
- **Fact:** the paid suites sell scores, registry cleaning and "RAM boost". Microsoft does not support registry cleaners, and the US FTC fined Avast ($16.5M, 2024) and Restoro/Reimage ($26M, 2024).
- **Fact:** Windows' own tools are split three ways: Disk Cleanup (deprecated since 2018 but still shipped), Storage Sense, and Microsoft PC Manager.
- **Inference:** none of the 173 Windows tools combines a fast disk map, safe cleaning with preview and undo, duplicates, uninstall leftovers and desktop tidying in one free app without upsell. The four that come closest are all commercial suites.
- **Recommendation:** build an honest storage and tidiness tool. It shows where space went, explains every item in plain words, deletes only to a recoverable place, and leaves out registry cleaning and fake speed-ups.

## Method

Five research helpers each catalogued 40 tools, one group per helper.

| Group | What it holds | Examples |
| --- | --- | --- |
| A. All-in-one suites | Commercial "PC cleaner / optimizer" suites | CCleaner, Advanced SystemCare, Norton Utilities, Fortect |
| B. Free, open-source, debloat | Windows built-ins, free cleaners, debloat and privacy scripts | Disk Cleanup, PC Manager, BleachBit, WinUtil, Win11Debloat |
| C. Disk analyzers, duplicates | Space maps, large-file and duplicate finders | WizTree, WinDirStat, TreeSize, Czkawka, dupeGuru |
| D. Single-job tools | Uninstallers, startup, registry, drivers, shredders | Revo, BCUninstaller, Autoruns, DDU, Driver Booster |
| E. Organizers, other systems | Desktop and folder tidying; Mac, Linux and Android cleaners for ideas | Fences, Hazel, CleanMyMac, Mole, SD Maid SE |

Recorded per tool: platforms, status, price, licence, open source, features (40 codes, `research/SCHEMA.md`), strengths, complaints, incidents, website, 1–3 sources.

Limits: about a quarter of the records rest partly on general knowledge and say "unverified" where so; feature counts are a lower bound; complaints come from reviews and forums, not our own tests; some release dates are missing because sites blocked automated reading.

## The market at a glance

| Group | Free | Freemium | Paid | Open source | Active | With an incident |
| --- | --- | --- | --- | --- | --- | --- |
| A. All-in-one suites | 5 | 10 | 25 | 0 | 30 | 13 |
| B. Free, open-source, debloat | 36 | 4 | 0 | 24 | 26 | 3 |
| C. Disk analyzers, duplicates | 28 | 8 | 4 | 16 | 31 | 1 |
| D. Single-job tools | 19 | 16 | 4 | 5 | 32 | 5 |
| E. Organizers, other systems | 26 | 5 | 8 | 13 | 28 | 5 |
| **All 200** | **114** | **43** | **41** | **58** | **149** | **27** |

"Free" includes 2 free tools with ads; 2 tools have other price models (donation). 173 of 200 run on Windows.

Incidents: CCleaner 5.33 backdoor (2017, ~2.27M downloads); Avast/Jumpshot data selling (FTC order 2024, $16.5M); Restoro/Reimage scareware (FTC 2024, $26M); Defender flags scare-message cleaners since 2018 and CCleaner since 2020; Clean Master pulled from Google Play (2020); MacKeeper class action and leak (2015); PC Manager's "switch back to Bing" repair (2024).

## Feature catalogue

Counts of the 200 tools per feature: junk files 83, startup 54, privacy tweaks 52, scheduled cleaning 49, uninstaller with leftovers 43, duplicates 42, browser data 40, large files 40, registry cleaner 39, exclusions 35, **undo 33**, debloat 32, RAM "optimizer" 26, **preview before deleting 25**, health score 24, **restore point 24**, disk map 21, driver updater 20, AI suggestions 19, folder rules 18, Windows Update leftovers 12, desktop organizer 9, cloud cleanup 7, **accessibility 2**.

| Job | Best in class | Why users pick it |
| --- | --- | --- |
| Where did my space go | WizTree, WinDirStat 2.x | Reads the MFT directly: a full drive in seconds |
| Junk and browser cleaning | BleachBit, PrivaZer, Disk Cleanup | Free, no upsell; BleachBit previews first |
| Duplicates and similar photos | Czkawka, AllDup, dupeGuru | Free, fast, protected "reference" folders |
| Uninstall leftovers | Bulk Crap Uninstaller, Revo, Geek | Batch removal, leftover scan, Store apps |
| Startup | Autoruns | Shows everything, but expert-only |
| Windows ads, AI and telemetry | WinUtil, Win11Debloat, O&O ShutUp10++ | Open, shows each change, risk colours, undo |
| Desktop and Downloads tidying | Fences (paid), Hazel (Mac only) | Groups without moving files; readable rules with preview |
| Calm, trusted design | CleanMyMac, Files by Google, macOS Storage | Few clear cards with sizes, Review then Remove |

## What users complain about

1. Scan and scare: hundreds of "problems", Fix leads to checkout; health scores distrusted.
2. Pricing tricks: first-year prices renew at 2–3×, permanent "75% off", hard cancelling.
3. Nagware and bundles: pop-ups, background services, cross-promotion, partner installers.
4. Snake-oil features: registry cleaning, RAM optimizing, driver updaters (wrong drivers, blue screens; PUP flags).
5. It broke Windows: debloat scripts break Update, Store or .NET; no undo; updates bring apps back.
6. Antivirus alarms and fakes: unsigned tools flagged; fake copies on GitHub.
7. Abandoned tools: 51 of 200 slow or dead.
8. Slow or confusing expert tools: no MFT reading; Autoruns/DDU can stop Windows starting.
9. Trust and privacy: telemetry worries, undisclosed owners.

## Gap list

| ID | Gap | Evidence | Closest today |
| --- | --- | --- | --- |
| G-01 | One free app for space map, safe cleaning, duplicates and leftovers, no upsell | Only 4 Windows tools combine all four, all commercial | CCleaner Pro, Glary, Cleaner One Pro, PC Reviver |
| G-02 | Safe deleting by design: preview, recoverable for days, full log | Preview in 25, undo in 33 of 200 | rmlint, DaisyDisk, Ashampoo |
| G-03 | Plain explanation and risk level per item instead of a score | Health scores in 24 tools; distrust of "problems found" | ShutUp10++ colours, optimizerDuck |
| G-04 | Honest measured results: space actually freed | Hardlinks and cloud files counted as "freed" | jdupes, AllDup, TreeSize |
| G-05 | Fast on big drives | Non-MFT scans are the top analyzer complaint | WizTree, WinDirStat 2.5 |
| G-06 | Windows' own leftovers explained and cleaned (update cache, component store, old drivers, ~8 GB after 24H2) | 12 tools touch them, 2 with undo | Disk Cleanup (admin), Dism++, DriverStore Explorer |
| G-07 | Desktop and Downloads tidying with readable rules, preview, undo | 9 desktop organizers, mostly paid or abandoned | Fences, Hazel, DropIt (dead) |
| G-08 | Cleanup as a side effect of normal use | Only on Mac (Hazel, Pearcleaner) | Storage Sense |
| G-09 | Checkable trust: signed, open or audited, no telemetry by default, no ads | AV alarms, fakes, Avast/Jumpshot | BleachBit, BCUninstaller, Autoruns |
| G-10 | Accessible and multilingual incl. right-to-left | Accessibility mentioned by 2 of 200 | None |

Optional by the owner's decision: removing Windows ads, Copilot/Recall and telemetry, re-applied after updates.

## Product directions

| Option | What it is | Gaps | Cost and risk |
| --- | --- | --- | --- |
| **A. Honest storage cleaner (recommended)** | Fast disk map, safe cleaning of junk and Windows leftovers, duplicates, uninstall leftovers; desktop tidying later | G-01–G-06, G-09, G-10; G-07–G-08 later | Medium; first useful release in about 3 milestones |
| B. Full CCleaner-style suite | A + startup, updaters, privacy tweaks, registry cleaner | Most, plus snake-oil features | High; competes with 40 suites |
| C. Desktop and Downloads organizer | Fences + Hazel for Windows | G-07, G-08 | Low–medium; smaller need |

Option A leaves out registry cleaning, RAM boost, driver updating, health scores and unrequested background work.

## Open questions (round 1)

Recorded as O-001 to O-008 in `decisions.md`.

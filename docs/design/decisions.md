# Decisions log
Tags: C = confirmed by the owner, T = technical, O = open.

| ID | Date | Question / decision | Answer / reason | Tag |
| --- | --- | --- | --- | --- |
| D-001 | 2026-12-04 | Product space | Windows desktop cleanup tool, like CCleaner and Windows Disk Cleanup | C |
| D-002 | 2026-12-04 | Order of work | 200-tool product study before any repository or code | C |
| O-001 | 2026-12-04 | Direction: A honest storage cleaner (rec.) / B full suite / C desktop organizer | | O |
| O-002 | 2026-12-04 | "Windows desk cleanup" meaning | 2026-12-06: device health and removing unneeded files; no desktop-icon tidying | C |
| O-003 | 2026-12-04 | Platforms | 2026-12-07: A. Windows 10 and 11 only | C |
| O-004 | 2026-12-04 | Deleted items | 2026-12-07: user chooses each time: permanent / Recycle Bin / holding area (may be on another drive); see P-001 | C |
| O-005 | 2026-12-04 | Windows extras (ads, tips, Copilot, diagnostics) | 2026-12-07: A. Official user-level and PC-level switches in a later version, with undo; never rip out Windows parts; settings locked by the organization shown, not touched | C |
| O-006 | 2026-12-04 | Licence | 2026-12-07: PolyForm Shield 1.0.0 (source-available, noncompete). Dependencies limited to permissive licences (MIT, BSD, Apache-2.0, ISC, MPL-2.0 per-file); no GPL/AGPL | C |
| O-007 | 2026-12-04 | Interface languages | 2026-12-07: B. English now, Arabic (right-to-left) later; prepared from day one | C |
| O-008 | 2026-12-04 | Test PC details | 2026-12-07: Tool must work on any Windows 10/11 PC; test-PC details optional (only to size the performance test) | C |
| T-001 | 2026-12-04 | No registry cleaning, RAM boost, driver updating or health score in any option A version | Microsoft does not support registry cleaners; these features drive most complaints | T |
| D-003 | 2026-12-06 | Audience | Colleagues and friends first; maybe public later as a tool that is useful, not bloated, not harmful, no scam subscriptions. Market competition is not a concern | C |
| O-001b | 2026-12-06 | Direction refined | Under discussion: honest PC health tool = diagnose what makes the PC heavy + safe cleanup; real performance helpers kept, fake ones out | O |
| D-004 | 2026-12-06 | Direction | Honest PC health tool: find what makes the PC heavy, explain it, fix what is safe; first version looks only. Not limited to this: as useful as possible | C |
| D-005 | 2026-12-06 | Drive space | First-class goal: watch space continuously and act early, not only when it causes problems | C |
| D-006 | 2026-12-06 | Rights | Many PCs give their users no admin rights. Tool installs per user (no admin) and must be useful without admin; admin-only items shown, not done | C |
| D-007 | 2026-12-06 | Extra health features | All accepted: space growth history, early space warnings, uptime/pending restart, crash history, battery health, Defender status, honest hardware advice, cloud/app cache sizes | C |
| D-008 | 2026-12-06 | Work sequence | Scan → report → wait for approval → act. Admin-only actions wait for an admin. Credential handling decided later (T proposal: never store credentials; one Windows elevation prompt per approved batch) | C |
| D-009 | 2026-12-06 | Testing | Version 0.1 is read-only; reports stay local; no data from any PC in the repository | C |
| P-001 | 2026-12-07 | Principle: give the user the choice whenever possible | Every choice shows a recommended default, pre-selected, with a "remember my choice" option | C |
| P-002 | 2026-12-07 | Principle: no PC names, user names, paths or notes from any PC or user ever reach the repository, whatever the licence | Enforced by the privacy check script | C |
| D-010 | 2026-12-07 | Licence goal | Keep every option open: internal only, source-available (PolyForm Shield) or closed/paid later. Hence only permissive, free dependencies; no paid libraries, no GPL/LGPL/AGPL | C |
| D-011 | 2026-12-07 | Performance target | Performance test sized for a ~500 GB SSD with about 1 million files | C |
| T-002 | 2026-12-07 | Stack | C# on .NET 10 (LTS) with WPF; FlaUI for end-to-end tests; Axe.Windows for accessibility checks; all MIT. Reasons in docs/ARCHITECTURE.md | T |
| D-012 | 2026-12-07 | Roadmap | Owner approved versions 0.1 to 1.0 as in roadmap.md | C |
| T-003 | 2026-12-07 | Electron/TypeScript (the earlier project's stack) evaluated, not chosen | This tool talks to Windows itself (disk health, startup entries, crash history, elevation); C#/.NET reaches those directly, an Electron app would need native add-ons or shell calls (antivirus risk, L-01). The earlier project's Node tooling is reused beside the C# app | T |
| D-013 | 2026-12-07 | First build | Q10 A: a smoke-test build first (window with Windows version and free space) on the test PC, before 0.1, plus a presentation of what the tool will and won't do | C |
| D-014 | 2026-12-07 | Recorded problems and status (Q11 A) | Problems Windows recorded (event logs: TPM/sign-in, disk, unexpected shutdowns, blue screens, crashes, failed updates) in 0.1; "explain this error code" box in 0.3. Owner: add any other useful Windows status; the product may become an IT assistant, not only a cleaner | C |
| D-015 | 2026-12-07 | Status checks placement (Q12 B) | All status checks (FR-20) and the ticket-ready report (FR-22) go into 0.1, if feasible without release risk. Each check read-only, independent, time-limited; failure shows "could not check", never breaks the app; network checks opt-in | C |
| D-016 | 2026-12-07 | Name | Cetox (pun: detox for the C drive), working name; slogan "Is your C sick?" kept for later. Read-aloud test and trademark checks before any public use; rename possible | C |
| D-017 | 2026-12-07 | Roadmap order | Owner: all scan and report features first, then the acting features. Replaces the order of D-012/D-015 (status checks move from 0.1 to 0.2); see roadmap.md | C |
| D-018 | 2026-12-07 | Repository visibility | The owner created the repository public. Installer and auto-update from its releases in 0.1 (Q16 resolved). Current files cleaned of work-PC details; history left as is | C |
| T-004 | 2026-12-07 | Packaging | Self-contained .NET publish as a folder in a zip, not a single-file exe: single-file WPF unpacks native libraries to %TEMP% at start, which antivirus heuristics dislike (L-01). Per-user: unzip anywhere in the user's folder | T |
| D-019 | 2026-12-08 | Name (Q18 A) | Keep Cetox; displayed as "Cetox PC"; program and repository stay "Cetox". Read-aloud test and an Egyptian trademark search (or a lawyer's view) before any wide public launch | C |
| D-020 | 2026-12-08 | Repository history (Q19 B) | The owner recreated the repository; it starts with one clean first commit | C |
| D-021 | 2026-12-08 | Personal data | Owner: never add personal data to the repository. The current files were checked line by line before the first commit of the new repository | C |
| D-022 | 2026-12-08 | File names in the report (Q20 A) | Names of the biggest files stay in the report; 0.2 adds a "hide file names" tick box on the Report page (P-001) | C |
| D-023 | 2026-12-08 | Release 0.1.0 (Q21) | Owner approved publishing 0.1.0 in the public repository | C |
| D-035 | 2026-12-10 | Folder names in reports (Q32 A) | "Hide file names" hides file names only; folder names stay in the report (they help diagnosis and hold no personal data alone). Closes review 0.3 finding #15 | C |
| D-036 | 2026-12-10 | Publish 0.3.0 (Q32) | Owner approved publishing 0.3.0 in the public repository | C |
| D-037 | 2026-12-10 | Logo, icon and colours (owner) | The owner's coconut image: the light-tile half (dark coconut) is the app and installer icon and the sidebar logo in Dark; the dark-tile half (light coconut) is the sidebar logo in Light (corrected 2026-12-10: first built the other way round). Dark and Light colours are taken from the two halves of the image (navy #0C142B with cyan #3FC6E8; pale blue-grey #E1EAF1 with navy #1F3E91); status colours stay; all text at least 4.5:1. Replaces the placeholder colours of D-031 | C |
| D-038 | 2026-12-10 | Team chats (owner) | The Project Lead coordinates; work moves to team chats: Dev team (`dev`) and Brand & Marketing (`brand`); Film studio later. They communicate through `docs/sessions/` on the branch `sessions` (inbox by the Project Lead, status by the team, board by the Project Lead) | C |
| D-039 | 2026-12-10 | New look: glass and tile logos (owner, with Brand & Marketing; answers Q33) | Light and blue-slate Dark as in Brand's glass look v3 (`docs/sessions/brand/glass/v3/README.md` on the branch `sessions`): Mica behind the window (Windows 11 22H2+), see-through title bar and sidebar, solid content and cards, solid colours wherever Mica is not available. Logos are the two tiles of the owner's glassy coconut image: the light tile is the app, taskbar, title-bar and installer icon and the logo in Dark; the dark tile is the logo in Light. About page gets a banner (tile, name, sentence, version). Text at least 4.5:1. Replaces D-031's "flat fills, no gradients, no glow" and D-037's colours and logo rules. Ships as 0.4.0 together with the held 0.3.1 fixes | C |
| D-040 | 2026-12-10 | 0.5 scope and removal (Q34–Q37) | Q34 A: 0.5 cleans only the "Safe" places. Q35 A: the holding area is the pre-selected way, placed on a fixed drive other than C: so the space on C: really comes free (Project Lead: if there is no such drive with room, Recycle Bin is pre-selected and the reason is shown). Q36 A: batches kept 7 days, then Cetox lists expired batches at start and removes them after one click. Q37 A: the action log keeps full paths, only on this PC, never in the report | C |
| D-041 | 2026-12-10 | New look and 0.5 stay separate (Q38 A) | 0.4.0 (new look + 0.3.1 fixes) ships first; 0.5 (first deleting version) ships alone afterwards. Confirms D-033 | C |
| D-042 | 2026-12-10 | Glass over Cetox's own background (owner, in the Dev chat) | The glass shows a soft blue background drawn inside the window, not the desktop: Windows' Mica is not used, the wallpaper is never read or changed, same look on every PC including Windows 10. Solid when high contrast or transparency effects are on/off as Windows says; `--solid` for tests. Changes D-039's Mica part | C |
| D-043 | 2026-12-10 | Whole window glassy, no motion (owner, in the Dev chat) | Page, cards and tiles are see-through too (page 60 %, cards and tiles 70 %), not only title bar and sidebar; no moving background. Every text colour at least 4.5:1 over every part of the background, checked by a test that fails the build. Changes D-039's "solid content". Shipped in 0.4.0, published 2026-12-10 with the owner's yes |  C |
| D-044 | 2026-12-12 | No safe way fits a batch (Q39 A) | When neither the holding area nor the Recycle Bin can take a batch, nothing is pre-selected: the screen explains and the user picks. Permanent deletion is never pre-selected | C |
| D-045 | 2026-12-12 | 0.4.1 goes into 0.5 (owner) | The 0.4.1 work (Light/Dark switch, live theme change, coconuts inside the app, tagline, small fixes) ships inside 0.5.0 as one release with one checklist of at most 10 steps. Replaces D-041 for this pair. Owner's aim: fewer, larger test rounds | C |
| D-024 | 2026-12-08 | Interface | Owner: the interface is too plain; a UI/UX design pass is needed (planned before more features, see roadmap) | C |
| D-025 | 2026-12-09 | When the new look comes (Q23 A) | Its own small release 0.1.1 before 0.2; the owner chooses the look from the three directions | C |
| D-026 | 2026-12-09 | New look and fixes ship with 0.2 | Owner: fewer release rounds; the new look and the 0.1.1 fixes go into 0.2 (replaces D-025: no 0.1.1 release) | C |
| D-027 | 2026-12-09 | Pages (Q24 A) | Overview, Space, Startup apps, Running apps, Windows status (new), Report, About | C |
| D-028 | 2026-12-09 | Overview blocks (Q25 A) | Title + factual line (no verdict); Worth a look (up to 3 cards); At a glance (4 tiles); Drives | C |
| D-029 | 2026-12-09 | Amounts (Q26 A) | Bars, never rings or gauges | C |
| D-030 | 2026-12-09 | Space page (Q27 A) | Sorted folder list with bars now; a map view later | C |
| D-031 | 2026-12-09 | Element style (Q28 A) | Rounded cards, solid flat fills, outline icons; neutral surfaces, one accent, three status colours always with icon and word; colours chosen last with the brand | C |
| D-032 | 2026-12-10 | Program names in crash lines (Q30 A) | The report keeps program names in crash lines ("OUTLOOK.EXE crashed 3 times"), like the startup list | C |
| D-033 | 2026-12-10 | Grouped releases (Q31 A) | Publish 0.2.0 now; 0.3 and 0.4 ship together as one release with a checklist of up to 10 steps; 0.5 (first deleting version) stays alone; later action versions may be grouped. Replaces the 5-step limit for grouped releases | C |
| D-034 | 2026-12-10 | Publish 0.2.0 (Q31 A) | Owner approved publishing 0.2.0 in the public repository | C |

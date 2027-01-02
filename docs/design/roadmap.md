# Roadmap

Confirmed 2026-12-07 (D-012); rearranged 2026-12-07 at the owner's request (D-017): **every scan and report feature
comes first, every action afterwards.** Versions 0.1 to 0.4 only look; nothing on the PC changes until 0.5. 0.5.0 (safe cleaning) built 2026-12-12; 0.6–0.9 shipped together as 0.9.0 (D-046, published 2026-12-14); 0.10.0 (fixes from its test, Clean up bar, PDF report, admin on a standard account) published 2026-12-19; 0.11.0 (copied folders whole, diagnostic log, small update banner) published 2026-12-21; then the close-out plan (D-062): 0.12.0 to 0.17.0 close every point of the whole-project review, then 1.0.0; 0.12.0 (honesty, held files in sight, reliability) published 2026-12-21; 0.13.0 (usability, a complete report, Report on GitHub) built 2026-12-21; Arabic keeps its later slot. Power mode and background permission per app open Windows' own page (no documented way to change them, L-01; Q51).

| Version | Theme | Contents | Why in this order |
| --- | --- | --- | --- |
| 0.0.1 | Smoke test | One window: Windows edition, version, build, free space per drive, "Copy results". Changes nothing | Check antivirus, SmartScreen and local policies on the test PC before real work (D-013) |
| 0.1 | Look: space and speed | Space map of a drive or folder, biggest files and folders, free space, startup apps, heavy apps right now, copyable report, in-product self-test | The core question "where did my space go, what slows me" (FR-01..04, FR-18) |
| 0.2 | Look: problems and status, new look | New interface (D-026..D-031, `docs/design/ui-study.md`) and the 0.1 fixes; recorded problems from Windows' logs (FR-19); security, updates and restarts, sign-in and network (network checks opt-in), devices, battery, disk health (FR-05..06, FR-20); ticket-ready report (FR-22) | Points at the cause before anyone searches (D-014, D-015) |
| 0.3 | Look: what could be cleaned | Cleanable items with plain explanation, size and risk (FR-08, FR-09): temp files, browser, app and cloud caches, duplicates, big old files, uninstall leftovers, admin-only items with a report for IT (FR-16 listing part); honest hardware advice (FR-07); explain-this-error-code box (FR-21) | The full picture, still without touching anything |
| 0.4 | Watch | Space history, "what grew this week", early warnings when free space drops (opt-in, FR-02) | Act before the disk fills; still changes nothing |
| 0.5 | Act: safe cleaning | Approve → choose permanent / Recycle Bin / holding area (FR-10..12), restore, log, space actually freed (FR-13) | First action, with the safest design |
| 0.6 | Act: startup and background | Startup apps off and on, stop heavy apps, with undo (FR-14) | Biggest real speed gain |
| 0.7 | Act: deeper cleanup | Duplicates, uninstall leftovers, caches (FR-15) | Builds on 0.5's holding area |
| 0.8 | Act: admin actions | Windows leftovers, old drivers, system temp through one Windows elevation prompt per approved batch (FR-16) | Needs the approval flow proven first |
| 0.9 | Act: Windows extras | Official switches only, with undo; organization-locked settings untouched (FR-17) | Lowest priority, highest care |
| 0.10 | Arabic (postponed, D-046) | Arabic translation, right-to-left check (text and layout prepared from 0.0.1) | Translation job, not a rebuild |
| 1.0 | Ready to share | Polish, user guide, installer, update and roll-back; decision on a public release | After real use by colleagues |

**The way to 1.0 (D-062, D-079, D-081; 2026-12-31).** Each version: requirements first, then tests, then code.

| Version | Contents | Why in this order |
| --- | --- | --- |
| 0.15.0 | Security hardening, the test gaps of 2026-12-31 | Published 2026-12-31 |
| Blind test | Another model tests the published 0.15.0 without the code (`docs/process/blind-test.md`) | Finds what our own tests repeat |
| 0.16.0 | Structure and documents (group 7), faults of the blind test, error-code box, smallest size for duplicates, hardware advice | Splitting Clean up first makes the next step safer; the advice needs days of measuring, so it starts early |
| 0.17.0 | "Check first" places and old downloads, map view, Store apps and scheduled tasks in Startup apps, polish (group 8) | New kinds of removal only on the tidied and blind-tested base |
| 0.17.1 | Very large places in the holding area (HLD-12), ways judged in the review (WAY-09), warning when every copy is ticked (DUP-11), faults of the second blind test | From the owner's test of 0.17.0 |
| Second blind test | The same test on 0.17.0, its faults fixed in 0.17.x | The removal of new places is new risk |
| 1.0.0 | Number and user notes only, public straight away (D-062) | |

Replaces the order of D-012/D-015: the status checks move from 0.1 to 0.2, and the error-code box from 0.3-with-actions
to 0.3-look-only. All of them still come before any action.

Progress: 0.0.1 done (passed 2026-12-07); 0.1 released 2026-12-08; 0.2 released 2026-12-10; 0.3 and 0.4 built together as 0.3.0 (D-033), released 2026-12-10. The version number 0.4.0 is used for the new look (glass, tile logos, D-039) with the 0.3.1 fixes; the "Watch" features of the 0.4 row shipped in 0.3.0.

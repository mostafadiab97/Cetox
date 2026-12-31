# Requirements (draft 1, 2026-12-07)

Each item traces to a decision (D-, O-, P-) in decisions.md or a gap (G-) in analysis.md.

## Functional
| ID | Requirement | Trace |
| --- | --- | --- |
| FR-01 | Scan and show where disk space goes (map of folders, biggest files), per drive | D-004, G-01 |
| FR-02 | Show free space, warn early at a user-chosen level, keep a space history ("what grew") | D-005 |
| FR-03 | List startup apps for the user, with what each is and its impact | D-004 |
| FR-04 | Show heavy background apps (CPU, memory) right now | D-004 |
| FR-05 | Show disk health (healthy/warning; details where rights allow) | D-004 |
| FR-06 | Show uptime, pending restart, crash history, battery health, antivirus status | D-007 |
| FR-07 | Honest hardware advice (too little RAM, slow or worn drive) | D-007 |
| FR-08 | Find cleanable items: temp, browser/app/cloud caches, Windows leftovers, old drivers | D-004, G-06 |
| FR-09 | Explain every item in plain words with a risk level; no single health score | G-03 |
| FR-10 | Sequence: scan → report → user approves → act | D-008 |
| FR-11 | On delete, user chooses: permanent / Recycle Bin / holding area (any existing drive); default pre-selected, remember choice | O-004, P-001 |
| FR-12 | Holding area: restore any item, auto-purge after a chosen period, log of every action | O-004, G-02 |
| FR-13 | Measure and show space actually freed (hardlinks and cloud placeholders counted correctly) | G-04 |
| FR-14 | Turn off/on startup apps and stop background apps, with undo | D-004 |
| FR-15 | Duplicate files, big old files, leftovers of uninstalled apps | G-01 |
| FR-16 | Admin-only items shown and explained; one Windows elevation prompt per approved batch; credentials never seen or stored; "report for IT" | D-006, D-008 |
| FR-17 | Windows extras: official switches only, with undo; organization-locked settings untouched | O-005 |
| FR-18 | Copyable report and in-product self-test with "Copy results" | rules §4 |
| FR-19 | Problems Windows recorded, from event logs, in plain words: TPM and sign-in errors, disk errors, unexpected shutdowns, blue screens, app crashes and freezes, failed updates | D-014 |
| FR-20 | Status checks: security (TPM, Secure Boot, BitLocker, antivirus, firewall), updates (last success, failures, pending restart, Windows version support), sign-in and network (company join, clock sync, DNS/proxy/VPN reach, Wi-Fi), devices (driver problems, stuck print queue). Says when a detail needs admin | D-014 |
| FR-21 | "Explain this error code": plain meaning and next steps, offline (Windows' own messages plus a built-in list of common codes) | D-014 |
| FR-22 | Ticket-ready report: one button copies a summary for IT | D-014 |

## Non-functional
| ID | Requirement | Trace |
| --- | --- | --- |
| NFR-01 | Windows 10 and 11; per-user install and portable exe; useful without admin | O-003, D-006 |
| NFR-02 | Never lose user data: nothing deleted without approval; atomic writes; every action logged | rules §2 |
| NFR-03 | No telemetry, no network except update check the user allows; reports stay local | P-002, D-009 |
| NFR-04 | No personal data (PC, user, paths) in the repository | P-002 |
| NFR-05 | Only free, permissive-licence dependencies | D-010 |
| NFR-06 | Accessible (keyboard, screen reader, contrast, light/dark), checked automatically | G-10 |
| NFR-07 | English first; all text in one file per language; right-to-left ready | O-007 |
| NFR-08 | Scan ~1 million files on a ~500 GB SSD fast. Target: at most 10 minutes on the CI machine (1.2 million files took about 7); CI fails above it on `main` | D-011 |
| NFR-09 | No ads, no scare messages, no upsell, no background work unless the user turns it on | D-003 |

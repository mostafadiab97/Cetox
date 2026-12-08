# Tool record schema (one JSON object per tool)

Write a JSON array to research/raw/<category>.json. Fields:

- name: product name
- vendor: company or project
- category: one of A_allinone_commercial | B_free_opensource_debloat | C_disk_analyzer_duplicates | D_uninstall_startup_driver_registry_privacy | E_desktop_organizer_crossplatform
- platforms: e.g. "Windows", "Windows, macOS"
- status: "active" | "slow" (no update >1y) | "discontinued" ; plus last known version/year if found, e.g. "active (v6.30, 2026)"
- price: "free" | "freemium" | "paid" | "free+ads" ; plus price, e.g. "freemium; Pro $29.95/yr"
- licence: e.g. "proprietary", "GPL-3.0", "MIT"
- open_source: true/false
- features: array of codes from the vocabulary below (only those it actually has)
- other_features: short free text for anything notable not in the vocabulary
- strengths: 1-2 short sentences, your own words
- complaints: 1-2 short sentences of real user/reviewer complaints, your own words (upselling, nagware, bundleware, false "problems found", broke something, telemetry, slow, etc.)
- incidents: notable controversies, security/privacy incidents, regulator actions; "" if none known
- url: official site
- sources: array of 1-3 URLs you actually used

Feature vocabulary (codes):
JUNK temp/cache/junk files | BROWSER browser data | REGISTRY registry cleaner | STARTUP startup manager |
UNINSTALL uninstaller with leftover scan | BULKUNINSTALL batch uninstall | DUPES duplicate files | SIMILARPHOTOS similar images |
TREEMAP visual disk usage map | LARGEFILES large/old file finder | EMPTYFOLDERS empty folders/files | DRIVERS driver updater/cleanup |
SWUPDATE software updater | PRIVACY telemetry/privacy tweaks | DEBLOAT remove built-in apps | SERVICES service manager |
CONTEXTMENU context menu editor | WINUPDATE Windows update/WinSxS/component cleanup | SCHEDULE scheduled/automatic cleaning |
MONITOR real-time/tray monitor | RAM memory "optimizer" | GAMEBOOST game mode | SHRED file shredder/free-space wipe |
DEFRAG defrag/TRIM | HEALTHSCORE "PC health" score/scan | RESTOREPOINT backup/restore point before changes | UNDO undo of cleaning |
PORTABLE portable version | CLI command line | DESKTOPORG desktop icon organizer/fences | FOLDERRULES rule-based auto-organizing of folders (e.g. Downloads) |
CLOUD cloud storage cleanup | AI AI/smart suggestions | MALWARE antivirus/malware scan | NETWORK network/internet "booster" |
TWEAKS UI/system tweaks | DRYRUN preview before deleting | EXCLUDE exclusions/whitelist | ACCESS accessibility noted | LOCALIZED many languages

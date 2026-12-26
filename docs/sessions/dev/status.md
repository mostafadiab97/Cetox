# dev — status
Updated: 2026-12-26 · Chat: Dev team (code, tests, CI, releases)
## State
**0.13.0 is built from `main` (`99e08e9`, run 52004904209: build green) and waits for the owner's approval click on the
`release` job; it is not out yet.** 0.14.0 is under way on `v0.14`, not handed over.
**Stopped here because the owner is needed (rule 2b).**
## Needs the owner
1. **Approve the waiting release:** the run 52004904209 → "Review deployments" → tick `release` → "Approve and deploy".
2. Afterwards, switching on the guard (steps below), once it is on `main`.
## Please keep `main` still until 0.13.0 is out
The release step of 0.13.0 does not name its commit, so the tag would point at whatever is newest on `main` at that
moment. For this reason the guard (85) is **not on `main` yet**. From 0.14.0 on, the step names its commit.
## Done on `v0.14`
- **84 (79) File check** `tools/check-agent-files.mjs`: approved list by SHA-256, plus fixed rules that hold whatever the
  list says (hook kinds, only our scripts in `.claude/hooks/`, no unknown keys, three workflow names, no package manifests,
  no build files that run something). Every build, and daily on every branch with the script and list of `main`. Tests:
  each fixed rule with its hash on the list still fails. All 28 branches scanned: clean. Limits in `docs/SECURITY.md`.
- **80 Guard** `.claude/hooks/never-do.mjs` with tests, switched off; `CLAUDE.md` says "not active". It reads the words of
  a command: a script file that does the same is not seen.
- **81** All GitHub actions pinned to full commits; a test keeps it so.
- **83** "1 files": 20 or so texts had the slip; one helper writes all counts now, and a test calls every text with one.
- **Data safety, second review:** all topics of the first table are coded and tested (recovery after a crash, unreadable
  lists, OneDrive folders, short-name folders, long paths, big old files in OneDrive no longer counted by Look).
- Files in use are tried again together at the end (1,000 locked files: two short waits, not 2,000).
## Evidence
- `52fa6be`, run 52007520654: green (975 unit, 107 Windows, 29 + 29 screen tests, performance, package).
- Not checked: the daily run on every branch on GitHub itself (needs the file on `main`; run here by hand), the guard inside
  a real chat (tested as a program with the hook's input), a real crash. No helper review of 0.14.0 yet.
## 85: resume here
1. When 0.13.0 is out: put these files of `v0.14` on `main` in one commit marked to skip CI: `.claude`, `tools`, `.github`,
   `docs/SECURITY.md`, `docs/process/never-do-guard.md`, `CLAUDE.md`. Then start "Daily privacy check" by hand and read it.
2. The owner's steps (also in `docs/process/never-do-guard.md`, with the exact text to paste): on GitHub, branch `main`,
   Add file → Create new file → name `.claude/settings.json` → paste the text → Commit changes. Test: ask a new chat to run
   `git push --force --dry-run`; it must say the guard refused it.
## Changes on GitHub
- `v0.14` pushed (with `main` merged in); `sessions`: this status. Nothing on `main`; no releases, tags, settings or
  visibility changes. GitHub answers pushes with "this repository moved" to the spelling `Cetox` (capital C); it still works.
## Inbox items handled
- [x] 2026-12-26 79, 80, 81, 83, 84: done on `v0.14`. 82: `main` merged, 0.14.0 going on.
- [ ] 2026-12-26 85: ready, waits for the release of 0.13.0 (above).
- [x] 2026-12-26 70, 71, 72, 73, 74, 75, 76, 77: done in 0.13.0 (above).
- [x] 2026-12-26 78: 1–5 done (0.13.0 handed over, not published); 0.14.0 started after it.
- [x] 2026-12-22 61–69 and Q60 A: done in 0.13.0. 2026-12-21 51–60: done in 0.12.0 and 0.13.0.
- [x] Everything older: done (0.4.0 to 0.11.0; details in this file's history).
## Next
- After 85: the 0.14.0 speed and test table and the "also" table of `docs/reviews/2026-12-21-closeout-plan.md`, then helper
  review, release files, hand-over (not published). A fresh Dev chat can start from this file.

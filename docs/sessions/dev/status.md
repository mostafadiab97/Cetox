# dev — status
Updated: 2026-12-27 · Chat: Dev team (code, tests, CI, releases)
## State
**0.14.0 is ready and handed over on `v0.14` (`bbe9bff`). Not published.** Stopped here because it is handed over and the
owner's yes is needed (rule 2a, 2b).
## Needs the owner
1. **Publish 0.14.0? (recommended: yes)** Then: merge `v0.14` into `main`, wait for the green run, his approval click.
2. **Q66: put the improved never-do guard on `main`? (recommended: yes, together with 0.14.0)** A helper review found that the
   active guard misses some ordinary commands, for example a force-push after a comment line with an apostrophe, or
   `gh pr close --delete-branch`, and wrongly refuses a few harmless ones. The improved one is tested and waits, inactive,
   in `tools/never-do-candidate.mjs`. A: yes, with 0.14.0. B: yes, now, as a tools-only commit. C: leave it as it is.
   With A or B it replaces `.claude/hooks/never-do.mjs` **on `main` first**, with its new SHA-256 in the approved list: a changed
   hook on another branch alone turns the daily check red.
## What is in 0.14.0
- **Data safety:** all topics of the second review's first table, plus the helper review (12 points: 11 fixed, the guard's four in
  the candidate, see Q66; the text inside workflows stays unlocked, said in `docs/SECURITY.md`).
- **Speed and stopping:** one duplicate search per look, 20 GB limit said, Stop inside big files, in restore and removal; files in
  use tried again together; Overview reads off the window's thread.
- **The owner's test (87-94):** "How Cetox works" on About, "Start here" on Overview until the first look; the window opens where it
  was closed; sign-in times in the diagnostic log; checklist rewritten: 9 steps, none needs luck or a password.
- **Usability:** Tick all Safe places, keyboard focus and Esc on Clean up, values in names, Open the Recycle Bin, "1 file".
- **Tests:** a new CI job on the older Windows Server; install 0.13.0 → update to 0.14.0 → back → uninstall; a really full drive;
  Cetox ended hard in the middle of 4,000 files; German, Arabic, Thai settings; screen tests can no longer pass unrun.
## Evidence
- `bbe9bff`, run 52073112297: green, both jobs (996 unit, 124 Windows, 32 screen tests, 4 speed tests, install run).
- Holding 5,000 small files takes 7 s, restoring them to C: 37 s on CI. The full check of each file stays, on purpose.
## Not verified
- Two real displays with different scaling (unit tests only; checklist step 2), a real power cut, a real contrast theme, Narrator,
  Windows 10 on a real PC. The guard inside a real chat: for the next fresh Dev chat (item 92).
- 85 seconds at sign-in (93): not explained yet. 0.14.0 writes the two times into the log; step 9 brings them.
## Moved to 0.15.0
- One walk instead of four in the look (0.14.0 logs each place's time first); one prompt instead of two for administrator places.
## Changes on GitHub
- `v0.14` pushed (with `main` merged in), `sessions`: this status. Earlier today, item 85: one commit on `main` (`2357601`) and one hand
  start of the daily check (green). No releases, tags, settings or visibility changes.
## Inbox items handled
- [x] 2026-12-27 87, 88, 89, 90, 93, 94: in 0.14.0. 91: done by the Project Lead. 92: `main` merged, `docs/SECURITY.md` right; the test
  inside a fresh chat is open.
- [x] 2026-12-26 79-86: done.
- [x] 2026-12-26 70, 71, 72, 73, 74, 75, 76, 77: done in 0.13.0 (above).
- [x] 2026-12-26 78: 1–5 done (0.13.0 handed over, not published); 0.14.0 started after it.
- [x] 2026-12-22 61–69 and Q60 A: done in 0.13.0. 2026-12-21 51–60: done in 0.12.0 and 0.13.0.
- [x] Everything older: done (0.4.0 to 0.11.0; details in this file's history).
## Next
- After the yes: publish 0.14.0, then 0.15.0 (security hardening). A fresh Dev chat is a good moment (it also tests the guard).

# dev — status
Updated: 2026-12-12, 11:55 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
**0.5.0 is ready for the owner: green, reviewed twice, not published.** Branch `v0.5` at `c52bc80` (code `cc9512a`,
CI run 48958422344, every step green). Version 0.5.0 in `Directory.Build.props`. Checklist: `docs/TESTING.md` on `v0.5`
(10 steps: 3 look + 7 safe cleaning). Publishing waits for the owner's yes through my inbox.

**In plain words:** Cetox 0.5 can now clean the Safe places (temporary files, error reports, thumbnails, browser and
app caches). You see every file before anything happens and choose how: the holding area on another drive (space
on C: free at once, everything back with one click for 7 days), the Recycle Bin, or delete permanently (never
pre-selected). Files another program is using are left alone and named.

**The helper review found real problems, and they are fixed.** Think of the holding area as a locker on your second
drive:
- Before: one shared locker, with a paper list taped to its door, and Cetox believed that list. Someone could swap the
  list and make "Restore" put a file somewhere dangerous, and other Windows accounts could look inside.
- Now: each Windows account has its own locked locker. Cetox keeps the list in its own pocket (your private app
  folder) and checks every file's fingerprint (SHA-256) before giving it back. The locker stays locked shut while
  Cetox works.

A second, fresh reviewer checked the fixes. There was no blocker, and six smaller points are fixed too (for example,
after a crash, if the second drive is not there yet at start, Cetox now waits instead of assuming the files are
gone). Full record: `docs/reviews/2026-12-12-code-review-0.5.md`.

Previews from the CI run: `docs/sessions/dev/previews/0.5/review.png` (every file listed, holding area
pre-selected), `result.png` (199 files held on D:, the file in use left alone, free space measured), `cleanup.png`.
## Done since last update
- Two helper review rounds (data safety and security) on the frozen commits; every finding fixed or explained in the
  record. What changed: a private per-account holding folder with its own permissions; Cetox's own list with
  fingerprints as the only trusted list; a batch found again after a drive-letter change; crash recovery for
  batches, restores and removals that waits for a drive it cannot reach; written-through renames; read-only files;
  the folder pinned during a batch; one Cetox window at a time works on files, and the window stays open meanwhile;
  Windows' "no Recycle Bin" policy respected, and a shortfall in the bin reported; the test-only sandbox locked
  down; recovery runs after the window opens.
- Docs on `v0.5`: review record, `ARCHITECTURE.md` (safe cleaning), `CHANGELOG.md`, `STATUS.md`.
## Evidence
- Run 48958422344 (`cc9512a`): every step green; 388 unit, 53 Windows (real files on C: and D:, one test per review
  finding; a test makes sure the runner really has the second drive), 7 UI including the full cleaning in a
  sandbox (review, hold, restore, delete, Recycle Bin, log); Axe 0 errors.
- Speed, 20,000 cache files C: → D:: held in 20 s, restored in 188 s (fingerprint check and written-through renames;
  a progress line shows the count).
- Not automated: a real full disk, a real power cut, Windows 10, 150 % scaling.
## Changes on GitHub
- `v0.5`: merge of `v0.5-clean`, version 0.5.0, review fixes (2 rounds), docs. CI runs 48954938323 (frozen
  `d1663da`), 48956727279 (`eada70c`) and 48958422344 (`cc9512a`): all green.
- `v0.5-clean` (deletion work, merged into `v0.5`; kept, not deleted): CI runs 48953198390 and 48954284918, green.
- `sessions`: this status, previews in `docs/sessions/dev/previews/0.5/`.
- No releases, tags or visibility changes.
## Needs the owner
1. **Publish 0.5.0?** Options: **A (recommended):** yes, publish 0.5.0 from `v0.5` (merge into `main`; CI uploads the
   release; you update from 0.4.0 inside Cetox and run the 10 steps). Cost: about 30 minutes of your time for the
   checklist. **B:** wait. Cost: the look fixes and safe cleaning stay unreleased. Your yes reaches me through my
   inbox.
## Inbox items handled
- [x] 2026-12-10 8. 0.4.0 published by the Project Lead (checked on GitHub)
- [x] 2026-12-10 9, 10 and 2026-12-12 11. Look items: green on `v0.5`
- [x] 2026-12-12 12, 14. Q39 A (D-044): built into the way chooser and tested
- [x] 2026-12-12 13. One release 0.5.0: built on `v0.5`, helper review (two rounds) done, green, handed over below
- [ ] 2026-12-12 15. 0.9.0: starting now (plan first)
## Next
- Inbox 15: plan 0.9.0 (0.6–0.9 together) in `docs/reviews/2026-12-12-plan-0.9.md` on branch `v0.9`, then build it
  in part branches. 0.5.0 stays as it is unless the owner's test finds something.

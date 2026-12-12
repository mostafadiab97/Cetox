# dev — status
Updated: 2026-12-12, 11:20 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
0.5.0 frozen at `d1663da` on `v0.5`; CI green (run 48954938323). The cold helper review (data safety + security)
found **2 blockers** and several should-fix points, all in the holding area and the file moves. **Not handed over.**
Fixing now on `v0.5`, then a second review round. Nothing published.

**In plain words:** the holding area trusted a list file (`manifest.json`) lying on the other drive. A crafted list on
a USB stick or a shared drive could have made "Restore" put a file anywhere, for example a program into the Startup
folder. And other Windows accounts on the same PC could read the held files (browser caches, crash dumps). Fix: Cetox
keeps its own list in the user's private app folder and checks every path against it; each Windows account gets its own
locked holding folder (only that account, the system and administrators can open it); held files are checked by a
fingerprint (SHA-256) before they are put back.
## Done since last update
- **Windows layer:** file operations (exclusive open without following links; checks and delete through the same
  handle; holding area copy → read back → SHA-256 compare → delete original), Recycle Bin (shell's own delete with a
  warning before any permanent delete; room checked first), holding store (manifest, restore with keep-both/skip,
  remove, crash recovery at start), action log file, protected folders from Windows' known folders, drives (USB disks
  that call themselves fixed never hold).
- **Screens:** tick boxes on Safe places, Review with every file (save as text), the three ways with pre-selection and
  its reason, open apps named, an action button that says what it does, progress with Stop, result with what was done
  and left alone and the measured free space, Restore for the batch; Holding area section (Restore, Remove now with a
  question first, keep-both/skip, expired list removed with one click); log shown inside Cetox; Overview card for due
  batches; About: days kept.
- **Found by the real-file tests and fixed:** reading the source through a stream closed its handle before the delete
  (would have kept two copies; now read through the handle); an unexpected error now fails that file and leaves the
  rest of the batch alone. Also found: tick boxes changed by keyboard or screen reader did not enable Review (now
  they do); a colon in a CI step name broke the workflow once.
- **Speed (runner):** 20,000 cache files held C: → D: in 32 s; restore took 260 s, now without write-through and with a
  progress line (re-measuring in the current run).
## Evidence
- Run 48953198390 (`a84f7e9`): every step green; 370 unit, 31 Windows (real files on C: and D:), 7 UI including the
  full cleaning in a sandbox: 200 files listed (not the fresh one), 199 held on D:, the file held open by "another
  program" left alone, restore, delete, Recycle Bin and the log all checked on the disk; Axe 0 errors on the new
  screens.
- Not automated: a real full disk (tested with fakes and Windows' error codes), Windows 10, 150 % scaling.
## Changes on GitHub
- `v0.5`: 5 pushes today (merge of `main`, the failing test first, the look items, two fixes). CI runs 48948599995
  (failed on purpose: the test before the fix), 48949049858 and 48949606384 (failed, fixed), 48950106260 (green).
- New branch `v0.5-clean` for the deletion work (3 pushes; its pushes start no CI, Core tests run here).
- `sessions`: this status, `docs/sessions/dev/previews/0.5/`.
## Needs the owner
- Nothing now. **Owner's answer in the Dev chat (10:18), for the Project Lead to record:** B: one release 0.5.0 as
  decided (D-045), no 0.4.1; "take your time, I don't want a defective tool quickly, I would rather wait for a stable
  one". The look items wait on `v0.5` for the deletion work.
## Inbox items handled
- [x] 2026-12-10 8. 0.4.0 published by the Project Lead (checked on GitHub)
- [x] 2026-12-10 9, 10 and 2026-12-12 11. Look items: green on `v0.5`
- [x] 2026-12-12 12, 14. Q39 A (D-044): built into the way chooser and tested
- [ ] 2026-12-12 13. One release 0.5.0: deletion work in progress on `v0.5-clean`; see the question above
- [ ] 2026-12-12 15. 0.9.0: after 0.5.0 is green and handed over
## Next
- Windows tests for the file operations on the runner (C: and D:), Recycle Bin, holding store with restore and
  expiry, action log store; then the review sheet, progress, result card and holding-area section; sandbox
  end-to-end and performance test; then the cold helper review with a security reviewer.

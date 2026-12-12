# dev — status
Updated: 2026-12-12, 11:35 (Cairo) · Chat: Dev team (code, tests, CI, releases)
## State
0.5.0 review fixes are in and green on `v0.5` (`eada70c`, run 48956727279; docs `aa1d0af`). A second cold review of
the fixes is running. After it: fix anything it finds, re-check CI, hand over. **Not handed over yet; nothing
published.**

**In plain words, what changed after the review:** the holding area was like a shared locker with a paper list taped
to the door, and Cetox believed the list. Now each Windows account has its own locked locker, Cetox keeps the list
in its own pocket (the user's private app folder), and it checks each item's fingerprint before handing it back.
Full record: `docs/reviews/2026-12-12-code-review-0.5.md` on `v0.5`.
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
- Run 48956727279 (`eada70c`): every step green; 388 unit, 47 Windows (real files on C: and D:, one test per review
  finding), 7 UI including the full cleaning in a sandbox; Axe 0 errors.
- Speed, 20,000 cache files C: → D:: held in 24 s, restored in 192 s (with fingerprint check and written-through
  renames; a progress line shows the count).
- Not automated: a real full disk, a real power cut, Windows 10, 150 % scaling.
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

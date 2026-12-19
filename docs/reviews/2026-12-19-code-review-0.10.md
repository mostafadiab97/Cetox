# Code review 0.10.0 (cold helper review, 2026-12-19)

A helper that had not seen the work read `v0.10` at `6e45907` (diff from `39ce351`, about 1,400 lines): the standard
account path of the administrator helper (D-056), duplicates, the Example PC mode, the PDF report, the selection bar,
leftovers and animations. Code read only. No blockers.

| # | Severity | Finding | Fix |
| --- | --- | --- | --- |
| 1 | Should-fix | Example PC: admin places could be ticked and start the real prompt, listing this PC | Admin places left out in that mode; admin review refused there |
| 2 | Should-fix | Example PC: recovery and the sign-in repair still ran; real batches and log shown | Skipped in that mode; holding list and log empty |
| 3 | Should-fix | Animations: Undo after off→on restored the oldest state | Undo restores the state just before the change |
| 4 | Should-fix | Program leftovers on a standard account refused only after two prompts | Said before any prompt, with the note for IT |
| 5 | Should-fix | The new pipe permissions were not run by any test | Pipe made in one method; test of owner, entries, one instance and the owner check |
| 6 | Should-fix | Per-user install: on a standard account the administrator's password runs files that account can change | Recorded as an accepted risk in `docs/SECURITY.md` (for D-056) |
| 7 | Should-fix | Many selected places could push Review out of the bar | The selected list scrolls (max height) |
| 8 | Nit | Focus lost after the last untick | Focus moves to Look |
| 9 | Nit | A partly failed animation change stayed half done | Put back whole; the first failure's reason |
| 10 | Nit | A group whose only removable copy is the kept one could not be reviewed | Groups count for the review and the place |
| 11 | Nit | A duplicate ticked also as a big old file could lose its "copy that stays" | The duplicate's entry wins |
| 12 | Nit | PDF: check mark glyph; a failed save left a half file | Printed as "+"; file removed on failure |

Checked and sound (reviewer): pipe trust (owner cannot be forged by another user; one instance; SID from the command
line only makes the helper stricter); nothing written into the administrator's account; duplicates' "exactly one copy
stays"; every Example PC action path refused by the log rule; PDF privacy; leftovers per-folder handling; scroll restore.

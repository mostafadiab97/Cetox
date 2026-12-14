# Code review 0.9.0 (cold helper review, 2026-12-14)

A helper that had not seen the work read the frozen `v0.9` (`11a81e8`, diff from `465eeab`, about 3,200 lines) for data
safety, the security of the administrator helper, correctness and the Windows settings page. Code read only; no
web access (points on Windows behaviour marked "needs confirming").

| # | Severity | Finding | Fix (`v0.9-fixes`) |
| --- | --- | --- | --- |
| 1 | Blocker | Duplicates were planned with the write time only; a copy (newer creation time) was then "changed since the review" and never removed | The later of written and created, as everywhere; Windows test with a copy's times |
| 2 | Should-fix | Program Files leftovers are moved to the Recycle Bin by path; a folder normal programs can change could get a link swapped in | Only folders whose owner and change rights are SYSTEM, Administrators or TrustedInstaller are offered (checked again by the helper); test |
| 3 | Should-fix | Leftovers to a too-small Recycle Bin could be purged or deleted | Room checked in the review and by the helper (plan refused) |
| 4 | Should-fix | Report for IT failed for old drivers and Program Files leftovers | Lines from what the look found |
| 5 | Should-fix | An admin review changed the remembered way | Skipped for admin reviews |
| 6 | Should-fix | Per-user install: the helper's folder can be changed by programs running as the user | Accepted risk, written in `docs/SECURITY.md`; the helper also refuses to run from %TEMP% |
| 7 | Should-fix | Velopack started before the helper branch (could apply an update elevated) | Helper branch first |
| 8 | Should-fix | Power-mode numbers mapped wrongly (aliases share values) | Documented original numbers; test |
| 9 | Nit | Power-mode callback could throw after the wait | Event not disposed; callback cannot throw |
| 10 | Nit | The kept copy was checked for existence only | Also its size; test |
| 11 | Nit | "Leftovers never permanent" only in the screen | Also refused by the runner; test. "Remove now" on a held batch stays the user's choice |
| 12 | Nit | Notes of a previous review shown in an admin review | Cleared |
| 13 | Nit | Any tips policy value counts as "set by your organization" | Kept on purpose: a policy value means the organization manages it |
| 14 | Nit | Pipe hardening | Opened for identification only |
| 15 | Nit | Windows settings page: reload without guard; change on the window's thread | Guarded; change off the window's thread |

Checked and sound (reviewer): the helper's allow-list, hash binding and handle-based deletion (links, hard links and
swaps in Windows' temporary folder cannot redirect a delete); every other helper job finds its targets again itself;
pipe name, hash and owner checks; nothing else runs elevated; the personal-folder rule; duplicates' kept copy; the
review flags reset at every review; Windows settings signatures; holding-area keep days.

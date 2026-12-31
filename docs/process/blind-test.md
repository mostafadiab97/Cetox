# Blind test

A finished version is tested by someone who sees the product and the requirements, never the code (D-079). Tests written by whoever
knows the code repeat its mistakes.

## Setup

- A repository of its own, `<owner>/cetox-blind-test`, **private** (it may describe faults nobody has fixed yet), made by the owner.
  It has no copy of Cetox's code.
- A new **Claude Code** session (not a normal chat) that starts with that repository chosen, on **another model** than the one that writes Cetox.
- Windows comes from GitHub's own machines (`windows-latest`) in that repository. No real PC, no real person's files.

## What the tester may read

- `docs/design/requirements.md` of Cetox, the public website, the user notes of the release, and the installed program itself.
- Nothing else of the Cetox repository: no `src/`, no `tests/`, no reviews, no change log, no issues, no commits. Anything seen by
  accident is written into the report.

## Order of work

1. The ten "must never happen" entries, each tried in at least three ways, one of them as fast as a quick person clicks.
2. The entries marked **O**, then **T**. For each: passed, failed, could not be tested (why), or unclear requirement.
3. Free exploring for an hour: odd names, many files, full drives, two windows, Stop at bad moments, ending Cetox hard.

Rules: install the published `Cetox-win-Setup.exe`; check results on the disk, in the Recycle Bin and in Windows' own settings, not by
what Cetox says; no wait is added to make a test pass without saying so; a fault seen once stays open until its cause is known.

## Result

`REPORT.md` in that repository: faults first, most serious first, each with the entry's ID, the steps, what was expected, what
happened and a picture. Then the entries nobody could test. The Project Lead checks each fault, asks the Dev team for a test that
fails first, then the fix. The same blind test runs again on the fixed version.

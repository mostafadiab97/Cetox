# Security

Cetox removes, moves and restores files and changes startup settings, so we take its safety seriously. This page
says how releases are made, what the update checks, what it does not check yet, and how to report a problem.

## How a release is made

1. Every change is built and tested on a clean Windows machine by GitHub Actions (`.github/workflows/ci.yml`). This
   covers unit tests, tests on real files, screen tests with an accessibility check, and a privacy check.
2. The owner installs the release candidate on his own PC and goes through its checklist (`docs/TESTING.md`).
3. Only after the owner's yes is the version merged into `main`. The release job then **waits for the owner's
   approval click on GitHub** (environment `release`, the owner as required reviewer) before anything is uploaded.
4. Published releases are not changed afterwards. A fix is always a new version.

## What the update checks

- Cetox goes online in two cases only, both your choice: it looks for a new version on GitHub when you ask (or at
  start, if you chose that), and "Check network" on Windows status opens Microsoft's test page. Nothing about you or
  your PC is sent in either case.
- **Nothing is downloaded before you press "Update and restart", and nothing is installed when Cetox closes.**
- Before you press it, Cetox shows what is new in that version (the notes published with it).
- Cetox never installs an older version without asking a separate question first.
- The download is checked against the size and SHA checksum published with the release (Velopack) before it is
  installed.

## What stays on your PC after uninstalling

- The settings (`%APPDATA%\Cetox`), files still held (`<drive>:\Cetox Holding`) and a copy of the action log
  (`%LOCALAPPDATA%\Cetox history`), so a new installation can still show and restore what Cetox did. The log holds the
  full paths of the files Cetox removed, on this PC only. Delete these folders to remove them; restore held files first.

## Files that tools run by themselves

AI tools and editors run or load some files as soon as a folder is opened (`.claude/`, `.vscode/`, `AGENTS.md` and
similar); worms plant such files with stolen sign-ins. `tools/check-agent-files.mjs` fails when one is new, changed or
missing against the list of approved fingerprints, on every build and once a day on every branch, always with the
script and the list of `main`. Some rules hold whatever the list says: a settings file may only start our own scripts in
`.claude/hooks/`, no workflow outside the three we have, no package manifest or build file that runs something of its
own, no package we do not use. The text inside the three workflows is not locked (they change with the work): a changed
workflow is seen in the history only. **It warns after a push; it does not stop one,** and someone who can push to `main` can also change the script and
the list: such a change is visible in the history. A commit marked to skip CI is first seen by the daily run.
If it fails and nobody made the change on purpose: open nothing in the folder, change the GitHub password, end all
GitHub sessions and remove unknown keys and tokens, then restore the file from an older version.

## What it does not do yet

- **No Windows code signing.** Cetox's program files are not signed with a paid code-signing certificate, so Windows
  SmartScreen may warn when you install it. Free signing for open-source projects needs a licence Cetox does not use
  (decision D-049).
- **No signature of our own.** A signature only the owner's PC could make was designed, but not built (decision
  D-053). Updates are protected by the approval click on GitHub and the checks above. If the GitHub account were
  taken over, a false update could be published, so the account should keep two-step sign-in switched on.

## What Cetox never does

- It never asks for, sees or stores a password. Admin actions go through Windows' own prompt, once per batch you
  approved.
- It never starts cmd or PowerShell, never copies itself and never runs from the temporary folder.
- It sends nothing about you or your PC anywhere. The report and the logs stay on your PC until you copy them
  yourself; the diagnostic copy shortens paths and hides file names, your user name and the PC name.
- It never removes a file you have not seen listed and approved, and it logs every file it removes.

## The administrator helper (0.9.0)

- Admin actions run in Cetox's own program file, started with Windows' prompt for one job, without a window. It writes
  nothing to disk itself: it talks to the Cetox window through a private pipe, and the window writes the log.
- It accepts only the list you approved (its SHA-256 is on its command line) and only places in a fixed list built
  into Cetox; old drivers, Program Files leftovers and startup entries are looked up again by the helper itself.
  Windows' own files are deleted through the file handle Cetox checked, so a link swapped in cannot redirect it;
  Program Files leftovers are offered only when no normal program can change the folder.
- **Accepted risk:** Cetox installs per user, so its program folder can be changed by any program running as you. A
  harmful program already running as you could change Cetox's files and wait until you approve Cetox's next Windows
  prompt. This is true of every program installed per user that asks for administrator rights. Only approve Windows'
  prompt right after you pressed a Cetox button that says Windows will ask.
- **Standard accounts (0.10.0, D-056):** there an administrator types their name and password into Windows' prompt,
  and the helper runs as that administrator. The same accepted risk then reaches further: a harmful program running
  on the standard account could change Cetox's files before the administrator approves. An administrator should
  approve only when the person at the PC just asked for it. The helper still accepts only the fixed list built into
  Cetox, answers only the pipe of the window that started it, and writes nothing into the administrator's account.

## Reporting a problem

Please report security problems privately via GitHub's **"Report a vulnerability"** button on the repository's
Security tab (switched on), not in a public issue. Tell us the Cetox version, what you did and what happened. You will get an
answer within a week. Please give us a reasonable time to fix the problem before you talk about it publicly.

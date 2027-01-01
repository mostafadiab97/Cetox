# Security

Cetox removes, moves and restores files and changes startup settings, so we take its safety seriously. This page
says how releases are made, what the update checks, what it does not check yet, and how to report a problem.

## How a release is made

1. Every change is built and tested on a clean Windows machine by GitHub Actions (`.github/workflows/ci.yml`). This
   covers unit tests, tests on real files, screen tests with an accessibility check, a privacy check, and an install,
   update, go-back and uninstall run.
2. After the owner's yes, the version is merged into `main` and built and tested again. The release job then **waits for
   the owner's approval click on GitHub** (environment `release`, the owner as required reviewer) before anything is
   uploaded. The release's tag must name the commit it was built from, or the job fails.
3. **The owner tries a version on his own PC after it is published,** by updating to it and going through its checklist
   (`docs/TESTING.md`). Before publishing it has been tested by machines only. What he finds is fixed in a new version.
4. Published releases cannot be changed afterwards (GitHub's immutable releases).

## What is inside

- Every library, also one that another library brings along, has a fixed version and a fingerprint of its content
  (`packages.lock.json`). The build stops when one differs, and when one has a known vulnerability. The actions of the
  build are fixed to exact commits. Two parts have no fingerprint of ours: Microsoft's .NET runtime, which follows the
  newest .NET 10 on GitHub's build machine, and the Velopack packing tool, which is fixed by version only.
- The libraries and their licences travel with the program (`THIRD-PARTY-NOTICES.txt`, **About** → **Licences**). A
  licence outside MIT, BSD, Apache-2.0 and ISC stops the build.

## What the update checks

- Cetox goes online in two cases only, both your choice: it looks for a new version on GitHub when you ask (or at
  start, if you chose that), and "Check network" on Windows status opens Microsoft's test page. Nothing about you or
  your PC is sent in either case.
- The update check is one question to GitHub about the newest release; Cetox gives up after 20 seconds and says so.
- Explaining an error code and the hardware advice send nothing. For the advice, Cetox keeps how full the memory was per day
  in a file on this PC, only while Cetox is open.
- **Nothing is downloaded before you press "Update and restart", and nothing is installed when Cetox closes.**
- Before you press it, Cetox shows what is new in that version (the notes published with it).
- Cetox never installs an older version without asking a separate question first.
- The download is checked against the size and SHA checksum published with the release (Velopack) before it is
  installed.

## What stays on your PC after uninstalling

- The settings (`%APPDATA%\Cetox`), files still held (`<drive>:\Cetox Holding`) and a copy of the action log
  (`%LOCALAPPDATA%\Cetox history`, with older files `actions.log.1`, `.2`, …), so a new installation can still show and restore what Cetox did. The log holds the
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

- It never asks for, sees or stores a password. Admin actions go through Windows' own prompt, once per cleaning: Windows
  asks, you see the list, and nothing goes before you press the button below it.
- It never starts cmd or PowerShell and never copies itself (`tools/check-no-scripts.mjs` checks the source for this at
  every build), and it refuses to ask for administrator rights when it runs from the temporary folder.
- It sends nothing about you or your PC anywhere. The report and the logs stay on your PC until you copy them
  yourself; the diagnostic copy shortens paths and hides your file names, your user name and the PC name
  (names inside Windows' and programs' own folders stay readable, so that a problem can be found).
- It never removes a file you have not seen listed and approved, and it logs every file it removes.
- A file that changed after the list was made stays. Cetox notices this by size and changed date: a program that writes other
  content of the same size and sets the old date again is not noticed. (The content of duplicates is compared again.)

## The administrator helper (0.9.0)

- Admin actions run in Cetox's own program file, started with Windows' prompt for one job, without a window. It writes
  nothing to disk itself: it talks to the Cetox window through a private pipe, and the window writes the log.
- **For files** (0.15.0) it makes the list itself, sends it to the window and waits. It then removes only files of its own
  list, unchanged in size and time, in places of a fixed list built into Cetox. **Back**, closing Cetox, or half an hour
  without an answer end it with nothing changed. So for the time you read the list, a Cetox process with administrator
  rights is waiting; it listens only to the window that started it.
- **For startup apps and old drivers** it gets the names with their SHA-256 on its command line and looks each one up again
  itself. The SHA-256 shows that the list did not change on the way. **It does not prove that you approved it.**
- The window talks only to the helper Windows started for it, not to another program that answers first.
  Windows' own files are deleted through the file handle Cetox checked, so a link swapped in cannot redirect it;
  Program Files leftovers are offered only when no normal program can change the folder.
- **Accepted risk:** a harmful program already running as you has two ways. It could change Cetox's files (Cetox installs
  per user, so its folder is yours) and wait for the next prompt you approve. Or it could start Cetox's helper itself, so
  that Windows shows a prompt for Cetox you did not ask for. In the second way the helper still does only what is on its
  fixed list: remove Windows' temporary files, update downloads and crash records, move a leftover program folder to the
  Recycle Bin, switch a startup app of all users off or on (also one of a security program), or remove a replaced driver. It
  cannot reach your own files. **Approve Windows' prompt only right after you pressed a Cetox button that says Windows
  will ask, and say No to one that comes by itself.**
- **Standard accounts (0.10.0, D-056):** there an administrator types their name and password into Windows' prompt,
  and the helper runs as that administrator. The same accepted risk then reaches further: a harmful program running
  on the standard account could change Cetox's files before the administrator approves. An administrator should
  approve only when the person at the PC just asked for it, and should stay until the cleaning is done or cancelled, since
  the prompt comes before the list. The helper still accepts only the fixed list built into Cetox, answers only the pipe of the window that started it, and writes nothing into the administrator's account.

## Reporting a problem

Please report security problems privately via GitHub's **"Report a vulnerability"** button on the repository's
Security tab (switched on), not in a public issue. Tell us the Cetox version, what you did and what happened. You will get an
answer within a week. Please give us a reasonable time to fix the problem before you talk about it publicly.

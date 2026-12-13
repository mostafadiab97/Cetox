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

- Cetox looks for a new version only when you ask, or at start if you chose that. It contacts GitHub only for this.
- **Nothing is downloaded before you press "Update and restart", and nothing is installed when Cetox closes.**
- Before you press it, Cetox shows what is new in that version (the notes published with it).
- Cetox never installs an older version without asking a separate question first.
- The download is checked against the size and SHA checksum published with the release (Velopack) before it is
  installed.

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
- It sends nothing anywhere. The report and the logs stay on your PC until you copy them yourself.
- It never removes a file you have not seen listed and approved, and it logs every file it removes.

## Reporting a problem

Please report security problems privately via GitHub's **"Report a vulnerability"** button on the repository's
Security tab, not in a public issue. Tell us the Cetox version, what you did and what happened. You will get an
answer within a week. Please give us a reasonable time to fix the problem before you talk about it publicly.

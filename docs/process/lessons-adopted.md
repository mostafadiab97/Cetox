# Lessons adopted from the owner's earlier project (reqochet)

Read on 2026-12-07, read-only, from the earlier project's `CLAUDE.md`, `docs/process/lessons.md`, `docs/PITFALLS.md`
and `docs/AGENT-WORKFLOW.md`. Each row says what happened there and what we do here from day one.

## Specific to a cleanup tool

| # | There | Here |
| --- | --- | --- |
| L-01 | An antivirus flagged a script that copied itself to `%TEMP%` and started an `.exe`, even inside Git history | Our tool deletes files, lists processes and changes startup entries, which antivirus heuristics also watch. Never copy ourselves, never run from `%TEMP%`, never start `cmd`/`powershell`, use documented Windows APIs only; no `.bat`/`.ps1` in any repository (check in CI). First build is a smoke test on the test PC (antivirus, SmartScreen, per-user install rules) before real features |
| L-02 | Security software on the test PC slowed processes the app started; CI numbers did not match | Antivirus scans every file we open, so scans on the test PC may be much slower than CI. Speed targets are set from the test PC and the Windows runner, never from the Linux container |
| L-03 | Replacing a file someone has open fails on Windows (`EPERM`/`EBUSY`) | Caches we clean are often in use. Locked files are skipped and reported, retried briefly, never forced; apps are never killed to free a file |
| L-04 | A full disk made everything fail with odd errors | Our users' disks are often nearly full. Our own log, settings and holding area must fail gracefully on "no space" and never lose the log of what was moved |
| L-05 | Command lines end at ~32,000 characters; temp paths can be short names (`RUNNER~1`) | Use APIs, not command lines, for file lists; compare real, long paths; support paths over 260 characters |
| L-06 | A flush costs ~6–7 ms per file on Windows | Batch log writes; flush once per action, not per file |
| L-07 | The Windows runner is 2–3× slower than the container; speed tests run side by side failed | Speed tests run alone, limits from Windows numbers |

## Process

| # | There | Here |
| --- | --- | --- |
| L-10 | An e-mail address reached commit history and needed a history rewrite | Before the first commit: GitHub "Keep my email addresses private", commits use the no-reply address; privacy check (fingerprints of forbidden words) and gitleaks in CI |
| L-11 | Private repository: 0.5 GB Actions storage filled in a day; minutes limited, Windows counts double | This repository is public (standard runners free), but keep the habits: build files only on failure, `[skip ci]` for docs-only pushes |
| L-12 | A private repository cannot feed auto-update without a token (never build a token in) | This repository is public, so installed copies update from its releases directly; never build a token in |
| L-13 | From the cloud session `gh workflow run` is refused; logs and artifacts cannot be downloaded; anonymous GitHub downloads on runners failed for hours | Start workflows with the REST dispatch call; failed tests report as GitHub annotations; downloads in CI go through `gh` with the job token |
| L-14 | Status inside CLAUDE.md cost tokens at every start | Status lives in `docs/STATUS.md`; CLAUDE.md holds stable rules only |
| L-15 | Helper agents: cold reviewers found what the builder missed; an outside reviewer found what three internal reviews missed | Same helper setup; security reviewer on the strongest model, others smaller, search helpers smallest; one outside review before any public milestone |
| L-16 | First searches are shallow | Capability scouting rules (owner's prompt §10) |
| L-17 | A partial e2e run gave false confidence | Full end-to-end suite before every release |
| L-18 | A "no" came back; recording why saved the second study | "Evaluated, not chosen" goes into `decisions.md` with reasons |
| L-19 | Test users were busy and did not try the tool | Plan adoption as work: a short pilot scenario for first users with version 0.1 |
| L-20 | 8 of 9 people misread the chosen name | Real-people name test before any logo or website |

## Tools to bring over (the owner's own code, adapted to this project)

`tools/check-privacy.mjs`, `tools/check-no-scripts.mjs`, `.claude/hooks/never-do.mjs` (+ tests, the owner switches it
on), `tools/ci.mjs` (REST status of runs), `tools/third-party-notices.mjs` (adapted to NuGet), `tools/docs-check.mjs`,
`tools/review-pack.mjs`, the helper definitions in `.claude/agents/`, and the skills `release-to-owner`,
`owner-decision-walkthrough`, `review-pack`, `whole-project-review`. They are Node scripts; Node is on every GitHub runner,
so they work beside a C# app.

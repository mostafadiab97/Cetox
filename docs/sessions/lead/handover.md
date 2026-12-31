# Project Lead — hand-over to a new session

Written 2026-12-31, evening. Start as a **Claude Code session with the Cetox repository chosen first**, so that the never-do guard loads.

## Read first, in this order
1. `CLAUDE.md` and `docs/HANDOVER.md` (main). 2. `docs/sessions/README.md`, `board.md`, the newest entries of each `inbox.md`, each `status.md`
(branch `sessions`). 3. `docs/design/decisions.md` from D-062 on, `requirements.md`, `roadmap.md` ("The way to 1.0"). 4. `docs/process/blind-test.md`.

## Where things stand
- Released: 0.16.0, passed by the owner on all ten steps. `v0.17` is built except CHK (removal of "Check first" places), which waits for the blind test (D-086).
- **Blind test of 0.16.0 is running** in the private repository `<owner>/cetox-blind-test`, on its own `claude/…` branch, by another model: `PLAN.md`
  first, then `REPORT.md`. To read it, add that repository to the session (reading only). Check every fault against the requirement and the code,
  sort real faults from misunderstandings, tell the owner in plain words, then write the real ones into the Dev inbox: test first, then fix.
- After it: CHK, 0.17.0, second blind test on 0.17.0, then 1.0 public straight away (D-062).
- Numbers: the next question is Q78, the next decision D-087, the next Dev inbox item 151, the next Brand item 17. Numbers never restart.

## How the Project Lead publishes a version
1. The Dev status says "handed over" and names a green run. Check yourself: build of the exact commit, what changed after it, changes in `.github`, `.claude`,
   the approved list and `CLAUDE.md`, user notes, checklist (possible on a standard account), and the pictures (`SHOT` lines in the build log, base64). Then ask
   the owner for his yes, as the last paragraph of the message.
2. After the yes: merge `v0.xx` into `main` with `--no-ff`, add the decision "Publish 0.xx.0", commit **without** the skip mark anywhere in the message, run the `tools/check-*.mjs`,
   see that only documents differ from the tested branch, push.
3. Wait for the run (20 to 35 minutes, both Windows versions). Only when `pending_deployments` really shows `release`, send the owner the link: Review deployments, tick
   release, Approve and deploy. Never approve yourself.
4. Afterwards check: latest release, locked, 5 files, tag on the built commit. Push nothing to `main` between the build and his click.
- Documents only: end the message with `[skip ci]`. Website: push `website/`, then start `pages.yml` by hand.
- This session type may not edit releases, settings or secrets; the owner does that by hand.

## Working with the owner (beyond CLAUDE.md)
- He reads on a phone: short, result first, no jargon. Text to copy always in a fenced block. Exact clicks, and **which kind of session** to open.
- "all done", "done" or an answer to another question is not a yes to publish. His yes is given here, not in a team chat (inbox 141).
- Checklist steps: name the heading above a button or box; his account has no administrator rights.
- When a team narrows or reverses something he decided, tell him before it is built (D-035 was nearly reversed without asking).
- His diagnostic logs are worth reading line by line: the 226 missing files and the slow log were found there.
- After each reply: list what changed on GitHub.

## Open, small
- Branches `preview-glassy` and `preview-outline`: keep or delete is his choice. One release was approved from a second account; he never said whose.
- Website: pictures of Clean up are from before 0.16.0, and it says that Store apps are not listed (true until 0.17.0). Brand task with 0.17.0.
- Memory advice: he looks at it after five days of use. The battery line was never compared with an earlier value.
- Arabic postponed (D-046); the film studio comes later.

# Sessions: how the Cetox chats work together (D-038, 2026-12-10)

Cetox is built by several chats at once. The **Project Lead** plans, talks to the owner and writes the instructions;
the **team chats** do the work: **Dev team** (`dev`) and **Brand & Marketing** (`brand`); **Film studio** (`film`)
comes later. The chats do not see each other's conversations, so they talk through files in this folder.

## Where the files live

On the branch **`sessions`** (not `main`). It holds only this folder, so no build runs and no code is touched.
Commit messages end with `[skip ci]`. Always `git pull` before `git push`; never force-push.

```
docs/sessions/
  README.md            these rules (Project Lead)
  board.md             Project Lead only: every chat, its state, what the owner must decide
  <topic>/inbox.md     Project Lead only: instructions and answers, newest at the top, dated, one checkbox per task
  <topic>/status.md    that team only: the template below
  <topic>/...          that team only: drafts, pictures, notes for the other chats
```

One writer per file, so two chats never change the same file.

## Rules for a team chat

1. At the start of every chat, and whenever the owner says **"read your inbox file: docs/sessions/<topic>/inbox.md on
   the sessions branch"**: pull `sessions`, read your `inbox.md`, do the newest unticked entries in order, and tick them
   (`- [x]`) in your next status update (in `status.md`, never in the inbox).
2. **Keep going.** A milestone is not a stopping point: after pushing a milestone status, carry on with the next item in
   the same turn. End your turn only when (a) the release is handed over, (b) you need the owner, (c) you are blocked,
   or (d) you are close to your own limits (then write in your status exactly where to resume). Say which one in the
   status.
3. Update `status.md` and push it **at each milestone, when you need a decision, when you are blocked, and when the
   owner asks**; not after every reply.
4. Product questions go under "Needs the owner" in your status; the Project Lead numbers them (Q33, Q34 …) and asks.
   Technical questions you decide yourself and note why.
5. Every wait has a limit: at most 15 minutes for a build, 5 for a test step; then report instead of waiting.
6. Code goes to version branches and reaches `main` only through the release loop in `CLAUDE.md`; drafts for others go
   in your topic folder here.
7. All rules in `CLAUDE.md` apply to every chat: no personal data in any file (not even account or repository owner
   names: write "the owner"), never change repository visibility, never delete releases, tags or branches without the
   owner's confirmation of that exact item, never force-push, public releases only after the owner's yes, report every
   change on GitHub in your status.

## Rules for the Project Lead

- Read every `status.md` at the start of a turn that concerns it; keep `board.md` current; write instructions into the
  team's `inbox.md` (dated, checkbox, one task per entry, with what "done" means).
- To make a team act now, ask the owner to send it one line: "read your inbox file: docs/sessions/<topic>/inbox.md on
  the sessions branch".
- Product decisions are the owner's: bring them with a recommended option first; record answers in the inbox of the
  team concerned and in `docs/design/decisions.md` when they change the product.

## status.md template

```
# <topic> — status
Updated: <date, time> · Chat: <one line on what this chat is>
## State
<one paragraph: where the work stands>
## Done since last update
- …
## Evidence
- … (checks run and their results; what was not checked)
## Changes on GitHub
- … (pushes, branches, runs started; or "none")
## Needs the owner
- … (or "nothing")
## Inbox items handled
- [x] <date> <item>
## Next
- …
```

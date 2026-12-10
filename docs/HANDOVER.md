# HANDOVER — starting a new chat on Cetox

Read in this order: `CLAUDE.md` (rules), `docs/STATUS.md` (where we are), `docs/PITFALLS.md` (entries for your area),
then the documents your task names (`docs/README.md` is the map).

## Who works on what (D-038)

| Chat | Topic folder | Does | Never does |
| --- | --- | --- | --- |
| Project Lead | none | plans, talks to the owner, writes inboxes, keeps `board.md` | product code |
| Dev team | `dev` | code, tests, CI, version branches, releases (after the owner's yes) | product decisions, publishing without the owner's yes |
| Brand & Marketing | `brand` | name, logo, colours, icon sets, texts for stores and website; brand sheet | publishing anything, changing code on `main` |
| Film studio | `film` | (later) videos | |

The chats do not see each other. They talk only through `docs/sessions/` on the branch `sessions`:
`<topic>/inbox.md` is written by the Project Lead, `<topic>/status.md` by that team, `board.md` by the Project Lead.
Rules: `docs/sessions/README.md` on that branch.

## Starting a team chat

1. Clone this repository and read the files above.
2. `git fetch origin sessions` and read `docs/sessions/README.md` and your `<topic>/inbox.md` there.
3. Do the newest unticked inbox entry; write your `status.md` at milestones, when blocked and when you need the owner.

## Owner questions

Q-numbers never restart (last used: Q32). A team that needs the owner writes the question under "Needs the owner"
in its status; the Project Lead gives it the next number and asks.

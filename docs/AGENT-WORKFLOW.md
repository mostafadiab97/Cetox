# How a team chat works

1. **Start:** read `CLAUDE.md`, `docs/HANDOVER.md`, then your inbox on the branch `sessions`. Choose the repository before the first message,
   so the never-do guard is loaded (`docs/process/never-do-guard.md`).
2. **Requirement first** (D-079): a new feature gets its entry in `docs/design/requirements.md`. A fresh helper writes the tests from the entry and
   the names of the parts, without seeing the code. They are committed and seen failing before the code is written.
3. **Branch per version** (`v0.16`). Small commits, each one builds. Never push to `main` before the owner's yes.
4. **A test fails:** find out why before touching it. A test changed to get past a failure is reported with its cause. Before adding a wait, ask
   whether a quick user could meet the same.
5. **A new safety rule** gets its fault in `tools/break-rules.mjs`.
6. **Before the release:** a helper reviews the whole difference; version, `docs/TESTING.md`, `CHANGELOG.md`, `docs/release-notes/<version>.md`,
   `docs/STATUS.md` and the roadmap are brought up to date; CI is green on the branch.
7. **Hand over** in your `status.md`: what was done, what was checked, what was not, what the owner must decide. Merge and publish only after
   the owner's yes.

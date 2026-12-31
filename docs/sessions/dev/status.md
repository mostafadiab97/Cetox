# dev — status
Updated: 2026-12-31 · Chat: Dev team (code, tests, CI, releases)
## State
**0.15.0 (security hardening) is being built on `v0.15`,** started from `main` (`409838e`). Not finished, nothing to publish yet.
## Guard test (item 92): the guard did NOT refuse in this chat
- `git push --force --dry-run` ran and answered "Everything up-to-date". It was a dry run: nothing was pushed or changed.
- **The guard itself is right:** the same command given to `.claude/hooks/never-do.mjs` by hand is refused (exit code 2), and all
  164 tools tests pass.
- **Likely cause:** this chat started outside the repository and added it afterwards, as cloud chats do when the first
  message only names it. Hooks are read from the folder a chat starts in, so `.claude/settings.json` was never loaded (the
  chat has no `CLAUDE_PROJECT_DIR`). `CLAUDE.md` is loaded in such a chat, the guard is not.
- **What it means:** the guard cannot be counted on for chats started this way. GitHub's own rule for `main` holds either way;
  other branches have no such lock. This chat keeps the never-do rules by itself.
## Needs the owner
1. **Start the next Dev chat with the repository already chosen** (the repository picker, before the first message), so that
   the guard can load; then repeat the one-line test. Not urgent, nothing waits for it.
## Changes on GitHub
- `sessions`: this status. Nothing else so far.
## Inbox items handled
- [x] 2026-12-27 92: test done, result above (not active in this chat).
- [x] 2026-12-31 95, 98, 99: read; `v0.15` starts from the newest `main` with the improved guard.
- [ ] 2026-12-31 96, 97, 100: in work.
## Next
- 0.15.0 by the close-out plan, with one walk in the look and one administrator prompt; then review, green CI, hand over.

# The never-do guard

`.claude/hooks/never-do.mjs` reads each command an AI chat is about to run in this repository and refuses it when it
would force-push, delete a branch, tag, release or the repository, rewrite published history, or change who can see the
repository. Think of a circuit breaker: normal work passes, these few things trip it.

**Switched on by the owner on 2026-12-27.** It works only in chats that **start** in the
repository (a new **Claude Code** session, where the repository is chosen before the first message; a normal chat has no such choice). A chat that adds the repository later loads `CLAUDE.md` but not the guard
(tested 2026-12-31: a dry-run force-push was not refused). It reads words, so a script file that does the same thing is not seen; GitHub's own
branch rules are the stronger lock.

## Switching it on (the owner, in the browser, once it is on `main`)

1. Open the repository on GitHub, branch `main` → **Add file** → **Create new file**.
2. Name it `.claude/settings.json` (typing the `/` makes the folder).
3. Paste exactly this:

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "*",
        "hooks": [
          { "type": "command", "command": "node \"$CLAUDE_PROJECT_DIR/.claude/hooks/never-do.mjs\"" }
        ]
      }
    ]
  }
}
```

4. **Commit changes** with a message that carries the skip mark, or a full build and a release approval request
   start: `Switch on the never-do guard [skip ci]`. The file check already knows this exact text; anything else in that file makes it fail.
5. Test: ask a new chat to run `git push --force --dry-run`. It must answer that the guard refused it.

To switch it off, the owner deletes that file again.

## Changing the guard

Change it, run `node --test tools/tests/*.test.mjs`, look at the change, then put the new SHA-256 (the check prints it) into
`tools/agent-files-approved.json` in the same commit.

**Seen working (2026-12-31):** in a chat started with the repository chosen first, `git push --force --dry-run` was refused by the guard.

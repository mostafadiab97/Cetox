import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { test } from 'node:test'
import { judge, neverDo } from '../../.claude/hooks/never-do.mjs'
import { neverDo as next } from '../never-do-candidate.mjs'

const refused = [
  'git push --force', 'git push -f origin main', 'git push -uf origin x', 'git push --force-with-lease', 'git push --forc origin x',
  'git -C /some/where -c a.b=c push origin +main', 'cd x && git push origin v1 --force', 'git push origin :old', 'git push -d origin old',
  'git push --delete origin v1.0', 'git push --mirror', 'git push --prune origin', 'git branch -D old', 'git branch --delete old', 'git tag -d v1',
  'git update-ref -d refs/heads/x', 'git filter-branch --all', 'git filter-repo --path x', 'git -c alias.p="push --force" p',
  'git config alias.p "push --force"', "bash -c 'git push --force'", 'sh -lc "cd x; git push -f"', 'eval "git push -f"', 'echo $(git push -f)', 'echo `git push -f`',
  'X=1 sudo timeout 5 /usr/bin/git push -f', '"C:\\Program Files\\Git\\cmd\\git.exe" push -f', 'git push \\\n  --force', 'g=1\ngit push -f',
  'gh release delete v1 -y', 'gh release delete-asset v1 a.zip', 'gh repo delete a/b --yes', 'gh repo edit a/b --visibility private', 'gh repo edit --visibility=public',
  'gh pr merge 3 --squash --delete-branch', 'gh api -X DELETE repos/a/b/git/refs/heads/x', 'gh api repos/a/b/releases/1 --method DELETE', 'gh api -X DELETE repos/a/b',
  'gh api -X PATCH repos/a/b -f visibility=private', 'gh api -X PATCH repos/a/b/git/refs/heads/x -f sha=1 -F force=true',
  'curl -s -X DELETE -H "Authorization: x" https://api.github.com/repos/a/b/releases/1', 'curl -XPATCH https://api.github.com/repos/a/b -d \'{"private":true}\'',
  "gh api graphql -f query='mutation { deleteRef(input: {refId: 1}) { clientMutationId } }'",
  "bash <<'EOF'\ngit push --force\nEOF"
]
const allowed = [
  'git push', 'git push -q -u origin v0.14', 'git push --follow-tags', 'git push --progress origin a:b', 'git status --short', 'git branch -a', 'git branch --show-current',
  'git checkout -b feature', 'git tag v1', 'git log --oneline -5', 'git fetch --prune', 'git fetch -f origin', 'git commit -m "never git push --force again; no gh release delete"',
  "git commit -F - <<'EOF'\nabout\ngit push --force\nEOF", 'git commit -m "$(cat <<\'EOF\'\nwords\ngit push --force\nEOF\n)"', 'git diff main..v0.13 -- a.cs', 'rm -f x', 'grep -rn "push --force" docs',
  'gh release view v1', 'gh release edit v1 --notes-file x', 'gh pr create -t x', 'gh api repos/a/b/releases', 'curl -s https://api.github.com/repos/a/b/actions/runs?per_page=1',
  'curl -X DELETE https://example.com/x', 'node tools/check-privacy.mjs'
]
for (const c of refused) test('refused: ' + c.replaceAll('\n', '⏎'), () => assert.ok(neverDo(c)))
for (const c of allowed) test('allowed: ' + c.replaceAll('\n', '⏎'), () => assert.equal(neverDo(c), null))

// The improved guard (tools/never-do-candidate.mjs) must hold all of the above, and these the active one gets wrong.
const alsoRefused = [
  "# don't lose work\ngit push --force origin main", 'gh api -X DELETE repos/{owner}/{repo}/git/refs/heads/x', 'gh api -X DELETE repos/{owner}/{repo}/releases/12',
  'gh api -X PATCH repos/{owner}/{repo} -F private=true', 'gh api repos/{owner}/{repo} -F private=true', 'gh pr merge 5 -sd', 'gh pr close 5 -d', 'gh pr close 5 --delete-branch',
  'gh release -R o/r delete v1', 'gh repo sync o/r --force', 'git branch --d x', 'git tag --d x', '{ git push -f; }', 'if true; then { git push -f\n}; fi', 'git branch -rd origin/x'
]
const alsoAllowed = [
  'git log --oneline # git branch -d', 'git branch --sort -committerdate', 'git tag --sort -creatordate', "gh api repos/o/r --jq '{private: .private}'",
  'gh api repos/o/r -q .visibility', 'gh pr merge 5 --squash', 'gh release -R o/r view v1', 'echo a#b', 'gh repo view --json visibility,isPrivate'
]
for (const c of [...refused, ...alsoRefused]) test('candidate, refused: ' + c.replaceAll('\n', '⏎'), () => assert.ok(next(c)))
for (const c of [...allowed, ...alsoAllowed]) test('candidate, allowed: ' + c.replaceAll('\n', '⏎'), () => assert.equal(next(c), null))

test('GitHub tools are judged by name, other tools pass', () => {
  assert.ok(judge({ tool_name: 'mcp__github__delete_branch', tool_input: {} }))
  assert.equal(judge({ tool_name: 'mcp__github__list_branches', tool_input: {} }), null)
  assert.equal(judge({ tool_name: 'Write', tool_input: { content: 'git push --force' } }), null)
})

const guard = fileURLToPath(new URL('../../.claude/hooks/never-do.mjs', import.meta.url))
const run = (input) => spawnSync(process.execPath, [guard], { input, encoding: 'utf8' })
test('as a hook: 2 refuses and says why, 0 lets through, unreadable input is refused', () => {
  const no = run(JSON.stringify({ tool_name: 'Bash', tool_input: { command: 'git push -f' } }))
  assert.equal(no.status, 2)
  assert.match(no.stderr, /force-push/)
  assert.equal(run(JSON.stringify({ tool_name: 'Bash', tool_input: { command: 'git push' } })).status, 0)
  assert.equal(run('not json').status, 2)
})

import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join } from 'node:path'
import { test } from 'node:test'
import { fileURLToPath } from 'node:url'
import { check, isAgentFile, listed } from '../check-agent-files.mjs'

const file = (path, text = 'x', mode = '100644') => ({ path, mode, read: () => Buffer.from(text) })
const sha = (t) => createHash('sha256').update(t).digest('hex')

for (const p of ['.claude/settings.json', '.vscode/tasks.json', '.cursor/rules/a.mdc', '.gemini/settings.json', '.codex/config.toml', '.windsurf/x', '.devcontainer/devcontainer.json',
  '.husky/pre-commit', '.mcp.json', '.cursorrules', 'AGENTS.md', 'GEMINI.md', 'CLAUDE.local.md', '.github/copilot-instructions.md', '.github/instructions/a.instructions.md', '.github/hooks/a.json',
  'src/deep/.VSCode/tasks.json', 'docs/Agents.MD', '.Claude/hooks/a.mjs', '.claude./settings.json', '.cla\u200Bude/settings.json', 'a.code-workspace', '.gitmodules'])
  test('planted: ' + JSON.stringify(p), () => { assert.ok(isAgentFile(p)); assert.equal(check([file(p)], {}).length, 1) })

test('ordinary files pass', () => {
  for (const p of ['README.md', '.github/workflows/ci.yml', '.gitignore', 'src/App.cs', 'docs/agents-workflow.md', 'docs/AGENT-WORKFLOW.md']) assert.equal(isAgentFile(p), false, p)
})
test('approved passes; one changed byte, a missing file and another letter case do not', () => {
  const list = { '.claude/hooks/a.mjs': { sha256: [sha('good')] } }
  assert.deepEqual(check([file('.claude/hooks/a.mjs', 'good')], list), [])
  assert.match(check([file('.claude/hooks/a.mjs', 'gooD')], list)[0], /changed/)
  assert.match(check([], list)[0], /missing/)
  assert.deepEqual(check([], list, true), [])
  assert.deepEqual(check([], { x: { sha256: [], optional: true } }), [])
  assert.match(check([file('.Claude/hooks/a.mjs', 'good')], list, true)[0], /new/)
  assert.match(check([file('.claude/hooks/a.mjs', 'good', '120000')], list)[0], /link/)
})
test('CLAUDE.md: only in the root, no hidden characters', () => {
  assert.deepEqual(check([file('CLAUDE.md', 'Plain — text → “quotes” é ≤\r\n\tok')], {}), [])
  for (const p of ['docs/CLAUDE.md', 'claude.md']) assert.equal(check([file(p)], {}).length, 1, p)
  for (const c of ['\u200B', '\u202E', '\u2066', '\u{E0041}', '\uFEFF', '\u001B', '\uFE0F']) assert.match(check([file('CLAUDE.md', 'a\nb' + c)], {})[0], /line 2/)
})
test('a repository inside the repository is refused', () => assert.equal(check([file('lib', '', '160000')], {}).length, 1))

test('the script on a real Git folder: clean, then a planted file', () => {
  const dir = mkdtempSync(join(tmpdir(), 'cetox-agent-'))
  try {
    const git = (...a) => execFileSync('git', ['-C', dir, ...a])
    git('init', '-q')
    writeFileSync(join(dir, 'CLAUDE.md'), 'rules\n')
    git('add', '-A')
    const script = fileURLToPath(new URL('../check-agent-files.mjs', import.meta.url))
    const run = () => spawnSync(process.execPath, [script, dir, '--other-branch'], { encoding: 'utf8' })
    assert.equal(run().status, 0)
    mkdirSync(join(dir, '.vscode'))
    writeFileSync(join(dir, '.vscode', 'tasks.json'), '{}')
    git('add', '-A')
    assert.equal(listed(dir).length, 2)
    const planted = run()
    assert.equal(planted.status, 1)
    assert.match(planted.stderr, /tasks\.json: new/)
  } finally { rmSync(dir, { recursive: true, force: true }) }
})

test('every GitHub action is pinned to a full commit, with its version beside it (item 81)', () => {
  const dir = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '.github', 'workflows')
  let n = 0
  for (const f of readdirSync(dir)) for (const line of readFileSync(join(dir, f), 'utf8').split(/\r?\n/)) {
    const uses = /^\s*(?:-\s*)?uses:\s*(.*)$/.exec(line)?.[1]
    if (!uses) continue
    n++
    assert.match(uses, /^[\w./-]+@[0-9a-f]{40} # v\d/, `${f}: ${uses}`)
  }
  assert.ok(n > 8)
})

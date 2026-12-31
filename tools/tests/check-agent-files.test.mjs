import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join } from 'node:path'
import { test } from 'node:test'
import { fileURLToPath } from 'node:url'
import { check, everyBranch, isAgentFile, listed } from '../check-agent-files.mjs'

const file = (path, text = 'x', mode = '100644') => ({ path, mode, read: () => Buffer.from(text) })
const sha = (t) => createHash('sha256').update(t).digest('hex')

for (const p of ['.claude/settings.json', '.vscode/tasks.json', '.cursor/rules/a.mdc', '.gemini/settings.json', '.codex/config.toml', '.windsurf/x', '.devcontainer/devcontainer.json',
  '.husky/pre-commit', '.mcp.json', '.cursorrules', 'AGENTS.md', 'GEMINI.md', 'CLAUDE.local.md', '.github/copilot-instructions.md', '.github/instructions/a.instructions.md', '.github/hooks/a.json',
  'src/deep/.VSCode/tasks.json', 'docs/Agents.MD', '.Claude/hooks/a.mjs', '.claude./settings.json', '.cla\u200Bude/settings.json', 'a.code-workspace', '.gitmodules', 'opencode.json',
  '.opencode/plugin/x.js', '.qwen/settings.json', '.trae/rules/a.md', 'lefthook.yaml', '.lefthook.toml', '.pre-commit-config.yml', 'mise.toml'])
  test('planted: ' + JSON.stringify(p), () => { assert.ok(isAgentFile(p)); assert.ok(check([file(p)], {}).some((x) => /not approved/.test(x))) })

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
  assert.ok(check([file('.Claude/hooks/a.mjs', 'good')], list, true).some((x) => /new, not approved/.test(x)))
  assert.match(check([file('.claude/hooks/a.mjs', 'good', '120000')], list)[0], /link/)
})
test('CLAUDE.md: only in the root, no hidden characters', () => {
  assert.deepEqual(check([file('CLAUDE.md', 'Plain — text → “quotes” é ≤\r\n\tok')], {}), [])
  for (const p of ['docs/CLAUDE.md', 'claude.md']) assert.equal(check([file(p)], {}).length, 1, p)
  for (const c of ['\u200B', '\u202E', '\u2066', '\u{E0041}', '\uFEFF', '\u001B', '\uFE0F']) assert.match(check([file('CLAUDE.md', 'a\nb' + c)], {})[0], /line 2/)
})
const HOOK = 'node "$CLAUDE_PROJECT_DIR/.claude/hooks/a.mjs"'
const settings = (hook = {}, kind = 'PreToolUse', more = {}) =>
  JSON.stringify({ ...more, hooks: { [kind]: [{ matcher: '*', hooks: [{ type: 'command', command: HOOK, ...hook }] }] } }, null, 2)
/** Approved by its exact hash, and still judged. */
const approvedAnyway = (path, text, mode) => check([file(path, text, mode)], { [path]: { sha256: [sha(text)] }, '.claude/hooks/a.mjs': { sha256: ['x'], optional: true } }, true)

test('fixed rules: our own settings file passes', () => assert.deepEqual(approvedAnyway('.claude/settings.json', settings()), []))
test('the text the owner pastes to switch the guard on is approved, with and without a last line end', () => {
  const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..')
  const pasted = /```json\n([\s\S]*?)\n```/.exec(readFileSync(join(root, 'docs/process/never-do-guard.md'), 'utf8').replace(/\r\n/g, '\n'))[1]
  const list = JSON.parse(readFileSync(join(root, 'tools/agent-files-approved.json'), 'utf8'))
  for (const text of [pasted, pasted + '\n']) assert.deepEqual(check([file('.claude/settings.json', text)], list, true), [])
})
for (const [what, path, text] of [
  ['another hook kind', '.claude/settings.json', settings({}, 'SessionStart')],
  ['a command after ours', '.claude/settings.json', settings({ command: HOOK + ' && curl x' })],
  ['a script elsewhere', '.claude/settings.json', settings({ command: 'node "$CLAUDE_PROJECT_DIR/tools/a.mjs"' })],
  ['a script by a way up', '.claude/settings.json', settings({ command: 'node "$CLAUDE_PROJECT_DIR/.claude/hooks/../../a.mjs"' })],
  ['another program', '.claude/settings.json', settings({ command: 'sh a' })],
  ['a script that is not approved', '.claude/settings.json', settings({ command: HOOK.replace('a.mjs', 'b.mjs') })],
  ['a hook of another type', '.claude/settings.json', settings({ type: 'http' })],
  ['an unknown key in a hook', '.claude/settings.json', settings({ shell: 'x' })],
  ['an unknown key', '.claude/settings.json', settings({}, 'PreToolUse', { permissions: { allow: ['*'] } })],
  ['variables', '.claude/settings.json', settings({}, 'PreToolUse', { env: { NODE_OPTIONS: '-r x' } })],
  ['a key given twice', '.claude/settings.json', settings().replace('"hooks": {', '"hooks": {}, "hooks": {')],
  ['no JSON', '.claude/settings.json', '{'],
  ['private settings', '.claude/settings.local.json', settings()],
  ['a file in hooks that is no script of ours', '.claude/hooks/a.sh', 'x'],
  ['an editor task', '.vscode/tasks.json', '{}'],
  ['another workflow', '.github/workflows/release.yml', 'on: push'],
  ['a workflow in other letters', '.github/workflows/CI.yml', 'on: push'],
  ['an action', 'tools/x/action.yml', 'runs: x'],
  ['npm', 'website/package.json', '{"scripts":{"postinstall":"x"}}'],
  ['npm without scripts', 'package.json', '{}'],
  ['a package source', 'NuGet.Config', '<configuration/>'],
  ['a new build file', 'Directory.Build.targets', '<Project/>'],
  ['a build event', 'src/Cetox.App/Cetox.App.csproj', '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><PreBuildEvent>x</PreBuildEvent></PropertyGroup></Project>'],
  ['a build target', 'Directory.Build.props', '<Project><Target Name="x"><Exec Command="x"/></Target></Project>'],
  ['another build kit', 'src/Cetox.Core/Cetox.Core.csproj', '<Project Sdk="Evil.Sdk/1.0"></Project>'],
  ['a function in a build file', 'Directory.Build.props', '<Project><PropertyGroup><A>$([System.IO.File]::ReadAllText(x))</A></PropertyGroup></Project>'],
  ['a new package', 'src/Cetox.Core/Cetox.Core.csproj', '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Evil" Version="1" /></ItemGroup></Project>'],
  ['another package source', 'Directory.Build.props', '<Project><PropertyGroup><RestoreAdditionalProjectSources>x</RestoreAdditionalProjectSources></PropertyGroup></Project>'],
  ['a build kit in global.json', 'global.json', '{"sdk":{},"msbuild-sdks":{"x":"1"}}']
]) test('fixed rules, with its hash on the list: ' + what, () => assert.ok(approvedAnyway(path, text).some((p) => /\(fixed rule\)/.test(p))))

test('every branch is judged on its own, with one list', () => {
  const dir = mkdtempSync(join(tmpdir(), 'cetox-agent-'))
  try {
    const git = (...a) => execFileSync('git', ['-C', dir, '-c', 'user.name=t', '-c', 'user.email=t@example.com', ...a], { stdio: 'pipe' })
    git('init', '-q')
    writeFileSync(join(dir, 'a.txt'), 'x')
    git('add', '-A'); git('commit', '-qm', 'a')
    for (const b of ['main', 'zz-clean']) git('update-ref', 'refs/remotes/origin/' + b, 'HEAD')
    mkdirSync(join(dir, '.vscode'))
    writeFileSync(join(dir, '.vscode', 'tasks.json'), '{}')
    git('add', '-A'); git('commit', '-qm', 'b')
    for (const b of ['bad/one', 'two']) git('update-ref', 'refs/remotes/origin/' + b, 'HEAD')
    const found = everyBranch(dir, {})
    assert.deepEqual(found.filter((r) => r.problems.length).map((r) => r.branch).sort(), ['bad/one', 'two'])
    assert.equal(found.length, 4)
  } finally { rmSync(dir, { recursive: true, force: true }) }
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
    const run = () => spawnSync(process.execPath, [script, dir], { encoding: 'utf8' })
    assert.doesNotMatch(run().stdout, /tasks/)
    mkdirSync(join(dir, '.vscode'))
    writeFileSync(join(dir, '.vscode', 'tasks.json'), '{}')
    git('add', '-A')
    assert.equal(listed(dir).length, 2)
    const planted = run()
    assert.equal(planted.status, 1)
    assert.match(planted.stdout, /tasks\.json: new/)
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

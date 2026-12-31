// Files that AI tools, editors and Git helpers load or run by themselves (D-069): a worm with a stolen Git sign-in
// plants them (a session-start hook, a task that runs when a folder is opened). Each one is code: it must stand in
// tools/agent-files-approved.json with the SHA-256 of its exact content. CLAUDE.md changes often, so it is not locked:
// only the one in the root is allowed, without hidden or direction-changing characters.
// Some rules hold whatever the list says (inbox 84, see "Fixed rules" below): changing them means changing this script.
// What Git holds is read, not the working files, so line endings do not matter. It warns; it cannot stop a push.
//   node tools/check-agent-files.mjs [repo folder]            what is staged or committed in that folder
//   node tools/check-agent-files.mjs [repo folder] --every-branch   each branch of `origin`, with this script and this
//        list (the daily run, started from `main`); approved files may be missing on a branch
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const FOLDERS = new Set(['.claude', '.claude-plugin', '.vscode', '.vs', '.cursor', '.gemini', '.codex', '.windsurf', '.devcontainer', '.husky',
  '.idea', '.zed', '.fleet', '.githooks', '.continue', '.roo', '.kiro', '.cline', '.clinerules', '.amazonq', '.augment', '.junie', '.agents', '.aider', '.opencode', '.qwen', '.trae', '.goose', '.crush'])
const FILES = new Set(['.mcp.json', 'mcp.json', '.cursorrules', '.windsurfrules', '.clinerules', '.roorules', '.goosehints', '.devcontainer.json',
  'agents.md', 'agents.override.md', 'agent.md', 'gemini.md', 'claude.local.md', 'copilot-instructions.md', '.envrc', '.gitmodules',
  '.pre-commit-config.yaml', ...['lefthook', '.lefthook'].flatMap((n) => ['.yml', '.yaml', '.toml', '.json'].map((e) => n + e)), '.pre-commit-config.yml',
  '.aider.conf.yml', 'opencode.json', 'opencode.jsonc', 'crush.json', 'mise.toml', '.mise.toml', 'qwen.md'])
const ENDINGS = ['.code-workspace', '.instructions.md', '.prompt.md', '.chatmode.md', '.agent.md']
const GITHUB = new Set(['instructions', 'prompts', 'chatmodes', 'agents', 'hooks', 'skills', 'copilot'])

// ---- Fixed rules: no entry on the approved list changes them ----
const SETTINGS = '.claude/settings.json'
const HOOK_FILE = /^\.claude\/hooks\/[a-z0-9-]+\.mjs$/
const HOOK_KINDS = new Set(['PreToolUse'])
const HOOK_COMMAND = /^node "\$CLAUDE_PROJECT_DIR\/(\.claude\/hooks\/[a-z0-9-]+\.mjs)"$/
const WORKFLOWS = new Set(['.github/workflows/ci.yml', '.github/workflows/pages.yml', '.github/workflows/privacy-daily.yml'])
const BUILD_FILES = new Set(['Directory.Build.props', 'src/Cetox.App/Cetox.App.csproj', 'src/Cetox.Core/Cetox.Core.csproj', 'src/Cetox.Windows/Cetox.Windows.csproj',
  'tests/Cetox.Core.Tests/Cetox.Core.Tests.csproj', 'tests/Cetox.UiTests/Cetox.UiTests.csproj', 'tests/Cetox.Windows.Tests/Cetox.Windows.Tests.csproj'])
const BUILD_ENDING = /\.(\w*proj|props|targets|tasks|pubxml|user|rsp)$/
/** Parts of a build file that run something, load other build files, or hide what they say. */
const BUILD_RUNS = /<\s*(Target|Exec|UsingTask|Import|Sdk|\w*BuildEvent|RunCommand|\w*Targets\w*|\w*Tool(Path|Exe)|CustomBefore\w*|CustomAfter\w*|Analyzer|!DOCTYPE|!ENTITY)\b|\$\(\[|InitialTargets|Restore\w*Sources?\w*|\0/i
/** The packages our project files use. A package can bring steps of its own into the build, so a new one is a new name here. */
const PACKAGES = new Set(['Axe.Windows', 'FlaUI.UIA3', 'Microsoft.NET.Test.Sdk', 'PDFsharp-MigraDoc', 'System.Diagnostics.EventLog', 'System.Management',
  'System.Security.Cryptography.Pkcs', 'Velopack', 'xunit', 'xunit.runner.visualstudio'])
/** Manifests of package managers and tools that can run something when packages are installed or restored: none is used here. */
const INSTALLERS = new Set(['package.json', 'package-lock.json', 'npm-shrinkwrap.json', 'yarn.lock', '.yarnrc', '.yarnrc.yml', 'pnpm-workspace.yaml', 'pnpm-lock.yaml', '.pnpmfile.cjs',
  'bunfig.toml', '.npmrc', 'binding.gyp', 'nuget.config', 'packages.config', 'dotnet-tools.json', 'setup.py', 'setup.cfg', 'pyproject.toml', 'conftest.py', 'cargo.toml', 'build.rs', 'gemfile', 'composer.json'])

/** The settings file may only start our own approved scripts in .claude/hooks, for the hook kinds we use. */
function settingsProblems(text, approved) {
  let s
  try { s = JSON.parse(text) } catch { return ['not readable as JSON'] }
  // Written out again it must be the same, spaces aside: no key given twice, no letters hidden as codes.
  if (JSON.stringify(s) !== text.replace(/("(?:[^"\\]|\\.)*")|\s+/g, '$1')) return ['keys given twice or written in an unusual way']
  const isObject = (o) => o !== null && typeof o === 'object' && !Array.isArray(o)
  const onlyKeys = (o, ...keys) => isObject(o) && Object.keys(o).every((k) => keys.includes(k))
  if (!onlyKeys(s, 'hooks') || !isObject(s.hooks)) return ['a key other than "hooks"']
  const problems = []
  for (const [kind, groups] of Object.entries(s.hooks)) {
    if (!HOOK_KINDS.has(kind)) { problems.push(`the hook kind ${kind} is not one we use`); continue }
    for (const g of Array.isArray(groups) ? groups : [null]) {
      if (!onlyKeys(g, 'matcher', 'hooks') || !Array.isArray(g.hooks)) { problems.push('an unknown key or shape in a hook'); continue }
      for (const h of g.hooks) {
        const script = isObject(h) && typeof h.command === 'string' ? HOOK_COMMAND.exec(h.command)?.[1] : null
        if (!onlyKeys(h, 'type', 'command') || h.type !== 'command' || !script) problems.push('a hook that does more than start one of our scripts in .claude/hooks')
        else if (!Object.hasOwn(approved, script)) problems.push(`it starts ${script}, which is not approved`)
      }
    }
  }
  return problems
}

/** What is wrong with a file whatever the approved list says. */
function fixedProblems(f, approved) {
  const parts = f.path.split(/[\\/]/).map(plain)
  const name = parts.at(-1)
  if (f.path === SETTINGS) return settingsProblems(f.read().toString('utf8'), approved)
  if (isAgentFile(f.path)) return HOOK_FILE.test(f.path) ? [] : ['a kind of file we never use; it cannot be approved']
  if (parts.some((p, i) => p === '.github' && parts[i + 1] === 'workflows')) return WORKFLOWS.has(f.path) ? [] : ['a workflow that is not one of ours']
  if (name === 'action.yml' || name === 'action.yaml') return ['a GitHub action of its own']
  if (INSTALLERS.has(name) || /^requirements.*\.txt$/.test(name)) return ['a package manifest that can run something when it is installed']
  if (name === 'global.json') {
    try { return Object.keys(JSON.parse(f.read().toString('utf8'))).every((k) => k === 'sdk') ? [] : ['more than the .NET version'] } catch { return ['not readable as JSON'] }
  }
  if (BUILD_ENDING.test(name)) {
    if (!BUILD_FILES.has(f.path)) return ['a build file that is not one of ours']
    const text = f.read().toString('utf8')
    if (BUILD_RUNS.test(text)) return ['it runs or loads something during the build']
    const refs = text.match(/<\s*\w*Package\w*\b[^>]*/g) ?? []
    if (refs.some((r) => !PACKAGES.has(/^<PackageReference\s+Include="([^"]+)"/.exec(r)?.[1]))) return ['a package we do not use']
    if ((text.match(/\bSdk\s*=\s*("[^"]*"|'[^']*')/g) ?? []).some((x) => !/^Sdk="Microsoft\.NET\.Sdk"$/.test(x))) return ['another build kit than Microsoft.NET.Sdk']
  }
  return []
}

// Zero-width, soft hyphen, direction marks and overrides, invisible operators, variation selectors, tag characters.
const HIDDEN = /[\u00AD\u034F\u061C\u115F\u1160\u17B4\u17B5\u180B-\u180F\u200B-\u200F\u2028-\u202E\u2060-\u206F\u3164\uFE00-\uFE0F\uFEFF\uFFA0\uFFF0-\uFFFB\u{E0000}-\u{E0FFF}]/u
const CONTROL = /[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F-\u009F]/

/** A name as Windows and macOS would open it: any letter case, look-alike forms, hidden characters, dots at the end. */
const plain = (s) => s.normalize('NFKC').replace(new RegExp(HIDDEN.source, 'gu'), '').toLowerCase().replace(/[. ]+$/, '')

export function isAgentFile(path) {
  const parts = path.split(/[\\/]/).map(plain)
  const name = parts.at(-1)
  return parts.some((p) => FOLDERS.has(p)) || FILES.has(name) || ENDINGS.some((e) => name.endsWith(e))
    || parts.some((p, i) => p === '.github' && GITHUB.has(parts[i + 1]))
}

export const isClaudeMd = (path) => plain(path.split(/[\\/]/).at(-1)) === 'claude.md'

/** @param files {path, mode, read(): Buffer}[]  @param approved {path: {sha256: string[], optional?: boolean}} */
export function check(files, approved, otherBranch = false) {
  const problems = []
  const seen = new Set()
  for (const f of files) {
    if (f.mode === '160000') { problems.push(`${f.path}: another repository inside this one (submodule)`); continue }
    if (f.mode === '120000') problems.push(`${f.path}: a link, not a file`)
    for (const p of fixedProblems(f, approved)) problems.push(`${f.path}: ${p} (fixed rule)`)
    if (isClaudeMd(f.path)) {
      if (f.path !== 'CLAUDE.md' || f.mode === '120000') { problems.push(`${f.path}: only a plain CLAUDE.md in the root is allowed`); continue }
      f.read().toString('utf8').split('\n').forEach((line, i) => {
        if (HIDDEN.test(line) || CONTROL.test(line)) problems.push(`CLAUDE.md, line ${i + 1}: a hidden or direction-changing character`)
      })
    } else if (isAgentFile(f.path)) {
      seen.add(f.path)
      const hash = createHash('sha256').update(f.read()).digest('hex')
      const entry = Object.hasOwn(approved, f.path) ? approved[f.path] : null
      if (!entry) problems.push(`${f.path}: new, not approved (SHA-256 ${hash})`)
      else if (!entry.sha256.includes(hash)) problems.push(`${f.path}: changed since it was approved (SHA-256 ${hash})`)
    }
  }
  if (!otherBranch) for (const [path, e] of Object.entries(approved)) if (!seen.has(path) && !e.optional) problems.push(`${path}: approved, but missing`)
  return problems
}

const gitIn = (dir) => (...a) => execFileSync('git', ['-C', dir, ...a], { maxBuffer: 256 * 1024 * 1024 })

/** The files Git holds: staged (no branch given) or in a branch. */
export function listed(dir, branch = null) {
  const git = gitIn(dir)
  return git(...(branch ? ['ls-tree', '-r', '-z', branch] : ['ls-files', '-s', '-z'])).toString('utf8').split('\0').filter(Boolean).map((l) => {
    const tab = l.indexOf('\t')
    const words = l.slice(0, tab).split(' ')
    return { path: l.slice(tab + 1), mode: words[0], read: () => git('cat-file', 'blob', branch ? words[2] : words[1]) }
  })
}

/** Every branch of `origin`, each on its own: one that fails, or cannot be read, never hides another. */
export function everyBranch(dir, approved) {
  const refs = gitIn(dir)('for-each-ref', '--format=%(refname)', 'refs/remotes/origin').toString('utf8').split('\n').filter((r) => r && r !== 'refs/remotes/origin/HEAD')
  if (!refs.includes('refs/remotes/origin/main')) throw new Error('the branches of origin are not here (fetch them all first)')
  return refs.map((ref) => {
    const branch = ref.slice('refs/remotes/origin/'.length)
    try { return { branch, problems: check(listed(dir, ref), approved, branch !== 'main') } } catch (e) { return { branch, problems: [`could not be read: ${e.message}`] } }
  })
}

if (process.argv[1] && fileURLToPath(import.meta.url) === (await import('node:fs')).realpathSync(process.argv[1])) {
  const args = process.argv.slice(2)
  const dir = args.find((a) => !a.startsWith('--')) ?? '.'
  const approved = JSON.parse(readFileSync(join(dirname(fileURLToPath(import.meta.url)), 'agent-files-approved.json'), 'utf8'))
  const say = (text) => JSON.stringify(text).slice(1, -1) // a file name can hold anything: one line, no control characters
  const results = args.includes('--every-branch') ? everyBranch(dir, approved) : [{ branch: null, problems: check(listed(dir), approved) }]
  for (const { branch, problems } of results) {
    if (branch !== null) console.log(`${problems.length ? '✗' : '✓'} branch ${say(branch)}`)
    for (const p of problems) console.log(`✗ ${branch === null ? '' : say(branch) + ': '}${say(p)}`)
  }
  const problems = results.flatMap((r) => r.problems)
  if (problems.length) {
    console.error(`\n${problems.length} file(s) that tools run or load by themselves are not as approved. Do not open or run them. If you did not`
      + ' make the change yourself, treat it as an attack: see docs/SECURITY.md.')
    process.exit(1)
  }
  console.log('Files that tools run or load by themselves: as approved.')
}

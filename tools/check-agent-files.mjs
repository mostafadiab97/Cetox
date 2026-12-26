// Files that AI tools, editors and Git helpers load or run by themselves (D-069): a worm with a stolen Git sign-in
// plants them (a session-start hook, a task that runs when a folder is opened). Each one is code: it must stand in
// tools/agent-files-approved.json with the SHA-256 of its exact content. CLAUDE.md changes often, so it is not locked:
// only the one in the root is allowed, without hidden or direction-changing characters.
// The Git index is read, not the working files, so line endings do not matter. It warns; it cannot stop a push.
//   node tools/check-agent-files.mjs [repo folder] [--other-branch]
//   --other-branch: approved files may be missing there (the daily check of `sessions` with the list from `main`)
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const FOLDERS = new Set(['.claude', '.claude-plugin', '.vscode', '.vs', '.cursor', '.gemini', '.codex', '.windsurf', '.devcontainer', '.husky',
  '.idea', '.zed', '.fleet', '.githooks', '.continue', '.roo', '.kiro', '.cline', '.clinerules', '.amazonq', '.augment', '.junie', '.agents', '.aider'])
const FILES = new Set(['.mcp.json', 'mcp.json', '.cursorrules', '.windsurfrules', '.clinerules', '.roorules', '.goosehints', '.devcontainer.json',
  'agents.md', 'agents.override.md', 'agent.md', 'gemini.md', 'claude.local.md', 'copilot-instructions.md', '.envrc', '.gitmodules',
  '.pre-commit-config.yaml', 'lefthook.yml', '.lefthook.yml', '.aider.conf.yml'])
const ENDINGS = ['.code-workspace', '.instructions.md', '.prompt.md', '.chatmode.md', '.agent.md']
const GITHUB = new Set(['instructions', 'prompts', 'chatmodes', 'agents', 'hooks', 'skills', 'copilot'])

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
    if (f.mode === '160000') problems.push(`${f.path}: another repository inside this one (submodule)`)
    else if (isClaudeMd(f.path)) {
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
      else if (f.mode === '120000') problems.push(`${f.path}: a link, not a file`)
    }
  }
  if (!otherBranch) for (const [path, e] of Object.entries(approved)) if (!seen.has(path) && !e.optional) problems.push(`${path}: approved, but missing`)
  return problems
}

export function listed(dir) {
  const git = (...a) => execFileSync('git', ['-C', dir, ...a], { maxBuffer: 256 * 1024 * 1024 })
  return git('ls-files', '-s', '-z').toString('utf8').split('\0').filter(Boolean).map((l) => {
    const tab = l.indexOf('\t')
    const [mode, id] = l.slice(0, tab).split(' ')
    return { path: l.slice(tab + 1), mode, read: () => git('cat-file', 'blob', id) }
  })
}

if (process.argv[1] && fileURLToPath(import.meta.url) === (await import('node:fs')).realpathSync(process.argv[1])) {
  const args = process.argv.slice(2)
  const dir = args.find((a) => !a.startsWith('--')) ?? '.'
  const approved = JSON.parse(readFileSync(join(dirname(fileURLToPath(import.meta.url)), 'agent-files-approved.json'), 'utf8'))
  const problems = check(listed(dir), approved, args.includes('--other-branch'))
  for (const p of problems) console.error(`✗ ${JSON.stringify(p).slice(1, -1)}`)
  if (problems.length) {
    console.error(`\n${problems.length} file(s) that tools run or load by themselves are not as approved. Do not open or run them. If you did not`
      + ' make the change yourself, treat it as an attack: see docs/SECURITY.md.')
    process.exit(1)
  }
  console.log('Files that tools run or load by themselves: as approved.')
}

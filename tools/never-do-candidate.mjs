// The never-do guard (T-05, D-069): an AI chat's command is refused before it runs when it would force-push, delete a
// branch, tag, release or repository, rewrite published history or change who can see the repository.
// A pre-tool hook: reads the planned tool call as JSON on standard input; exit code 2 refuses it and tells the chat why.
// It is a seat belt, not a wall: it reads the command's words, so a script file that does the same is not seen.
// CANDIDATE (helper review of 0.14.0, points 2, 3, 4 and 7): the improved guard, waiting for the owner's yes to take the
// place of .claude/hooks/never-do.mjs on `main`. Not active by itself: the owner switches it on (docs/process/never-do-guard.md). Tests: tools/tests/never-do.test.mjs
import { realpathSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

/** Text between a here-document's marks is content, not a command (a commit message may speak of a force-push). */
const withoutHeredocs = (s) => s.replace(/(<<-?\s*(['"]?)([\w.-]+)\2[^\n]*\n)[\s\S]*?\n[ \t]*\3(?=\s|$|\))/g, '$1')

/** Splits a command line into commands, each a list of words; quotes and backslashes as a shell reads them. */
export function commands(line) {
  const all = []
  const nested = []
  let words = [], word = null, quote = null
  const endWord = () => { if (word !== null) words.push(word); word = null }
  const end = () => { endWord(); if (words.length) all.push(words); words = [] }
  for (let i = 0; i < line.length; i++) {
    const c = line[i]
    if (quote !== "'" && (c === '`' || (c === '$' && line[i + 1] === '('))) { // a command inside a command
      let depth = 1, j = c === '`' ? i + 1 : i + 2
      const from = j
      for (; j < line.length; j++) {
        if (c === '`') { if (line[j] === '`') break } else if (line[j] === '(') depth++
        else if (line[j] === ')' && --depth === 0) break
      }
      nested.push(line.slice(from, j))
      word = (word ?? '') + '\u0000'
      i = j
    } else if (quote) {
      if (c === quote) quote = null
      else if (c === '\\' && quote === '"' && /["\\$`]/.test(line[i + 1] ?? '')) word += line[++i]
      else word += c
    } else if (c === "'" || c === '"') { quote = c; word ??= '' }
    else if (c === '\\' && line[i + 1] === '\n') i++
    else if (c === '\\' && i + 1 < line.length) word = (word ?? '') + line[++i]
    else if (c === '#' && word === null) { while (i + 1 < line.length && line[i + 1] !== '\n') i++ } // a comment, whatever quotes it holds
    else if (/[;&|\n()]/.test(c) || (/[{}]/.test(c) && word === null && /^(\s|$|;)/.test(line.slice(i + 1, i + 2)))) end() // {owner} in an address is a word
    else if (/\s/.test(c)) endWord()
    else word = (word ?? '') + c
  }
  end()
  return [...all, ...nested.flatMap(commands)]
}

const base = (w) => w.replace(/^.*[\\/]/, '').replace(/\.exe$/i, '').toLowerCase()

function git(words) {
  let i = 0
  while (i < words.length && words[i].startsWith('-')) i += /^(-C|-c|--git-dir|--work-tree|--namespace|--exec-path|--config-env)$/.test(words[i]) ? 2 : 1
  if (words.slice(0, i).some((w) => /^alias\./i.test(w))) return 'a Git alias made on the spot'
  const [what, ...rest] = words.slice(i)
  const short = (letter) => rest.some((w) => new RegExp(`^-(?!committer|creator|author|tagger|version|refname|object)[a-zA-Z]*${letter}`).test(w))
  const long = (re) => rest.some((w) => re.test(w))
  if (what === 'push') {
    if (short('f') || long(/^--for/) || rest.some((w) => /^\+./.test(w))) return 'a force-push'
    if (short('d') || long(/^--de/) || rest.some((w) => /^:./.test(w))) return 'deleting a branch or tag on GitHub'
    if (long(/^--(m|pru)/)) return 'a push that can delete branches and tags'
  }
  if (what === 'branch' && (short('[dD]') || long(/^--d/))) return 'deleting a branch'
  if (what === 'tag' && (short('d') || long(/^--d/))) return 'deleting a tag'
  if (what === 'update-ref' && (short('d') || long(/^--stdin/))) return 'deleting a branch or tag'
  if (what === 'filter-branch' || what === 'filter-repo') return 'rewriting history'
  if (what === 'config' && rest.some((w) => /^(alias\.|remote\..*\.(push|mirror)$)/i.test(w)) && rest.some((w) => /force|mirror|delete|^true$|^\+/i.test(w)))
    return 'a Git setting that makes later pushes forced'
  return null
}

/** The GitHub web interface, by gh api, curl or anything else that names a method and an address. */
function web(words) {
  const all = words.join(' ')
  if (/\b(deleteRef|deleteRelease|deleteRepository|updateRefs?|updateRepository)\b/.test(all) && /graphql/i.test(all)) return 'a GitHub request that deletes or forces something'
  const github = base(words[0]) === 'gh' || /api\.github\.com|github\.com\/repos/i.test(all)
  if (!github) return null
  const method = /(?:^|\s)(?:-X|--method|--request)[\s=]*["']?([a-z]+)/i.exec(all)?.[1]?.toUpperCase()
  const repo = /repos\/[^/\s]+\/[^/\s?"']+/i
  if (method === 'DELETE' && (/repos\/[^/\s]+\/[^/\s]+\/(git\/refs|releases|branches)/i.test(all) || new RegExp(repo.source + '/?(\\s|$)', 'i').test(all)))
    return 'deleting a branch, tag, release or repository'
  if (/\/git\/refs/i.test(all) && /\bforce["']?\s*[=:]\s*["']?true/i.test(all)) return 'a forced change of a branch'
  const writes = (method && method !== 'GET') || /(^|\s)(-f|-F|--field|--raw-field|--input|-d|--data\S*|--json)(\s|=|\S)/.test(all.replace(/(^|\s)(--jq|-q|--template|-t)\s+\S.*$/, ''))
  if (writes && /["']?\b(private|visibility)\b["']?\s*[=:]/i.test(all) && repo.test(all)) return 'changing who can see the repository'
  return null
}

function gh(words) {
  const w = words.filter((x, i) => !x.startsWith('-') && !/^(-R|--repo)$/.test(words[i - 1] ?? ''))
  if (w[0] === 'release' && /^delete/.test(w[1] ?? '')) return 'deleting a release'
  if (w[0] === 'repo' && w[1] === 'delete') return 'deleting the repository'
  if (w[0] === 'repo' && w[1] === 'edit' && words.some((x) => x.startsWith('--visibility'))) return 'changing who can see the repository'
  if (w[0] === 'pr' && /^(merge|close)$/.test(w[1] ?? '') && words.some((x) => /^-[a-zA-Z]*d/.test(x) || x.startsWith('--delete-branch'))) return 'deleting a branch'
  if (w[0] === 'repo' && w[1] === 'sync' && words.some((x) => x.startsWith('--force'))) return 'a forced change of a branch'
  return null
}

/** What the command would do that is never done, or null. */
export function neverDo(line, depth = 0) {
  if (depth > 5) return 'a command nested too deeply to read'
  const intoShell = /<<[^\n]*\n/.test(line) && commands(line.split('\n').find((l) => l.includes('<<')) ?? '').some((w) => w.some((x) => /^(ba|z|da)?sh$|^pwsh$/.test(base(x))))
  for (const words of commands(intoShell ? line : withoutHeredocs(line))) {
    for (let i = 0; i < words.length; i++) {
      const name = base(words[i])
      const rest = words.slice(i + 1)
      let found = null
      if (name === 'git') found = git(rest)
      else if (name === 'gh') found = gh(rest) ?? web(words.slice(i))
      else if (/^(ba|z|da)?sh$|^(pwsh|powershell|cmd|eval)$/.test(name)) {
        const script = name === 'eval' ? rest.join(' ') : rest[rest.findIndex((w) => /^(-[a-z]*c|-command|\/c)$/i.test(w)) + 1]
        if (script && (name === 'eval' || rest.some((w) => /^(-[a-z]*c|-command|\/c)$/i.test(w)))) found = neverDo(script, depth + 1)
      }
      if (found) return found
    }
    const found = web(words)
    if (found) return found
  }
  return null
}

/** The planned tool call: shell commands are read; GitHub tools are judged by their name. */
export function judge(call) {
  const name = String(call?.tool_name ?? '')
  const command = call?.tool_input?.command
  if (/^mcp__/i.test(name) && /github/i.test(name) && /delete_?(branch|ref|tag|release|repo)|visibility|force/i.test(name)) return 'a GitHub tool that deletes, forces or changes visibility'
  return typeof command === 'string' ? neverDo(command) : null
}

if (process.argv[1] && fileURLToPath(import.meta.url) === realpathSync(process.argv[1])) {
  let input = ''
  for await (const part of process.stdin) input += part
  let found
  try { found = judge(JSON.parse(input)) } catch (e) { found = `a call the guard could not read (${e.message})` } // in doubt: refused
  if (found) {
    console.error(`Never-do guard: refused, because this is ${found}. The owner's rule: no force-push, no deleting of branches, tags or `
      + 'releases, no rewriting of published history, no change of visibility. Do not try another way; ask the owner.')
    process.exit(2)
  }
}

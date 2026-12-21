// User release notes (inbox 45): what the update banner and the GitHub release show is a short "What's new" written
// for users, never the internal CHANGELOG (owner's 0.10.0 test). This check fails the build when the notes of the
// version in Directory.Build.props are missing, longer than 8 lines, or talk about the team's work.
//   node tools/check-release-notes.mjs [repo folder]      (default: this folder)
import { readFileSync, existsSync } from 'node:fs'
import { join } from 'node:path'

const dir = process.argv[2] ?? '.'
const props = readFileSync(join(dir, 'Directory.Build.props'), 'utf8')
const version = (props.match(/<Version>([^<]+)<\/Version>/) ?? [])[1]?.split('-')[0]
if (!version) { console.error('✗ no <Version> in Directory.Build.props'); process.exit(1) }
const file = join(dir, 'docs', 'release-notes', `${version}.md`)
const problems = []
if (!existsSync(file)) problems.push(`docs/release-notes/${version}.md is missing: write 3-6 plain lines for users`)
else {
  const lines = readFileSync(file, 'utf8').split(/\r?\n/).filter((l) => l.trim().length > 0)
  if (lines.length < 1) problems.push('the notes are empty')
  if (lines.length > 8) problems.push(`${lines.length} lines: at most 8`)
  // Words of the team's work, not of the product (owner, inbox 45).
  const banned = /\b(owners?|checklists?|steps?|tests?|tested|testing|feedback|inbox|reviewer|CI|D-\d+|Q\d+)\b/i
  lines.forEach((l, i) => {
    const m = l.match(banned)
    if (m) problems.push(`line ${i + 1} says "${m[0]}": write for users, not about how the version was made`)
    if (l.length > 160) problems.push(`line ${i + 1} is ${l.length} characters long: keep each line short`)
  })
}
for (const p of problems) console.error(`✗ ${p}`)
if (problems.length > 0) process.exit(1)
console.log(`Release notes for ${version}: fine.`)

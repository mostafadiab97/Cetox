// Which entries of docs/design/requirements.md are named by no test (inbox 114, D-079). A list to work from: it never
// fails the build. A test names its entry in its name (NEV_05) or in the text above it (NEV-05).
//   node tools/list-untested.mjs
import { readFileSync, readdirSync, statSync } from 'node:fs'
import { join, dirname } from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'

/** The entries of the tables: "| NEV-05 | …". Goals (FR-, NFR-) and dropped entries need no test of their own. */
export function entries(markdown) {
  return markdown.split(/\r?\n/).map(line => /^\|\s*([A-Z]{3}-\d{2})\s*\|\s*([^|]*)/.exec(line))
    .filter(m => m && !m[1].startsWith('NFR') && !/^dropped\b/i.test(m[2])).map(m => ({ id: m[1], text: m[2].trim() }))
}

/** Every id a test file names, also written with an underscore. */
export const named = code => new Set([...code.matchAll(/(?<![A-Z])([A-Z]{3})[-_](\d{2})(?!\d)/g)].map(m => `${m[1]}-${m[2]}`))

export function untested(markdown, codes) {
  const all = new Set(codes.flatMap(c => [...named(c)]))
  return entries(markdown).filter(e => !all.has(e.id))
}

const files = dir => readdirSync(dir).filter(n => n !== 'bin' && n !== 'obj').map(n => join(dir, n))
  .flatMap(p => statSync(p).isDirectory() ? files(p) : /\.(cs|mjs)$/.test(p) ? [p] : [])

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const root = join(dirname(fileURLToPath(import.meta.url)), '..')
  const text = readFileSync(join(root, 'docs/design/requirements.md'), 'utf8')
  const gaps = untested(text, files(join(root, 'tests')).map(f => readFileSync(f, 'utf8')))
  console.log(`${entries(text).length} entries, ${gaps.length} named by no test (a list to work from, not a failure):`)
  for (const g of gaps) console.log(`  ${g.id}  ${g.text.slice(0, 110)}`)
}

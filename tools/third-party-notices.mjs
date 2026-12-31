// The notices of everything that ships inside Cetox (review X-11): MIT, BSD, Apache-2.0 and ISC ask that their notice
// travels with every copy. The list comes from what was really published (Cetox.deps.json), so a library that another
// one brings along is never forgotten. A licence outside the allowed four (D-010) fails the build.
//   node tools/third-party-notices.mjs <published folder> [packages folder]   writes THIRD-PARTY-NOTICES.txt into it
import { existsSync, readdirSync, readFileSync, writeFileSync } from 'node:fs'
import { homedir } from 'node:os'
import { join } from 'node:path'

const ALLOWED = new Set(['MIT', 'BSD-2-Clause', 'BSD-3-Clause', 'Apache-2.0', 'ISC'])
const MIT = `Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.`

const out = process.argv[2]
const packages = process.argv[3] ?? process.env.NUGET_PACKAGES ?? join(homedir(), '.nuget', 'packages')
if (!out || !existsSync(join(out, 'Cetox.deps.json'))) {
  console.error('✗ give the published folder (it holds Cetox.deps.json)')
  process.exit(1)
}
const deps = JSON.parse(readFileSync(join(out, 'Cetox.deps.json'), 'utf8'))
const problems = []
const sections = []
const decode = (s) => s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&#xA9;|&#169;/gi, '©').replace(/&amp;/g, '&').trim()
const shipped = Object.entries(deps.libraries).filter(([, l]) => l.type === 'package' || l.type === 'runtimepack').map(([key, l]) => {
  const [id, version] = key.split('/')
  return { id: id.replace(/^runtimepack\./, ''), version, kind: l.type }
}).sort((a, b) => a.id.localeCompare(b.id, 'en'))

for (const { id, version } of shipped) {
  const folder = join(packages, id.toLowerCase(), version.toLowerCase())
  if (!existsSync(folder)) { problems.push(`${id} ${version}: its package is not in ${packages}`); continue }
  const names = readdirSync(folder)
  const spec = readFileSync(join(folder, names.find((n) => /\.nuspec$/i.test(n)) ?? `${id.toLowerCase()}.nuspec`), 'utf8')
  const tag = (name) => decode(spec.match(new RegExp(`<${name}(?:\\s[^>]*)?>([^<]*)</${name}>`, 'i'))?.[1] ?? '')
  const own = spec.match(/<license\s+type="(expression|file)"[^>]*>([^<]+)<\/license>/i)
  const files = names.filter((n) => /^(licen[cs]e|third-?party-?notices?|notice)(\.(txt|md))?$/i.test(n))
  if (own?.[1].toLowerCase() === 'file') {
    const named = own[2].trim().replace(/\\/g, '/')
    if (!files.includes(named) && existsSync(join(folder, named))) files.push(named)
  }
  const read = (n) => readFileSync(join(folder, n), 'utf8').replace(/^\uFEFF/, '').replace(/\r\n/g, '\n').trim()
  const texts = files.map(read)
  // Only its own licence file counts: a notices file quotes the licences of others.
  const ownText = files.filter((n) => /licen[cs]e/i.test(n) || n === own?.[2].trim().replace(/\\/g, '/')).map(read)
  // The licence: what the package says, otherwise what its licence file is (its first words are fixed).
  const licence = own?.[1].toLowerCase() === 'expression' ? own[2].trim()
    : ownText.some((x) => /^(?:\s|(?:The )?MIT License[^\n]*\n|(?:Copyright|\(c\)|©)[^\n]*\n|All rights reserved\.?\n)*Permission is hereby granted, free of charge/.test(x)) ? 'MIT' : tag('licenseUrl') || 'not stated'
  if (!ALLOWED.has(licence)) problems.push(`${id} ${version}: the licence "${licence}" is not one of ${[...ALLOWED].join(', ')} (D-010)`)
  const copyright = tag('copyright') || `Copyright (c) ${tag('authors') || id}`
  if (!texts.length) {
    if (licence === 'MIT') texts.push(`${copyright}\n\n${MIT}`)
    else problems.push(`${id} ${version}: no licence text in its package`)
  }
  sections.push(`${'='.repeat(78)}\n${id} ${version} (${licence})\n${copyright}\n${'='.repeat(78)}\n\n${texts.join('\n\n')}`)
  console.log(`NOTICE ${id} ${version}: ${licence}`)
}
if (!shipped.length) problems.push('no library found in Cetox.deps.json')
if (problems.length) {
  for (const p of problems) console.error(`✗ ${p}`)
  process.exit(1)
}
const text = `Cetox PC uses the free libraries below. Each keeps its own licence. Cetox itself: LICENSE.md of the project.\n\n${sections.join('\n\n\n')}\n`
writeFileSync(join(out, 'THIRD-PARTY-NOTICES.txt'), text.replace(/\n/g, '\r\n'))
console.log(`Third-party notices: ${shipped.length} libraries.`)

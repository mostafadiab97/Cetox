// The privacy check, the antivirus rules and the notices, each run on a small made-up repository.
import assert from 'node:assert/strict'
import { execFileSync, spawnSync } from 'node:child_process'
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join } from 'node:path'
import { test } from 'node:test'
import { fileURLToPath } from 'node:url'
import { deflateRawSync } from 'node:zlib'
import { untested } from '../list-untested.mjs'

const tools = join(dirname(fileURLToPath(import.meta.url)), '..')
const at = '@' // so that this file holds no address itself
const users = 'C:\\' + 'Users\\'

function repo(files, message = 'first') {
  const dir = mkdtempSync(join(tmpdir(), 'cetox-checks-'))
  for (const [path, data] of Object.entries(files)) {
    mkdirSync(dirname(join(dir, path)), { recursive: true })
    writeFileSync(join(dir, path), data)
  }
  const git = (...a) => execFileSync('git', ['-C', dir, '-c', 'user.name=t', '-c', `user.email=t${at}example.com`, '-c', 'commit.gpgsign=false', ...a], { stdio: 'pipe' })
  git('init', '-q')
  git('add', '-A')
  git('commit', '-q', '-m', message)
  return dir
}
function run(script, dir, env = {}, ...more) {
  const r = spawnSync(process.execPath, [join(tools, script), dir, ...more], { encoding: 'utf8', env: { ...process.env, CETOX_PRIVATE_WORDS: '', ...env } })
  return { code: r.status, text: r.stdout + r.stderr }
}
function privacy(files, words = '', message) {
  const dir = repo(files, message)
  try { return run('check-privacy.mjs', dir, { CETOX_PRIVATE_WORDS: words }) } finally { rmSync(dir, { recursive: true, force: true }) }
}
/** A zip with one packed file, as Excel writes it. */
function zip(name, text) {
  const body = deflateRawSync(Buffer.from(text))
  const n = Buffer.from(name)
  const local = Buffer.alloc(30); local.writeUInt32LE(0x04034b50, 0); local.writeUInt16LE(8, 8); local.writeUInt32LE(body.length, 18); local.writeUInt16LE(n.length, 26)
  const central = Buffer.alloc(46); central.writeUInt32LE(0x02014b50, 0); central.writeUInt16LE(8, 10); central.writeUInt32LE(body.length, 20); central.writeUInt16LE(n.length, 28)
  const end = Buffer.alloc(22); end.writeUInt32LE(0x06054b50, 0); end.writeUInt16LE(1, 10); end.writeUInt32LE(46 + n.length, 12); end.writeUInt32LE(30 + n.length + body.length, 16)
  return Buffer.concat([local, n, body, central, n, end])
}
function png(kind, body) {
  const head = Buffer.alloc(8); head.writeUInt32BE(body.length, 0); head.write(kind, 4, 'latin1')
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), head, body, Buffer.alloc(4)])
}

test('a clean repository passes', () => assert.equal(privacy({ 'a.md': `${users}Alex\\Documents and the owner` }).code, 0))

for (const [what, files, words, message] of [
  ['an address', { 'a.md': `mail zork${at}zorkmail.org now` }],
  ['a user folder', { 'a.md': `${users}zorkblat\\Documents` }],
  ['a private word', { 'a.md': 'made by Zorkblat today' }, 'zorkblat'],
  ['a private word with a number', { 'a.md': 'zorkblat97/thing' }, 'zorkblat'],
  ['a private word with a dot and an underscore', { 'a.md': 'see zork_x.blat7 here' }, 'zork_x.blat'],
  ['a private word in another script', { 'a.md': 'by Жоркблат.' }, 'other, жоркблат'],
  ['a private word in a file name', { 'zorkblat.txt': 'x' }, 'zorkblat'],
  ['a private word in a spreadsheet', { 'a.xlsx': zip('xl/sharedStrings.xml', '<t>Zorkblat</t>') }, 'zorkblat'],
  ['a private word in a picture', { 'a.png': png('tEXt', Buffer.from('Author\0Zorkblat', 'latin1')) }, 'zorkblat'],
  ['camera data in a PNG', { 'a.png': png('eXIf', Buffer.from('MM')) }],
  ['camera data in a JPEG', { 'a.jpg': Buffer.from([0xff, 0xd8, 0xff, 0xe1, 0, 4, 1, 2, 0xff, 0xda]) }],
  ['a private word in a commit message', { 'a.md': 'x' }, 'zorkblat', 'Thanks to Zorkblat']
]) test(`the privacy check finds ${what} and does not repeat it`, () => {
  const r = privacy(files, words, message)
  assert.equal(r.code, 1, r.text)
  if (what !== 'a private word in a file name') assert.doesNotMatch(r.text, /zorkblat|жоркблат|zorkmail/i)
  assert.doesNotMatch(r.text, /\d+ letters|\d+ characters/i, 'the length of a private word helps to guess it') // inbox 123
})

test('the privacy check holds no private word in any form, and says when it ran without the list (inbox 123)', () => {
  assert.doesNotMatch(readFileSync(join(tools, 'check-privacy.mjs'), 'utf8'), /['"`][0-9a-f]{16,64}['"`]/)
  assert.match(privacy({ 'a.md': 'x' }).text, /without the private word list/)
  assert.doesNotMatch(privacy({ 'a.md': 'x' }, 'zorkblat').text, /without the private word list/)
})

function rules(path, text) {
  const dir = repo({ [path]: text })
  try { return run('check-no-scripts.mjs', dir) } finally { rmSync(dir, { recursive: true, force: true }) }
}
for (const [what, path, text] of [
  ['a script file', 'tools/x.ps1', ''],
  ['a program started in a new place', 'src/New.cs', 'Process.Start(x);'],
  ['a command window', 'src/Cetox.App/Links.cs', 'new ProcessStartInfo("cmd.exe", "/c dir")'],
  ['a plain copy', 'src/New.cs', 'File.Copy(Environment.ProcessPath!, temp);'],
  ['code loaded at run time', 'src/New.cs', 'Assembly.LoadFrom(path);'],
  ['a new way online', 'src/New.cs', 'new HttpClient()'],
  ['a single-file program', 'src/A.csproj', '<PublishSingleFile>true</PublishSingleFile>'],
  ['administrator rights at start', 'src/app.manifest', '<requestedExecutionLevel level="requireAdministrator" />']
]) test(`the antivirus rules refuse ${what}`, () => assert.equal(rules(path, text).code, 1))
test('the antivirus rules let the known places and comments pass', () => {
  assert.equal(rules('src/Cetox.App/Links.cs', 'Process.Start(new ProcessStartInfo(url));').code, 0)
  assert.equal(rules('src/New.cs', '  /// never "cmd.exe", never Process.Start(x)').code, 0)
})

function notices(licence, extra = {}) {
  const dir = mkdtempSync(join(tmpdir(), 'cetox-notices-'))
  const put = (p, t) => { mkdirSync(dirname(join(dir, p)), { recursive: true }); writeFileSync(join(dir, p), t) }
  put('out/Cetox.deps.json', JSON.stringify({ libraries: { 'Cetox/1': { type: 'project' }, 'Some.Lib/1.2.3': { type: 'package' } } }))
  put('packages/some.lib/1.2.3/some.lib.nuspec', `<package><metadata><authors>Ann</authors>${licence}<copyright>(c) Ann</copyright></metadata></package>`)
  for (const [n, t] of Object.entries(extra)) put(`packages/some.lib/1.2.3/${n}`, t)
  try { return run('third-party-notices.mjs', join(dir, 'out'), {}, join(dir, 'packages')) } finally { rmSync(dir, { recursive: true, force: true }) }
}
test('notices: an allowed licence passes, others and missing texts fail', () => {
  assert.equal(notices('<license type="expression">MIT</license>').code, 0)
  assert.equal(notices('<license type="file">LICENSE.txt</license>', { 'LICENSE.txt': 'Permission is hereby granted, free of charge, to' }).code, 0)
  assert.equal(notices('<license type="expression">GPL-3.0-only</license>').code, 1)
  assert.equal(notices('<license type="expression">Apache-2.0</license>').code, 1) // its text must be there
  assert.equal(notices('').code, 1)
  const grant = 'Permission is hereby granted, free of charge, to'
  assert.equal(notices('<license type="file">LICENSE.txt</license>', { 'LICENSE.txt': `The MIT License (MIT)\r\n\r\nCopyright (c) Ann\r\n\r\nAll rights reserved.\r\n\r\n${grant}` }).code, 0)
  assert.equal(notices('<license type="file">LICENSE.txt</license>', { 'LICENSE.txt': `Proprietary. All rights reserved.\nParts of it: ${grant}` }).code, 1)
  assert.equal(notices('<license type="file">LICENSE.txt</license>', { 'LICENSE.txt': 'Proprietary. All rights reserved.', 'THIRD-PARTY-NOTICES.txt': 'Permission is hereby granted, free of charge, to' }).code, 1)
})

test('every safety rule that is broken on purpose is still in the code as written there', () => {
  const r = spawnSync(process.execPath, [join(tools, 'break-rules.mjs'), 'check'], { encoding: 'utf8', cwd: join(tools, '..') })
  assert.equal(r.status, 0, r.stdout + r.stderr)
})

test('the list of entries without a test knows names, comments, goals and dropped entries', () => {
  const table = '| NEV-01 | a |\n| NEV-02 | b |\r\n| ACT-03 | c |\n| ACT-04 | dropped: d |\n| NFR-01 | goal |\ntext NEV-09'
  assert.deepEqual(untested(table, ['void NEV_01_x()', '// Requirement: ACT-03']).map(e => e.id), ['NEV-02'])
})

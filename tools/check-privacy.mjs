// Privacy check (P-002, adopted from the owner's earlier project): the files of this repository must contain no
// personal data: no real e-mail addresses, no user folders of a real PC, none of the personal / account names the owner
// listed. Write "the owner", use made-up data in tests.
// Checked: every current text file, the text inside .xlsx / .docx files, the hidden notes inside pictures (camera,
// place, author), and the messages of the newest commits. Not checked: what a picture or a PDF shows.
//
// The names (review X-07): in the secret CETOX_PRIVATE_WORDS on the Git host (words separated by spaces, commas or new
// lines), so the public repository does not hold them in any form. Until that secret exists, the old list of short
// hashes below is used as well; hashes of short names can be guessed, so the list goes when the secret is there. A run
// without the secret (a fork, this folder on a PC) says so.
//   node tools/check-privacy.mjs [repo folder]      (default: this folder)
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { inflateRawSync, inflateSync } from 'node:zlib'

const dir = process.argv[2] ?? '.'
const ALLOWED_EMAILS = [
  /^noreply@anthropic\.com$/i, // the commit attribution in project instructions
  /@users\.noreply\.github\.com$/i, // GitHub's private addresses (e.g. Dependabot)
  /@example\.(com|org|net|invalid)$/i, // test data
  /\.(test|invalid|example|localhost)$/i // reserved names that can never be real addresses
]
// The old list, until the secret exists (see above). Nothing new goes in here.
const FORBIDDEN = new Set([
  '22cf646f672fabfd',
  '8e3ff8e75ef5cfc9',
  '18f57e45e0d378a0',
  '623e586304e47903',
  '96a26fc3089e1e70',
  'aa4b1e5171bb8d1b',
  '0adae15547c17aad',
  '21065bb9d6812930'
])
const hash = (w) => createHash('sha256').update(w).digest('hex').slice(0, 16)
const git = (...a) => execFileSync('git', ['-C', dir, ...a], { encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 })
// not read as text: a chance run of bytes can look like an e-mail address
const BINARY = /\.(png|jpg|jpeg|gif|ico|xlsx|zip|exe|woff2?|ttf|mp4|webm|wav|flac|mp3|m4a|otf|docx|pdf)$/i

const WORDS = new Set((process.env.CETOX_PRIVATE_WORDS ?? '').toLowerCase().normalize('NFC').split(/[\s,;]+/).filter((w) => w.length >= 3))
// User folders in examples and tests: made-up people, placeholders, and Windows' own.
const MADE_UP = new Set(['alex', 'bob', 'sam', 'kim', 'anna', 'someone', 'user', 'username', 'you', 'me', 'name', 'other', 'public', 'default', 'all', 'runneradmin', 'x', 'a', 'b', 'test', 'example', 'colleague',
  'u', 'alex.smith', 'someoneelse', 'someon', 'johnsm'])

const problems = []

/** Every rule for one piece of text; `where` names the file or the commit, never the word found. */
function checkText(text, where) {
  for (const e of new Set(text.match(/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}/g) ?? [])) {
    if (ALLOWED_EMAILS.some((r) => r.test(e)) || /\.(png|svg|js|ts|mjs)$/i.test(e)) continue
    problems.push(`${where}: an e-mail address`)
  }
  const lower = text.toLowerCase().normalize('NFC')
  // Any script's letters, and also the pieces between digits and hyphens ("name97", "first-last").
  const words = new Set((lower.match(/[\p{L}\p{M}\p{N}-]+/gu) ?? []).flatMap((w) => [w, ...w.split('-'), ...w.split(/[\d-]+/)]))
  for (const w of words)
    if (w && (WORDS.has(w) || FORBIDDEN.has(hash(w)))) problems.push(`${where}: a personal or account name (${w.length} letters long)`)
  // A listed word with a dot or an underscore in it ("first.last") is looked for as it stands.
  for (const w of WORDS) if (/[^\p{L}\p{M}\p{N}-]/u.test(w) && lower.includes(w)) problems.push(`${where}: a personal or account name (${w.length} letters long)`)
  for (const m of lower.matchAll(/\b[a-z]:[\\/]+users[\\/]+([\p{L}\p{N}][\p{L}\p{N}._-]*)/gu))
    if (!MADE_UP.has(m[1].replace(/[._-]+$/, ''))) problems.push(`${where}: the user folder of a PC (use C:\\Users\\Alex in examples)`)
}

/** The text parts of an .xlsx or .docx (a zip of XML files). */
function officeText(data) {
  const parts = []
  let end = data.lastIndexOf(Buffer.from('PK\x05\x06', 'latin1'))
  if (end < 0) return ''
  let at = data.readUInt32LE(end + 16)
  for (let n = data.readUInt16LE(end + 10); n > 0; n--) {
    const [method, size, nameLength, extra, comment, local] = [data.readUInt16LE(at + 10), data.readUInt32LE(at + 20), data.readUInt16LE(at + 28), data.readUInt16LE(at + 30), data.readUInt16LE(at + 32), data.readUInt32LE(at + 42)]
    const name = data.toString('utf8', at + 46, at + 46 + nameLength)
    if (/\.(xml|rels)$/i.test(name)) {
      const start = local + 30 + data.readUInt16LE(local + 26) + data.readUInt16LE(local + 28)
      const raw = data.subarray(start, start + size)
      parts.push((method === 8 ? inflateRawSync(raw) : raw).toString('utf8').replace(/<[^>]*>/g, ' '))
    }
    at += 46 + nameLength + extra + comment
  }
  return parts.join('\n')
}

/** Notes hidden inside a picture: the text of a PNG's text parts; for camera data (EXIF, XMP) only that it is there. */
function pictureNotes(data, name) {
  const found = { text: '', camera: false }
  if (/\.png$/i.test(name) && data.length > 8) {
    for (let at = 8; at + 12 <= data.length;) {
      const size = data.readUInt32BE(at)
      const kind = data.toString('latin1', at + 4, at + 8)
      const body = data.subarray(at + 8, at + 8 + size)
      if (kind === 'eXIf') found.camera = true
      if (kind === 'tEXt') found.text += body.toString('latin1') + '\n'
      if (kind === 'zTXt') { const z = body.indexOf(0); try { found.text += inflateSync(body.subarray(z + 2)).toString('latin1') + '\n' } catch { found.camera = true } }
      if (kind === 'iTXt') found.text += body.toString('utf8') + '\n'
      at += 12 + size
    }
  } else if (/\.jpe?g$/i.test(name)) {
    for (let at = 2; at + 4 <= data.length && data[at] === 0xff && data[at + 1] !== 0xda;) {
      const size = data.readUInt16BE(at + 2)
      if (data[at + 1] === 0xe1) found.camera = true // APP1: EXIF or XMP
      at += 2 + size
    }
  }
  return found
}

// The libraries' own licence texts, authors' addresses included, must stay as written; none is in the repository today.
const files = git('ls-files', '-z').split('\0').filter((f) => f && f !== 'THIRD-PARTY-NOTICES.txt')
for (const f of files) {
  let data
  try {
    data = readFileSync(join(dir, f))
  } catch {
    continue // deleted in the working folder
  }
  checkText(f, 'a file name')
  if (/\.(xlsx|docx)$/i.test(f)) checkText(officeText(data), f)
  else if (/\.(png|jpe?g)$/i.test(f)) {
    const notes = pictureNotes(data, f)
    checkText(notes.text, `${f} (notes inside the picture)`)
    if (notes.camera) problems.push(`${f}: camera data inside the picture (it can hold a place and a name); save it again without`)
  } else if (!BINARY.test(f)) checkText(data.toString('utf8'), f)
}
// The newest messages: published ones cannot be changed any more, so older ones are not looked at again every day.
let messages = 0
for (const m of git('log', '-n', '50', '--format=%h%x01%B%x00').split('\0')) {
  const [id, body] = m.trim().split('\x01')
  if (!body) continue
  messages++
  checkText(body, `the message of commit ${id}`)
}
if (problems.length) {
  for (const p of new Set(problems)) console.error(`✗ ${p}`)
  console.error(`\n${new Set(problems).size} privacy problem(s): remove personal names, account names, user folders and e-mail addresses.`)
  process.exit(1)
}
console.log(`Privacy check passed (${files.length} files, ${messages} commit messages${WORDS.size ? `, ${WORDS.size} private words` : '; without the private word list, only the old one'}).`)

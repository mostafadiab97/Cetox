// The owner's rule (lesson L-01): no batch, command, PowerShell or VBScript files in this repository. In the earlier
// project an antivirus flagged such a script (it copied itself to %TEMP% and started an .exe — the pattern
// of a malware "dropper") even inside .git/objects. Use Node scripts (tools/*.mjs) instead. Runs in CI.
//   node tools/check-no-scripts.mjs [repo folder]      (default: this folder)
// It also checks the product's source for what antivirus programs watch (second review, L-01): programs are started in a
// few known places only, never a command window or a script program, and Cetox never copies program files, loads code
// at run time or downloads anything itself. A new place is added here on purpose, with its reason.
import { execFileSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'

const dir = process.argv[2] ?? '.'
const SCRIPT = /\.(bat|cmd|ps1|vbs)$/i
const listed = execFileSync('git', ['-C', dir, 'ls-files', '--cached', '--others', '--exclude-standard'], { encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 })
const found = listed.split('\n').filter((f) => SCRIPT.test(f))
for (const f of found) console.error(`✗ ${f}: a .bat / .cmd / .ps1 / .vbs file — not allowed (antivirus heuristics); write a Node script (tools/*.mjs)`)
if (found.length > 0) {
  console.error(`\n${found.length} script file(s) found. See docs/process/lessons-adopted.md, L-01.`)
  process.exit(1)
}

/** Where the product may start a program, and which one. */
const STARTS = new Map([
  ['src/Cetox.Windows/AdminHelper.cs', "Cetox's own file, with Windows' prompt"],
  ['src/Cetox.Windows/AppCloser.cs', 'the program the user just closed, for Undo'],
  ['src/Cetox.Windows/FolderOpener.cs', "Windows' Explorer, by its full path"],
  ['src/Cetox.App/Links.cs', 'a page of the project in the browser'],
  ['src/Cetox.App/Pages/WindowsPage.xaml.cs', "a page of Windows' Settings"],
  ['src/Cetox.App/Pages/CleanupPage.xaml.cs', "the Recycle Bin and a page of Windows' Settings"]
])
/** Files that name script programs without starting them: to show them in a list, or to leave their folders alone. */
const NAMES_ONLY = new Set(['src/Cetox.Core/Processes/AppUsage.cs', 'src/Cetox.Core/Actions/AdminCatalog.cs'])
const ONLINE = new Set(['src/Cetox.Windows/NetworkProbe.cs'])
const SHELLS = /"[^"\n]*\b(cmd|powershell|pwsh|wscript|cscript|mshta|rundll32|regsvr32|schtasks|certutil|bitsadmin)(\.exe)?\b[^"\n]*"/i

/** What is wrong with one source file of the product. */
export function sourceProblems(path, text) {
  const code = text.replace(/^\s*\/\/.*$/gm, '') // comments may name them
  const out = []
  if (/\bProcess\.Start\(|\bProcessStartInfo\b|\bShellExecute(Ex)?W?\(|\bCreateProcessW?\(/.test(code) && !STARTS.has(path)) out.push('starts a program in a new place')
  if (SHELLS.test(code) && !NAMES_ONLY.has(path)) out.push('names a command window or script program')
  if (/\bFile\.Copy\(|\bCopyFile(Ex)?W?\(/.test(code)) out.push('copies files with a plain copy (Cetox never copies itself)')
  if (/\bAssembly\.(Load|LoadFrom|LoadFile|UnsafeLoadFrom)\(|\bAssemblyLoadContext\b|\bCSharpScript\b/.test(code)) out.push('loads code at run time')
  if (/\b(HttpClient|WebClient|HttpWebRequest|TcpClient|URLDownloadToFileW?)\b/.test(code) && !ONLINE.has(path)) out.push('goes online in a new place')
  if (/<PublishSingleFile>\s*true/i.test(code)) out.push('a single-file program unpacks itself into the temporary folder')
  if (/requestedExecutionLevel[^>]*level="(?!asInvoker")/.test(code)) out.push('asks for administrator rights at every start')
  return out
}

const source = listed.split('\n').filter((f) => /^src\/.*\.(cs|xaml|csproj|manifest)$/.test(f))
let wrong = 0
for (const f of source) for (const p of sourceProblems(f, readFileSync(join(dir, f), 'utf8'))) { wrong++; console.error(`✗ ${f}: ${p}`) }
if (wrong) {
  console.error(`\n${wrong} place(s) that antivirus programs watch. See docs/process/lessons-adopted.md, L-01.`)
  process.exit(1)
}
console.log(`No batch or PowerShell files; ${source.length} source files keep the antivirus rules.`)

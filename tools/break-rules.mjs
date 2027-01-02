// Tests for the tests (inbox 112, D-079): breaks one safety rule at a time in the source, runs the tests, and puts the
// file back. A fault no test notices is a gap: "NOT NOTICED". Run it in a clean copy only; it refuses changed files.
//   node tools/break-rules.mjs core|windows [--only <text>] [--part 1/4] [-- <test command>]
//   node tools/break-rules.mjs check      only looks whether every rule is still in the code as written here (quick)
// On GitHub: run the workflow "ci" by hand on a branch with "faults" ticked (Windows; about 25 minutes).
import { execFileSync, spawnSync } from 'node:child_process'
import { readFileSync, writeFileSync } from 'node:fs'

const core = 'src/Cetox.Core/', win = 'src/Cetox.Windows/'
const STATUS = core + 'Status/StatusChecks.cs', PLAN = core + 'Actions/Planning.cs', RUN = core + 'Actions/ActionRunner.cs', ADMIN = core + 'Actions/AdminCatalog.cs'
const FILES = win + 'FileActions.cs', HOLD = win + 'HoldingStore.cs', BIN = win + 'RecycleBin.cs'
/** [group, requirement, what is broken, file, text that is there once, broken text] */
const FAULTS = [
  ['core', 'STA-02', 'antivirus out of date shown as fine', STATUS, 'active.Any(a => a.UpToDate == false)', 'active.Any(a => a.Name.Length == 0)'],
  ['core', 'STA-01', 'antivirus state unknown shown as on', STATUS, 'Where(a => a.Enabled == true)', 'Where(a => a.Enabled != false)'],
  ['core', 'STA-01', 'antivirus state unknown shown as a problem', STATUS, 's.Antivirus.Any(a => a.Enabled is null)', 's.Antivirus.Any(a => a.Name.Length == 0)'],
  ['core', 'STA-02', 'firewall off shown as fine', STATUS, 't.CheckFirewall, CheckState.Attention', 't.CheckFirewall, CheckState.Fine'],
  ['core', 'STA-01', 'disk health unknown shown as healthy', STATUS, '_ => new(CheckArea.Hardware, t.CheckDisk(name), CheckState.Unknown, t.CouldNotRead)', '_ => new(CheckArea.Hardware, t.CheckDisk(name), CheckState.Fine, t.DiskHealthy)'],
  ['core', 'UPD-07', 'a check for updates waits for ever', core + 'Updates/UpdateFlow.cs', 'asked.WaitAsync(limit)', 'asked.WaitAsync(TimeSpan.FromMinutes(limit.TotalMinutes + 1))'],
  ['core', 'COD-03', 'an unknown error code is called no code', core + 'Errors/ErrorCodes.cs', ': new(ErrorAnswerKind.Unknown, shown)', ': new(ErrorAnswerKind.NotACode)'],
  ['core', 'HWA-02', 'one measured day is enough for advice about memory', core + 'Hardware/HardwareAdvisor.cs', 'DaysNeeded = 5', 'DaysNeeded = 1'],
  ['core', 'HWA-04', 'a drive whose health could not be read is called fine', core + 'Hardware/HardwareAdvisor.cs', 'drive.Health == DiskHealth.Unknown', 'drive.Health == DiskHealth.Unknown && free is null'],
  ['core', 'LOK-13', 'an empty category is open after a look', core + 'Cleanup/CleanupTabs.cs', '&& !i.IsEmpty)', '&& i.Files >= 0)'],
  ['core', 'WAY-04', 'what is already in the bin is ignored', PLAN, 'Used + batchBytes <= Capacity', 'batchBytes <= Capacity'],
  ['core', 'DUP-06', 'the guard is asked only about the first file of a copied folder', PLAN, '?? files.Select(f => refuse(', '?? files.Take(1).Select(f => refuse('],
  ['core', 'NEV-05', 'files that did not arrive in the bin are not noticed', PLAN, 'Math.Max(0, handed - gained)', 'Math.Max(0, gained - gained)'],
  ['core', 'ACT-01', 'the batch runs without its log line', RUN, 'if (!written)', 'if (!written && plan.Files.Count == 0)'],
  ['core', 'REV-03', 'a file changed since the review goes', RUN, 'if (!unchanged)', 'if (!unchanged && f.Size < 0)'],
  ['core', 'DUP-05', 'a duplicate goes although the kept copy differs', RUN, 'if (equal == false)', 'if (equal == false && f.Size < 0)'],
  ['core', 'DUP-05', 'a duplicate goes although the kept copy could not be read', RUN, 'if (equal is null)', 'if (equal is null && f.Size < 0)'],
  ['core', 'ADM-04', 'the helper takes files it did not list', ADMIN, 'plan.Files.Any(f => !own.Contains(f))', 'plan.Files.All(f => !own.Contains(f) && f.Size < 0)'],
  ['core', 'LOK-08', 'a folder used since the batch gets its old date', core + 'Actions/Holding.cs', 'was == AfterUtc || was == ChangedUtc ? ChangedUtc : was', 'was == AfterUtc || was == ChangedUtc ? ChangedUtc : ChangedUtc'],
  ['core', 'NEV-07', 'names below a temporary folder show in the copied log', core + 'Diagnostics/DiagnosticLog.cs', 'keep = Math.Min(keep, temp + 1);', 'keep = Math.Min(keep, temp + 3);'],
  ['core', 'DUP-08', 'only the endings of files say whose data it is', core + 'Cleanup/OwnData.cs', 'if (Files.Contains(name)) return true;', 'if (name.Length == 0) return true;'],
  ['core', 'DUP-08', 'the names of folders do not count', core + 'Cleanup/OwnData.cs', 'if (HoldsFolder(parts[i])) return true;', 'if (parts[i].Length == 0) return true;'],
  ['core', 'DUP-11', 'every copy is ticked and a file of the same size that differs counts as a copy that stays', core + 'Actions/LastCopies.cs', 'print(p, size, default, false) == head && print(p, size, default, true) == whole', 'p.Length > 0'],
  ['core', 'DUP-11', 'files that only begin the same are called identical', core + 'Actions/LastCopies.cs', 'Same(alike, f => print(f.Path, size, f.ChangedUtc, true))', 'Same(alike, f => print(f.Path, size, f.ChangedUtc, false))'],
  ['core', 'SPC-03', 'a folder new since the last scan is given an exact number', core + 'Watch/SpaceHistory.cs', '{ AtLeast = true }', '{ AtLeast = false }'],
  ['core', 'ACT-08', 'a folder with a dot at the end is called unreadable on Space', core + 'Space/SpaceScanner.cs', 'odd++;', 'unreadable++;'],
  ['core', 'DUP-05', 'a kept copy that is gone is called a fault of Cetox', core + 'Actions/Models.cs', 'if (Files.Count(f => f.KeptCopy) is var kept and > 0)', 'if (Files.Count(f => f.KeptCopy) is var kept and < 0)'],
  ['core', 'CHK-01', 'places of the administrator are cleaned as a whole without one', PLAN, 'CleanupRisk.Safe or CleanupRisk.CheckFirst && loc', 'not CleanupRisk.YourFiles && loc'],
  ['core', 'CHK-03', 'old downloads are not offered one by one', core + 'Cleanup/CleanupWays.cs', 'CleanupCatalog.OldDownloads or CleanupCatalog.BigOldFiles', 'CleanupCatalog.BigOldFiles'],

  ['core', 'APP-03', 'a Store app gets a tick box', core + 'Startup/StartupItem.cs', ' && Source != StartupSource.StoreApp', ''],
  ['core', 'APP-03', 'tasks of Windows itself are listed', core + 'Startup/SignInTask.cs', 'path.StartsWith(WindowsFolder', 'path.EndsWith(WindowsFolder'],
  ['core', 'APP-03', 'a task of another user is listed', core + 'Startup/SignInTask.cs', '|| isThisUser(u))', '|| u.Length > 0)'],
  ['core', 'MAP-01', 'a folder gets an area too small to hit', core + 'Space/SpaceMap.cs', 'if (shown == 0 || tiles', 'if (shown >= 0 || tiles'],
  ['core', 'NEV-01', 'files in another cloud folder may go', core + 'Actions/SafetyGuard.cs', 'foreach (var p in _cloud)', 'foreach (var p in _cloud.Take(0))'],
  ['core', 'NEV-07', 'a task named after the account is shown in the report', core + 'Reports/HealthReport.cs', 'Diagnostics.DiagnosticMask.Mask(t, item.Name, UserProfile, UserName, MachineName)', 'Diagnostics.DiagnosticMask.Mask(t, item.Name, UserProfile, null, null)'],
  ['core', 'APP-04', 'advice to keep a program with a trusted name in a wrong place', core + 'Startup/StartupHelp.cs', '? help : null;', '? help : help;'],
  ['core', 'NEV-06', 'an unknown state of a Store app is shown as off', core + 'Startup/StoreStartup.cs', '_ => null }', '_ => false }'],
  ['core', 'HLD-12', 'the list of a very large cleaning grows past what can be read back', core + 'Actions/HoldingParts.cs', 'if (used > 0 && used + room > partBytes)', 'if (used > 0 && used + room < 0)'],
  ['core', 'WAY-09', 'the holding area is offered without room for its list', PLAN, 'windows.Free < own)', 'windows.Free < 0)'],

  ['windows', 'LOK-05', 'a folder that could not be read is not counted', core + 'Cleanup/CleanupCatalog.cs', 'return unread ? FolderUse.NotReadable : FolderUse.Quiet;', 'return FolderUse.Quiet;'],
  ['windows', 'ACT-08', 'a name Windows cannot handle is listed', core + 'Cleanup/CleanupMeasurer.cs', 'if (!PlainName(e.Name))', 'if (!PlainName(e.Name) && dir.Length == 0)'],
  ['windows', 'LOK-08', 'after a hard end a date a program left is taken for Cetox\'s own', HOLD, 'now <= mirror + SameMove)', 'now >= mirror - SameMove)'],
  ['windows', 'LOK-08', 'after a hard end Cetox does not know its own folder dates', HOLD, 'now <= mirror + SameMove)', 'now < mirror - SameMove - SameMove)'],
  ['windows', 'NEV-06', 'a shortcut that says no program is called missing', win + 'StartupProbe.cs', 'StartupSource.StartupFolder, enabled, null, null, FileExists: true)', 'StartupSource.StartupFolder, enabled, null, null, FileExists: false)'],
  ['windows', 'CHK-03', 'a download of this week is offered as an old one', win + 'YourFilesPlanner.cs', 'f.Changed <= (now - loc.OlderThan!.Value).UtcDateTime', 'f.Changed <= now.UtcDateTime'],
  ['windows', 'ACT-03', 'a file that is only online is opened', FILES, 'if (FileFacts.OnlineOnly((FileAttributes)info.FileAttributes))', 'if (size < 0)'],
  ['windows', 'ACT-07', 'a place that is linked elsewhere is planned', PLAN, 'if (elsewhere?.Invoke(folder) == true) continue;', 'if (elsewhere?.Invoke(folder) == true && list.Count < 0) continue;'],
  ['windows', 'NEV-08', 'an online-only copy is downloaded to compare it', FILES, 'if (FileFacts.IsCloudOnly(kept) || FileFacts.IsCloudOnly(other)) return null;', 'if (kept.Length == 0) return null;'],
  ['windows', 'ACT-07', 'a folder behind a link is called the real one', FILES, 'return !handle.IsInvalid && !SamePlace(handle, folder);', 'return handle.IsInvalid && !SamePlace(handle, folder);'],
  ['windows', 'DUP-08', 'own data in Program Files is offered as a leftover', win + 'ProgramLeftovers.cs', '&& !userData && bytes', '&& bytes'],
  ['windows', 'DUP-08', 'own data in AppData is offered as a leftover', core + 'Cleanup/CleanupMeasurer.cs', '!denied && !userData && bytes', '!denied && bytes'],
  ['windows', 'APP-01', 'a startup entry that is gone counts as turned off', win + 'StartupSwitch.cs', 'if (Gone(item,', 'if (key.Length == 0 && Gone(item,'],
  ['windows', 'APP-03', 'a task of Windows itself can be switched', win + 'ScheduledTasks.cs', 'if (SignInTask.IsWindowsOwn(path)) return "unusual"', 'if (path.Length == 0) return "unusual"'],
  ['windows', 'ACT-01', 'the later parts of a large cleaning are not in the log before the first file', HOLD, 'if (runner.Begin(parts[i])) continue;', 'if (i > 0 || runner.Begin(parts[i])) continue;'],
  ['windows', 'HLD-12', 'after a hard end the parts that had ended are not counted', HOLD, 'ended.Concat(same', 'ended.Take(0).Concat(same'],
  ['windows', 'LOK-08', 'a folder shared by two parts of a large cleaning does not get its date back', HOLD, 'if (parts.Count > 1) ShareDates(plan.Id);', 'if (parts.Count < 0) ShareDates(plan.Id);'],
  ['windows', 'HLD-12', 'after an unknown error the next part of a large cleaning runs', HOLD, 'broken = result.Broken;', 'broken = result.Broken && !result.Started;'],
  ['windows', 'LOK-08', 'a date a program left is passed on to the other parts as Cetox\'s own', HOLD, 'd.AfterUtc == d.ChangedUtc;', 'd.AfterUtc == d.ChangedUtc && d.Path.Length == 0;'],
  ['windows', 'ACT-06', 'a part that was done but has no closing line is not counted', HOLD, 'else if (!File.Exists(IndexPath(note.Batch)))', 'else if (note.Batch.Length == 0)'],
  ['windows', 'HLD-01', 'the held copy is not compared', FILES, 'if (!same) throw', 'if (!same && hash.Length == 0) throw'],
  ['windows', 'HLD-02', 'a changed held copy is put back', FILES, 'expectedSha256 is not null && !string', 'expectedSha256 is "none" && !string'],
  ['windows', 'NEV-03', 'a move may overwrite a file', FILES, 'Win32Path(target), MoveFileWriteThrough)', 'Win32Path(target), MoveFileWriteThrough | 1)'],
  ['windows', 'REV-03', 'the changed time is not compared', FILES, 'changed != expected)', 'changed.Year < expected.Year - 500)'],
  ['windows', 'REV-03', 'the size is not compared', FILES, '|| length != size', '|| length < 0 - size'],
  ['windows', 'ACT-07', 'a file reached through a link is taken', FILES, 'if (!SamePlace(handle, path))', 'if (!SamePlace(handle, path) && size < 0)'],
  ['windows', 'NEV-04', 'a file with other names on the disk is taken', FILES, 'info.NumberOfLinks > 1)', 'info.NumberOfLinks > 1000)'],
  ['windows', 'ACT-02', 'a file in use is called an error', FILES, 'ErrorSharingViolation or ErrorLockViolation => new ActResult(ActKind.InUse)', 'ErrorSharingViolation or ErrorLockViolation => new ActResult(ActKind.Failed)'],
  ['windows', 'HLD-02', 'the file comes back with today\'s date', FILES, 'File.SetLastWriteTimeUtc(partial, facts.WrittenUtc);', '_ = facts.WrittenUtc;'],
  ['windows', 'ACT-05', 'a full drive is called an error of the file', FILES, 'when (IsDiskFull(ex))', 'when (IsDiskFull(ex) && target.Length == 0)'],
  ['windows', 'ACT-10', 'a log with an unfinished batch is put aside', win + 'ActionLogFile.cs', 'if (ActionLogFormat.AnyUnfinished(Each(Path)))', 'if (ActionLogFormat.AnyUnfinished([]))'],
  ['windows', 'ACT-09', 'files put aside do not come back after an uninstall', win + 'ActionLogFile.cs', 'foreach (var n in numbers) Replace(', 'foreach (var n in numbers.Take(0)) Replace('],
  ['windows', 'DUP-10', 'the review lists duplicates from another size than the chosen one', win + 'YourFilesPlanner.cs', 'DuplicateCache.Find(roots, duplicatesFrom,', 'DuplicateCache.Find(roots, CleanupProbe.DuplicateMin,'],
  ['windows', 'REV-02', 'an empty folder that was not part of the copy goes', FILES, 'if (!PartOfCopy(d))', 'if (!PartOfCopy(d) && d.Length == 0)'],
  ['windows', 'ACT-08', 'a path too long for the bin is handed to it', FILES, 'file.Path.Length >= 260', 'file.Path.Length >= 26000'],
  ['windows', 'NEV-05', 'the Recycle Bin deletes for good', BIN, 'fFlags = FofAllowUndo | ', 'fFlags = '],
  ['windows', 'REV-02', 'Windows takes connected files along', BIN, ' | FofNoConnectedElements | ', ' | '],
  ['windows', 'NEV-05', 'an odd answer counts as moved', BIN, '|| inBin() ?', '|| code > 0 ?'],
  ['windows', 'WAY-07', 'the company rule against the bin is ignored', BIN, '&& v != 0) return true', '&& v == 77) return true'],
  ['windows', 'WAY-04', 'a bin the user switched off counts as there', BIN, 'if (off || capacity <= 0', 'if (capacity <= 0'],
  ['windows', 'HLD-03', '"leave it held" restores anyway', HOLD, 'if (conflict == RestoreConflict.Skip)', 'if (conflict == RestoreConflict.Skip && f.Size < 0)'],
  ['windows', 'HLD-02', 'a held file without a fingerprint is put back', HOLD, 'if (f.Sha256 is null)', 'if (f.Sha256 is null && f.Size < 0)'],
  ['windows', 'ACT-01', 'a restore runs without its log line', HOLD, 'if (here[i] is not { } m || _log.Append(', 'if (here[i] is not { } m || i >= 0 || _log.Append('],
  ['windows', 'HLD-09', 'a batch starts although its list was not written', HOLD, 'return !ListNotWritten;', 'return true;'],
  ['windows', 'HLD-07', 'a batch whose list could not be read back starts', HOLD, 'ListNotWritten = tooLarge || !Write(m);', 'ListNotWritten = !Write(m);'],
  ['windows', 'HLD-10', 'a holding folder open to other accounts is used', HOLD, 'return "the account\'s holding folder is open to other accounts";', '_ = rule.InheritanceFlags;'],
  ['windows', 'HLD-10', 'a holding folder that inherits its permissions is used', HOLD, 'if (!acl.AreAccessRulesProtected) return', 'if (!acl.AreAccessRulesProtected && mine.Length == 0) return'],
  ['windows', 'ACT-07', 'a holding folder that is a link is used', HOLD, 'if (IsLink(mine)) return', 'if (IsLink(mine) && mine.Length == 0) return'],
  ['windows', 'HLD-09', 'after a crash the held copy goes without comparing it', HOLD, 'if (Fingerprint(held) is { } a && a == Fingerprint(original))', 'if (Fingerprint(held) is { } a && a.Length > 0)'],
  ['windows', 'LOK-08', 'folders keep today\'s date after a restore', HOLD, 'Directory.SetLastWriteTimeUtc(d.Path, d.Back(was));', '_ = d.Back(was);']
]

const args = process.argv.slice(2)
const split = args.indexOf('--')
const own = split >= 0 ? args.slice(split + 1) : null
if (args[0] === 'check') {
  const gone = FAULTS.filter(([, , , file, from]) => readFileSync(file, 'utf8').split(from).length !== 2)
  for (const [, id, what, file] of gone) console.error(`✗ ${id} ${what}: not found once in ${file}`)
  console.log(`${FAULTS.length - gone.length} of ${FAULTS.length} rules are in the code as written here.`)
  process.exit(gone.length ? 1 : 0)
}
const only = args.includes('--only') ? args[args.indexOf('--only') + 1].toLowerCase() : ''
const group = args[0]
const [part, parts] = args.includes('--part') ? args[args.indexOf('--part') + 1].split('/').map(Number) : [1, 1] // several machines share the work
const faults = FAULTS.filter((f) => f[0] === group && (f[1] + ' ' + f[2]).toLowerCase().includes(only)).filter((_, i) => i % parts === part - 1)
if (!faults.length) { console.error('✗ say core or windows'); process.exit(1) }
const project = group === 'core' ? 'tests/Cetox.Core.Tests' : 'tests/Cetox.Windows.Tests'
/** 0: every test passed; otherwise something failed. A fault that does not compile proves nothing. */
function tests() {
  if (own) return { code: spawnSync(own[0], own.slice(1), { encoding: 'utf8' }).status, names: '' }
  const build = spawnSync('dotnet', ['build', project, '-c', 'Release', '-v', 'q', '--nologo'], { encoding: 'utf8' })
  if (build.status !== 0) return { code: -1, names: (build.stdout.match(/error [A-Z]+\d+:[^\n]*/) ?? [''])[0] }
  const run = spawnSync('dotnet', ['test', project, '-c', 'Release', '--no-build', '--nologo', '--filter', 'Category!=Performance&Category!=Large&Category!=Long'], { encoding: 'utf8', maxBuffer: 64 << 20 })
  return { code: run.status, names: [...new Set([...run.stdout.matchAll(/^\s*Failed ([\w.]+)/gm)].map((m) => m[1].split('.').at(-1)))].slice(0, 3).join(', ') }
}
const missed = []
if (tests().code !== 0) { console.error('✗ the tests fail without any fault: nothing can be learned'); process.exit(1) }
for (const [, id, what, file, from, to] of faults) {
  if (execFileSync('git', ['status', '--porcelain', '--', file], { encoding: 'utf8' }).trim()) { console.error(`✗ ${file} has changes of its own`); process.exit(1) }
  const text = readFileSync(file, 'utf8')
  if (text.split(from).length !== 2) { missed.push(`${id} ${what}: the rule is not in the code as written here`); console.log(`FAULT ? ${id} ${what}: not found once in ${file}`); continue }
  let r
  try {
    writeFileSync(file, text.replace(from, () => to))
    r = tests()
  } finally { writeFileSync(file, text) }
  if (r.code === -1) { missed.push(`${id} ${what}: does not compile (${r.names})`); console.log(`FAULT ? ${id} ${what}: does not compile: ${r.names}`) }
  else if (r.code === 0) { missed.push(`${id} ${what}`); console.log(`FAULT NOT NOTICED ${id} ${what}`) }
  else console.log(`FAULT caught ${id} ${what}${r.names ? ` (${r.names})` : ''}`)
}
console.log(`\n${faults.length - missed.length} of ${faults.length} faults caught.`)
for (const m of missed) console.log(`✗ ${m}`)
process.exit(missed.length ? 1 : 0)

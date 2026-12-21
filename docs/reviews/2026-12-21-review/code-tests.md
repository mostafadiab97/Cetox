# Whole-project review of Cetox PC 0.11.0: code structure, tests and process

## 1. What I looked at, and how

Frozen commit `d44ab63`, read only. Read `CLAUDE.md`, `docs/README.md`, `STATUS`, `ARCHITECTURE`, `HANDOVER`,
`ONBOARDING`, `AGENT-WORKFLOW`, `PITFALLS`, `TESTING` (headings), `CHANGELOG` (0.11), the roadmap and requirement
lines on performance and Arabic, and the 0.11 code review. In code: all three project files, `App.xaml.cs`, `AppState.cs`,
`CleanupPage.xaml.cs` (the parts on look, review, act, restore, log), `SpaceScanner.cs`, `CleanupMeasurer.cs`
(duplicates), `CleanupProbe.cs`, `ActionRunner.cs`, `HoldingStore.cs` (restore, remove, log file), `FileActions.MoveChecked`,
`Updater.cs`, both performance tests and `ci.yml`. Greps over `src/` for layer breaks (Windows calls in Core, direct
Windows calls in the window), threading (`async void`, `Task.Run`, `Progress<`, cancellation), catch-all blocks,
on-screen literals, right-to-left hooks, hard-coded sizes, and over `tests/` for tests that return early. Measurements
come from the green CI log of run 50765190986 (test counts, step times). `dotnet build src/Cetox.Core` was run here.

Not checked: nothing was run on Windows (no app, no Windows or UI tests here); the screenshots in the log were not
decoded; `AdminHelper.cs`, `Protection.cs`, `SafetyGuard.cs` and the updater's trust chain were left to the security
and data-safety reviewers; the website and `pages.yml` were not read.

**Build result (F):** `dotnet build src/Cetox.Core` succeeded, **0 warnings, 0 errors** (warnings are errors by
`Directory.Build.props`).

**Test counts (F, CI log):** Core 862 executed (146 facts + 36 theories in source) plus 1 performance test; Windows
82 plus 1 performance test; UI 23 (13 facts + 4 theories). Whole build job 18 min 46 s of a 30 min limit: build 53 s,
unit and Windows tests 16 s, scan speed test 37 s (25 s of it making files), hold/restore speed test 6 min 53 s,
C:\ scan 5 min 27 s (main only), UI tests 3 min 36 s, packaging about 30 s.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| P-01 | Duplicate search (up to 20 GB of reading) runs three times for one cleaning and is not cached | Medium | M | F |
| P-02 | The 20 GB reading limit ends the duplicate search without telling the user | Medium | S | F |
| P-03 | Restore and removal from the holding area cannot be stopped, and the window cannot be closed meanwhile; restore measured 13 times slower than holding | Medium | M | F |
| S-01 | Reasons shown on screen are English literals in Core and Windows, matched and cut by text in the page; "Arabic is a translation job, not a rebuild" does not hold | Medium | M | F |
| S-02 | `CleanupPage.xaml.cs` (1,297 lines) holds business rules that only UI tests can reach | Medium | L | F |
| T-01 | UI tests "pass" without doing anything when `CETOX_EXE` is missing; 23 empty passes in every unit step; many Windows tests return early the same way | Medium | S | F |
| T-02 | No speed test for the duplicate and copied-folder search (new, complex in 0.11); no limit on restore time; the scan target of NFR-08 was never set | Medium | S | F |
| T-03 | Floating package versions in the shipped product (`PDFsharp-MigraDoc 6.2.*`) and tests (`Axe.Windows 2.*`), no lock file | Medium | S | F |
| T-04 | Documents behind the code: `ARCHITECTURE.md` names none of 14 parts added since 0.5; `ONBOARDING.md` and `AGENT-WORKFLOW.md` are empty; several stale lines | Medium | M | F |
| T-05 | The never-do hook that `CLAUDE.md` describes "with tests" is not in the repository | Low | S | F |
| T-06 | The release job can fail after the owner's approval: the installer is kept 1 day only | Low | S | F |
| T-07 | Speed-test steps filter their own failure message out of the log; the hold/restore test uses a third of the job's time | Low | S | F |
| S-03 | Headless runs swallow every error without a word (exit code 2 only) | Low | S | F |
| S-04 | `OnUndo` leaves its buttons disabled if the restore throws; the action log is read and parsed on the window's thread | Low | S | F |
| S-05 | Theme "in one place" is partly true: 14 font sizes and about 190 margins/sizes are typed into pages | Low | M | F |
| P-04 | One progress message per file to the window's thread; plan and log lines grow with the batch | Low | S | I |

### P-01 Duplicate search runs three times and is not cached (Medium, M, F)
- Evidence: `src/Cetox.Windows/CleanupProbe.cs:172` (every Look), `src/Cetox.Windows/YourFilesPlanner.cs:53` (every
  Review of the duplicates place) and `src/Cetox.App/Pages/CleanupPage.xaml.cs:876` `if (after) await LookAsync();`
  (after every cleaning) each call `CleanupMeasurer.FindDuplicates`, which walks all user folders and reads up to
  `HashBudget = 20L << 30` (`CleanupMeasurer.cs:152`). The whole-file hash cache (`CleanupMeasurer.cs:172`) lives
  only inside one call.
- Also: the Review call gets no cancellation token (`CleanupPage.xaml.cs:371`, `YourFilesPlanner.Plan(yourPlaces,
  tokens, now, Protection.Guard())`); "Back" only ignores the result (`_review` counter), the reading goes on in
  the background.
- When: a user with many photos or videos looks, reviews duplicates, cleans, goes back.
- Effect: up to 60 GB of disk reading for one duplicate cleaning; on a hard disk that is many minutes each time,
  with the status line standing still on one place name (no progress inside the step).
- Recommendation (R): keep the hashes of one Look in memory, keyed by path + size + changed time, and reuse them in
  Review and the Look after cleaning; pass the page's cancellation token into the Review listing; report progress
  (files compared) inside the duplicates step.

### P-02 The reading limit ends the duplicate search silently (Medium, S, F)
- Evidence: `CleanupMeasurer.cs:186` `if (budget[0] <= 0) break;` and line 197: the only trace is a diagnostic-log
  line ("reading limit reached, the rest was not compared"). `CleanupItem` (`CleanupMeasurer.cs:12`) has no
  "incomplete" flag; `grep -i "not compared|reading limit"` finds no text in `Texts.cs`.
- When: user folders hold more than 20 GB of same-sized candidates (video collections, disk images).
- Effect: the page shows a duplicate figure as if it were the whole truth. This is against the product's own rule
  "never fail silently"; nothing is deleted wrongly.
- Recommendation (R): carry "stopped at the limit" on the item and say so on the row and in the report ("compared
  the biggest files first; the rest was not compared").

### P-03 Restore and removal cannot be stopped; restore is slow (Medium, M, F)
- Evidence: `HoldingStore.Restore(HoldingManifest, RestoreConflict, IReadOnlySet<string>?, IProgress<int>?)` and
  `Remove(...)` (`HoldingStore.cs:311`, `:363`) take no cancellation token; `CleanupPage.Locked`
  (`CleanupPage.xaml.cs:1049`) raises `Busy`, and `MainWindow.xaml.cs:265` refuses to close while `Busy > 0`.
  CI log: `PERF hold 20000 files: 27.1 s; restore: 353.8 s` (1.4 ms against 17.7 ms per file).
- When: restoring or removing a big batch (a browser cache batch easily has 50,000 to 200,000 files).
- Effect (I, from the measured rate): 100,000 files could take about half an hour during which the user can neither
  stop nor close Cetox; ending it by force is safe (recovery at start) but the user is not told that.
- Why restore is slower is not established (I): the comment at `FileActions.cs:178` says write-through was removed
  for this reason, yet the gap is still 13 times; the per-file flush and rename written through on the Windows
  drive are the likely cost. It needs one profiling run on the test PC.
- Recommendation (R): add Stop to restore and removal (files not yet moved simply stay held, the code already
  supports partial results through `Keep`); find the cause of the 13 times; assert a restore limit in the test.

### S-01 On-screen reasons live outside `Texts.cs` (Medium, M, F)
- Evidence: English literals returned as `Reason`: `SafetyGuard.cs:35-59` ("file is in a protected folder" ...),
  `ActionRunner.cs:121,148-153,178`, `FileActions.cs:185,197,202,279`, `HoldingStore.cs:314,325,331,338` ("restored
  as ..."). They reach the screen at `CleanupPage.xaml.cs:1136` `(x.f.Reason is { } r ? "   (" + r + ")" : "")`,
  through `ActionLogFormat.WhyLeft` (`ActionLog.cs:60`) and `l.Note` in the log summary (`CleanupPage.xaml.cs:1290`).
- Two fragile couplings: `CleanupPage.xaml.cs:678` translates guard reasons by comparing English sentences
  (`"file is in a protected folder" => t.CopyProtected`); line 1135 cuts a label out of a translated sentence
  (`t.ResultLeft(x.f.Outcome, 1).Split(':')[0]`).
- Right-to-left: `grep FlowDirection|RightToLeft` over `src/` finds nothing; there is no test that fails on a
  literal word in XAML or code-behind (XAML itself is clean: no literal `Text=`/`Content=` found). Texts use
  `required` properties, which is good: a second language cannot miss a key. The comment `Texts.cs:4` still says
  "Arabic follows in 0.10".
- Effect: in Arabic these lines stay English; rewording a guard sentence silently breaks the page's mapping. The
  roadmap's "Translation job, not a rebuild" (`roadmap.md:18`) is therefore optimistic (I).
- Recommendation (R): make reasons an enum (plus the raw Windows message where there is one), turn them into words
  only in `Texts`; add a small test that scans `src/Cetox.App` and the `Reason` producers for literal sentences;
  add one `FlowDirection` switch on the window with a screenshot test before the Arabic work starts.

### S-02 `CleanupPage.xaml.cs` holds business rules (Medium, L, F)
- Evidence: 1,297 lines, about 20 state fields (`CleanupPage.xaml.cs:116-133`); `OnReview` is about 105 lines
  (334-440) deciding which ways fit, which drive holds, what is pre-selected; `ActAdmin` maps driver outcomes to
  file results (988-996); the table of programs per cache place with process names is in the page (105-114);
  Recycle Bin shortfall and free-space arithmetic (1023-1040, 1071+); the action-log summary (1278-1296).
- Effect: these rules are reachable only through the FlaUI tests (slow, CI only, one path each). The owner's last
  two failed steps (0.10 steps 2 and 4) were both on this page. A new team would find this file the hardest.
- Recommendation (R): move, step by step, the pure decisions into Core with unit tests: (1) "which ways are offered
  and which is pre-selected" beside `WayChooser`, (2) result and log summary lines, (3) the program table into the
  catalog. Keep the page for showing. No big rewrite; one extraction per version.

### T-01 Tests that pass without testing (Medium, S, F)
- Evidence: every UI test begins `if (string.IsNullOrEmpty(exe)) return;` (`PagesTests.cs:40` and 14 more,
  `AdminHelperTests.cs:84,126,184`). CI log, unit step: `Test run for ...Cetox.UiTests.dll` then `Total tests: 23 /
  Passed: 23 / Total time: 1.5205 Seconds`: 23 green results that ran nothing. 22 holding tests begin
  `if (HoldDrive is null) return;` (`tests/Cetox.Windows.Tests/ActionTests.cs:78` ...); others return when a link
  cannot be made or Notepad is open (`AppCloserTests.cs:28`, `PagesTests.cs:920`).
- Good: `ActionTests.cs:586-590` fails on CI when there is no second drive, so the holding tests really run there.
  There is no such guard for `CETOX_EXE`, for link creation, or for the Notepad test.
- Effect: on a developer PC (or after a runner image change) a green run can mean "nothing checked", and the test
  totals in `STATUS.md` count empty passes.
- Recommendation (R): report these as skipped, not passed (xUnit 3 `Assert.Skip`, or the MIT `Xunit.SkippableFact`);
  leave UI tests out of the unit step; on CI fail when a guard condition is missing (same pattern as the
  second-drive test).

### T-02 Missing speed tests and targets (Medium, S, F)
- Evidence: the only Core speed test is `PerformanceTests.Scans_50000_files_quickly` (limit 60 s, measured 0.17 s:
  it can only catch a 300-fold slowdown). Nothing measures `FindDuplicates`/`CopiedFolders` (`CleanupMeasurer.cs:164-310`,
  new in 0.11, with per-folder signatures and nested loops such as `folders.Any(f => Covers(f, whole))` at line 194).
  `ActionPerformanceTests.cs` asserts only `hold < 10 min`; restore (353.8 s) is printed, not checked. NFR-08 reads
  "target set after first measurement" (`requirements.md:41`) and no target exists; CI's C:\ scan measured
  1,236,860 files in 325.9 s with only a 900 s timeout as a limit.
- Effect: a quadratic step in the duplicate search on a real photo library (100,000+ files) would reach the owner,
  not CI.
- Recommendation (R): add a generated-tree test for duplicates and copied folders (for example 50,000 files, 2,000
  folders, 200 copied folders) with a printed time and a loose limit; tighten the scan limit to a few seconds;
  write the NFR-08 target from the test PC's numbers.

### T-03 Floating package versions (Medium, S, F)
- Evidence: `src/Cetox.Windows/Cetox.Windows.csproj:12` `PDFsharp-MigraDoc Version="6.2.*"`,
  `tests/Cetox.UiTests/Cetox.UiTests.csproj:14` `Axe.Windows Version="2.*"`; no `packages.lock.json` anywhere.
- Effect: the same commit can build a different product on another day (`Deterministic=true` then promises more
  than it gives); a new Axe rule can turn CI red without a code change; a bad upstream release would go straight
  into a release. Cross-area: supply chain, for the security reviewer.
- Recommendation (R): pin exact versions; switch on `RestorePackagesWithLockFile` and restore with `--locked-mode` on CI.

### T-04 Documents behind the code (Medium, M, F)
- `docs/ARCHITECTURE.md` has zero mentions of: `AdminHelper`/`AdminBridge` (the part that runs with administrator
  rights), `Diag` (diagnostic log, used in 28 files), `AppCloser`, `WindowsSwitches`, `PdfReport`, `DriverStore`,
  `ExamplePc`, `ProgramLeftovers`, `YourFilesPlanner`, `SignInCheck`, `CrashLog`, `UpdateFlow`, `PointerCheck`. Its
  layer table and test table also lack them; the Cleanup paragraph still ends "0.3 only measures".
- `docs/ONBOARDING.md` and `docs/AGENT-WORKFLOW.md` contain only "(to be written)".
- `docs/README.md` (the map) does not list `ARCHITECTURE.md`, `SECURITY.md`, `TESTING` history or `docs/reviews/`.
- `docs/HANDOVER.md:27` "last used: Q32" while the code cites Q47.
- `docs/STATUS.md` at the frozen commit says 0.11.0 is "waiting for the owner's yes to publish" (normal at freeze
  time; needs the usual update now that it is released).
- `docs/TESTING.md` keeps eight old checklists (212 lines) although `docs/testing/past-checklists.md` exists.
- `docs/PITFALLS.md` is current and useful; `CHANGELOG.md` 0.11 matches the code I read.
- Effect: a new team could not find the administrator helper, the diagnostic log or the Example PC switch from the
  documents; they would have to read the code.
- Recommendation (R): one docs pass before 1.0: bring `ARCHITECTURE.md` up to 0.11 (one paragraph per missing
  part), write `ONBOARDING.md` (build, run, first change end to end), fill or delete `AGENT-WORKFLOW.md`, fix the map.

### T-05 Never-do hook is described but absent (Low, S, F)
- Evidence: `CLAUDE.md` "Never-do guard hook (`.claude/hooks/never-do.mjs`, with tests)"; the repository has no
  `.claude` folder (`ls -a`). `STATUS.md` says only "not yet switched on".
- Recommendation (R): add the hook and its tests, or change the sentence to "planned".

### T-06 Release can fail after approval (Low, S, F)
- Evidence: `ci.yml` "Keep the installer for the release job": `retention-days: 1`; the `release` job waits for the
  owner's approval click (`environment: release`) and then downloads that artifact.
- When: the owner approves more than a day after the build. Effect: the job fails; the whole build must be re-run.
- Recommendation (R): 5 to 7 days (the files are small), or say the limit in the report to the owner.
- Also noted (F): the log ends with "Node.js 20 is deprecated ... actions/upload-artifact@v5".

### T-07 Speed-test steps hide failures and cost time (Low, S, F)
- Evidence: `ci.yml` pipes both speed tests through `grep -E "PERF|generated|Passed!|Failed!|error"`. A failing
  assertion prints "Failed <name>" and "Error Message:", neither of which matches, so the step goes red with no
  reason shown. The hold/restore test takes 6 min 53 s of 18 min 46 s on every push; `PITFALLS.md` records the
  runner's disk being 100 times slower at times, and the job limit is 30 min.
- Recommendation (R): drop the filter (or add `Failed |Error Message|Assert`); run the 20,000-file test on main
  only, with 2,000 files on branches.

### S-03 Headless runs swallow errors (Low, S, F)
- Evidence: `src/Cetox.App/App.xaml.cs:100` `catch (Exception) { code = 2; }` for `--report`, `--report-pdf`,
  `--selftest`: no diagnostic line, nothing written.
- Effect: a failing CI end-to-end step shows exit code 2 and no cause.
- Recommendation (R): `Diag.Problem(...)` and one line to the output file or stderr.

### S-04 Small threading and error-path gaps on the cleanup page (Low, S, F)
- `OnUndo` (`CleanupPage.xaml.cs:1160-1164`) disables `UndoButton` and `BackButton` and re-enables them without
  `try/finally`; `OnRestoreHeld` (line 1221) does it correctly. If the restore throws, the user is stuck on the
  result sheet behind the error box.
- `OnShowLog` calls `LogSummary` on the window's thread (line 1254 → 1278): it reads the whole `actions.log` (up to
  20 MB, more with the kept file's lines per batch) and calls `File.Exists` per failed file. `BinItems` and
  `FreeSpace` (lines 918-919) also ask Windows on the window's thread.
- Otherwise the threading is sound (F): every `Progress<T>` I found is made on the window's thread
  (`CleanupPage.xaml.cs:203, 927, 1057`, `SpacePage.xaml.cs:76`), the 0.5.0 crash cause is documented at its fix,
  stale results are ignored by token identity (`_cancel == mine`), and `DispatcherUnhandledException` catches what
  the 20-odd `async void` handlers let through.

### S-05 Sizes typed into pages (Low, M, F)
- Evidence: 14 `FontSize="..."` and 192 numeric `Margin/Padding/Width/Height` attributes in `Pages/*.xaml` and
  `MainWindow.xaml` (for example `SpacePage.xaml:21` `FontSize="18"`), beside the tokens in `Theme/Tokens.xaml`.
  Colours are clean: no hex or brush outside `Theme/`.
- Recommendation (R): name the three or four recurring sizes as tokens when a page is next touched; not urgent.

### P-04 Per-file progress and growing lines (Low, S, I)
- `ActionRunner.cs:101` reports after every file; each report is one message to the window's thread (200,000 for a
  big cache batch). The "started" log line holds the whole file list (`ActionRunner.cs:73`), so one line can exceed
  the log's 20 MB turn-over size, and start-up recovery reads the whole log.
- Recommendation (R): report at most every 100 ms (as the scanner already does, `SpaceScanner.cs:161`); measure a
  200,000-file batch once on the test PC before deciding anything about the log.

Cross-area, one line each: updates are offered only forward (`Updater.cs:66` "no downgrade"), so the "roll-back"
of the engineering rules is still roadmap 1.0 (for the release/security reviewer); CI actions are pinned by tag, not
by commit (security); the report file filter `"PDF|*.pdf"` and file names are literals (UI/UX, trivial).

## 3. What works well — keep it

- **Layers hold (F):** no Windows call, registry or P/Invoke in `Cetox.Core`; the window project only has the
  title-bar and glass P/Invokes and a few file dialogs; no reference points upward. Core builds anywhere with 0 warnings.
- **Error handling is disciplined (F):** almost every catch names its exception types; the few catch-alls log and
  show the message; the batch runner stops the batch after an unexpected error instead of running on
  (`ActionRunner.cs:93-100`).
- **Decisions in Core, file work in Windows, both tested:** the runner, guard, planner and way chooser are tested
  with fakes (862 Core results), the real file operations on the runner's two drives (82), including power-cut and
  link cases; a test proves the runner really has the second drive.
- **Texts as `required` properties** and the contrast test over every glass stack: a missing text or a too-pale
  colour cannot ship.
- **The scanner** is simple and safe: explicit stack, no links followed, unreadable folders counted, progress every
  200 ms, clean cancellation; lists are virtualised in the pages.
- **CI is one honest pipeline:** privacy, no-scripts and release-notes checks first, end-to-end runs of the
  published exe with a name-leak check, Axe.Windows failing the build, release behind the owner's approval, never
  cancelled on main.
- **`PITFALLS.md` and code comments carry the "why"** (review numbers, owner's test steps); this is what a new team
  needs most.

## 4. Product questions for the owner

1. Restore and removal from the holding area: add a **Stop** button (recommended; files not yet moved stay held),
   or keep it as it is and only show "this can take long; closing is not possible meanwhile"?
2. Duplicate search limit (20 GB read): **say on the page that the search stopped at the limit** (recommended, small),
   or also offer "compare the rest" as a second, user-started step?
3. Before 1.0, spend one version on tidying (documents up to date, the cleanup page split, skipped tests shown as
   skipped) **together with the 1.0 polish** (recommended), or as a separate release without visible changes?

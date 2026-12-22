Model: Fable 5.2 (claude-fable-5-2)

# Code structure, tests and process: review of Cetox PC 0.11.0 (commit d44ab63)

## 1. What I looked at, and how

I read the shared brief, `CLAUDE.md`, `docs/README.md`, `STATUS.md`, `ARCHITECTURE.md`, `PITFALLS.md`, `TESTING.md` (headings),
`CHANGELOG.md` (headings), the roadmap table, `.github/workflows/ci.yml`, and the CI log of the green build
(`/tmp/review/ci-log.txt`, step times and test totals; screenshots not opened). In the code I read in full
`CleanupPage.xaml.cs` (1,297 lines), `ReviewRow.cs`, `App.xaml.cs`, `AppState.cs`, `CleanupMeasurer.cs`, `CleanupProbe.cs`,
`YourFilesPlanner.cs`, the restore/remove/list parts of `HoldingStore.cs`, `ActionLogFile`, the client side of
`AdminHelper.cs`, `Updater.cs`, the scan part of `SpaceScanner.cs`, both speed tests and the start of `PagesTests.cs`;
the other pages and probes by targeted reading and greps (async void, catch blocks, Progress, cancellation, literals,
`FlowDirection`, project and package references). I built a copy of `src/Cetox.Core` in
`/tmp/review-fable/build-code-tests/` and ran a small measuring program against it (list size, log size, parse time).

Not checked: nothing was run on Windows (no app, no Windows or UI tests), so every effect on a real PC is tagged **I**
unless the CI log shows it. I did not read `StatusProbe`, `PdfReport`, `Glass`, `PointerCheck`, the website or the
server side of the administrator helper line by line. Earlier reviews of 2026-12-21 were not opened, as instructed.

Tags: **F** fact (code, log or measurement), **I** inference, **R** recommendation.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| P-01 | A holding batch of about 150,000 files writes a list Cetox then refuses to read: the batch vanishes from Cetox | High | S | F (measured), effect I |
| P-02 | The duplicate finder reads up to 20 GB twice (Look, then Review); the Review reading cannot be stopped and goes on after Back; the reading limit is never told to the user | Medium | M | F |
| P-03 | Restore and removal from the holding area cannot be stopped and keep the window open; CI measures 354 s for 20,000 files and checks nothing | Medium | M | F, user effect I |
| P-04 | The on-screen log forgets everything each time the log file passes 20 MB, which two big batches reach; it is read and parsed on the window's thread | Medium | S | F (measured) |
| S-01 | "Update and restart" is not held back while Cetox works on files | Medium | S | F, effect I |
| S-02 | What gets deleted is put together in the page's code-behind (1,297 lines); "modules with one door" is not in the code | Medium | L | F |
| S-03 | About 80 English sentences outside `Texts.cs` reach the screen, are stored in the log and compared as text; nothing checks it; right-to-left is not prepared | Medium | M | F |
| T-01 | The 23 UI tests pass without running when `CETOX_EXE` is missing, and nothing checks that they ran | Medium | S | F |
| T-02 | Two speed steps take 12 of 19 CI minutes and assert almost nothing; the real-drive scan runs only on main, with a narrow time limit | Medium | S | F |
| T-03 | Documents are behind the code: architecture stops at 0.5, two documents are empty, status and roadmap contradict the commit | Medium | M | F |
| S-04 | Errors in some click handlers leave the page stuck or vanish without a log line | Low | S | F |
| S-05 | Disk reads on the window's thread (settings per tick, startup list, start-up before the window) | Low | S | F, effect I |
| P-05 | One Look walks the user's folders four times, opens every OneDrive file once more per walk, and keeps every path in memory | Low | M | F, cost I |
| T-04 | Floating package versions and no lock file: the product and the accessibility gate can change without a commit | Low | S | F |
| T-05 | Tests that depend on the machine: free space of the runner, real Windows settings changed; high contrast is never shown in a test | Low | S | F |
| T-06 | Core builds clean, but no code analysis is switched on (29 notes with the recommended set) | Low | S | F |
| S-06 | Small structure points: Example PC checks inside product code, state depends on a page, copied loops | Low | M | F |

## 3. The findings

### P-01 A holding batch of about 150,000 files writes a list Cetox then refuses to read (High, S)

- **Evidence (F).** Reading has a size limit, writing has none:
  `Core/Actions/Holding.cs:28` `public const int MaxBytes = 64 << 20;`, `:72` `if (text.Length > MaxBytes) return null;`,
  `Windows/HoldingStore.cs:255` `if (!info.Exists || info.Length > HoldingManifest.MaxBytes) return null;`.
  `HoldingStore.Write` (`:590`) and `Finish` (`:217`) save a list of any size and return true. No code limits the number
  of files in a plan (grep for a count limit in `ActionRunner`, `Planning`, `Models`: none).
- **Measurement (F)**, with the Core copy and realistic paths (a browser cache file, a file in a copied project folder):
  449 bytes per file in the list; 100,000 files = 42.8 MB, reads back; **150,000 files = 64.2 MB, `FromJson` returns
  null**. Longer paths lower the number.
- **When it happens (I).** One batch to the holding area with about 150,000 files or more: a copied project folder
  with many small files (the 0.11 feature removes copied folders whole), or several large caches ticked together.
- **Effect (I, from the code paths).** The files are moved correctly and the result says so. Afterwards `Own()`,
  `Lists()` and `Batches()` skip the list (`HoldingStore.cs:234-262`): the batch is not shown under "Holding area",
  Undo says it was not found (`CleanupPage.xaml.cs:1152-1155`), restore answers "Cetox could not find this batch"
  (`HoldingStore.cs:313`), the batch never appears in the expired list. Nothing is destroyed: the files and
  `manifest.json` still lie in `X:\Cetox Holding\…`, but only a person copying them back by hand can restore them.
  The largest batch any test uses is 20,000 files (`ActionPerformanceTests.cs:27`).
- **Recommendation (R).** Decide the limit in one place and enforce it before the first file moves: either split a
  large plan into several batches of a fixed number of files, or refuse to start with a plain sentence. Make `Write`
  fail when the text would exceed what `Read` accepts. Add a Core test "the largest list that can be written can be
  read". Owned jointly with the data-safety reviewer.

### P-02 The duplicate finder reads up to 20 GB twice; the second reading cannot be stopped (Medium, M)

- **Evidence (F).** Look: `CleanupProbe.cs:172` calls `CleanupMeasurer.FindDuplicates(UserFolders(), …)`. Review:
  `YourFilesPlanner.cs:53` calls it again, nothing is carried over. The reading limit is 20 GB per call
  (`CleanupMeasurer.cs:152`).
  Review passes no stop signal: `CleanupPage.xaml.cs:369-371` `Task.Run(() => (PlanBuilder.Files(…), YourFilesPlanner.Plan(yourPlaces, tokens, now, Protection.Guard())))`.
  Back only raises a counter (`:866` `_review++`), so the reading goes on in the background; a second Review starts a
  second one beside it.
  When the limit is reached, only the diagnostic log says so (`CleanupMeasurer.cs:198` "reading limit reached, the rest
  was not compared"); no text in `Texts.cs` exists for it (grep). Copied folders use the limit first, so single
  duplicate files may not be compared at all (`:173`, `:185`).
- **When.** Any user who ticks "Duplicate files" and has many large files in Documents, Pictures, Videos, Downloads.
- **Effect.** Review takes as long as the Look did (minutes on a hard disk, **I**), with "listing…" and no Stop; after
  Back the disk stays busy. With more than 20 GB to compare, the page shows a duplicate total that is silently
  incomplete (**F** for the missing message), which does not fit "honest" and "never fail silently".
- **Recommendation (R).** Keep the Look's duplicate result (paths, sizes, hashes, time) and let Review re-check only
  size and change time of those files; pass a stop token and cancel it on Back; show "compared the first 20 GB, the
  rest was not compared" next to the place.

### P-03 Restore and removal cannot be stopped; 354 s for 20,000 files in CI, unchecked (Medium, M)

- **Evidence (F).** `HoldingStore.Restore` and `Remove` (`HoldingStore.cs:311`, `:363`) take no stop signal; the page
  shows no Stop for them (`CleanupPage.xaml.cs:1214-1247`), and `Busy` keeps the window from closing
  (`MainWindow.xaml.cs:265`). CI log: `PERF hold 20000 files: 27.1 s; restore: 353.8 s`, that is 17.7 ms per file back
  to C:. The test asserts only `hold < TimeSpan.FromMinutes(10)` (`ActionPerformanceTests.cs:53`); the restore time has
  no assertion, and the comment's "so the first runs can set a tighter one" was never done.
- **When.** Restoring a batch of tens of thousands of small files (browser caches).
- **Effect (I).** On a slow system drive the restore of 20,000 files can take minutes, 100,000 files half an hour; the
  user cannot stop it or close Cetox. Each file is flushed to the disk and read back, which is the safe design and
  should stay; the missing parts are Stop and an honest time.
- **Recommendation (R).** Give Restore and Remove the same Stop as the batch (files not yet done stay held, which the
  code already supports through `stay`). Assert the restore time in the test with a generous limit, and print files
  per second.

### P-04 The on-screen log forgets everything at 20 MB; it is read on the window's thread (Medium, S)

- **Evidence (F).** Each log line carries the whole batch. Measured with the Core copy: 20,000 files = 2.3 MB
  "started" + 6.6 MB "finished"; a restore adds two more lines of similar size. Past 20 MB the file is renamed to
  `actions.log.1`, replacing the previous one (`HoldingStore.cs:643-644`). `ReadAll` reads only `actions.log`
  (`:658-664`), and `LogSummary` uses only that (`CleanupPage.xaml.cs:1279`).
  `LogSummary` runs on the window's thread (`:1190`, `:1253`, `:1266`), reads the whole file, parses every line and
  asks `File.Exists` for failed files (`:1292`). Measured parse alone: 142 ms and 65 MB of memory for a 27 MB log in
  this container, before disk time.
- **When.** After about two large batches with restore. A batch of 150,000 files alone writes more than 60 MB (**I**).
- **Effect.** "Show log" and the PDF report start again from nothing although the user cleaned yesterday (**I** from
  the code); the older file exists but is never shown, and the one before it is gone. A short freeze when the log is
  shown.
- **Recommendation (R).** Show both files; write the per-file detail once (the "finished" line) and keep "started" to
  path and size as now, or keep a small summary line per batch for the screen. Build the summary off the window's
  thread.

### S-01 "Update and restart" is not held back while Cetox works on files (Medium, S)

- **Evidence (F).** `App.State.Busy` is read in one place only, `MainWindow.OnClosing` (grep `Busy`). `OnBannerYes`
  (`MainWindow.xaml.cs:230-244`) calls `DownloadAndRestartAsync` without looking at it; the banner and About stay
  usable during a batch, a restore or a removal (they run on a background thread).
- **Effect (I).** Velopack ends the process to install; that does not pass `OnClosing`. A running batch is cut off in
  the middle. The crash recovery at the next start is built for this, so no loss is expected, but the rule "the
  window does not close while Cetox works on files" is bypassed and the user gets a "worked out at start" note
  instead of a result.
- **Recommendation (R).** In `OnBannerYes`: when `Busy > 0`, show the same sentence as on closing and keep the banner.
  Add a Core rule and test for it in `UpdateFlow` (a "may install now" input).

### S-02 What gets deleted is put together in the page; "one door" is not in the code (Medium, L)

- **Evidence (F).** `CleanupPage.xaml.cs` is 1,297 lines with 18 state fields (`:116-133`) and five text states
  (`ShowReview(state: "listing")` …). It builds the plan (`Recompute`, `:739-762`:
  `_planned = _safe.Concat(ticked…).DistinctBy(f => f.Path…)`), the review rows (`ListRows`, `:444-501`), chooses the
  way, and wires the whole deletion itself (`:939`
  `new ActionRunner(new FileActions(new ShellRecycleBin(owner)), App.State.ActionLog, Protection.Guard())`).
  Which copy of a duplicate stays lives in a screen object (`ReviewRow.SetKeeper`, `ReviewRow.cs:83-90`).
  Core has 133 public types and 0 internal ones, Windows 38 and 0; no facade, no test or analyzer for a door. The page
  uses 11 Windows-layer classes directly (plus the stores reached through `App.State`). `ARCHITECTURE.md` describes layers only.
- **Effect.** The layer rule holds (**F**: Core has no project or package reference and no Windows call). But the
  step between "what the user ticked" and "the plan" can only be tested through the four slow UI flows, and every
  new kind of place (0.9 added three) adds flags to the same file. Core's guard and `DuplicateRules.RemovesAKeptCopy`
  catch the dangerous cases afterwards, which is why this is Medium and not High.
- **Recommendation (R).** Move the review into a Core class without WPF (input: places, files found, guard; output:
  rows, plan, allowed ways; operations: tick, keep this one) and unit-test it; leave the page to show it. Give the
  deletion one entry point in the Windows layer ("run this plan") instead of wiring four classes in the page. Either
  make non-door types internal or drop the rule from `CLAUDE.md`.

### S-03 About 80 English sentences outside `Texts.cs`; right-to-left not prepared (Medium, M)

- **Evidence (F).** Sentence literals outside the text file, by grep: `HoldingStore.cs` 22, `AdminHelper.cs` 16,
  `FileActions.cs` 11, `AdminCatalog.cs` 11, `SafetyGuard.cs` 10, `ActionRunner.cs` 7, `RecycleBin.cs` 3, others 2.
  Examples: `SafetyGuard.cs:40` `return "file is in a protected folder";`, `HoldingStore.cs:325`
  `"a newer file has that name"`. They reach the screen: `CleanupPage.xaml.cs:1136`
  `(x.f.Reason is { } r ? "   (" + r + ")" : "")`, `:1014` `t.AdminFailed(run.Problem ?? "")`.
  They are also compared as text: `:678` `"file is in a protected folder" => t.CopyProtected`, `:1065`
  `Reason: "log"`. They are written into `actions.log`, so old logs keep old wording.
  More on-screen words in code: `"Text|*.txt"` (`:850`), `"PDF|*.pdf"` (`ReportPage.xaml.cs:44`), `"?"` (`:605`).
  Sentences are glued in code: `:52` `$"{Name}: {SizeText}, {RiskWord}. {Explain}"`, `:1135` `….Split(':')[0]`.
  No test looks for literals in `.cs` or `.xaml` (the theme has such a test, texts do not). `FlowDirection` appears
  nowhere in `src`. `Texts.cs:4` still says "Arabic follows in 0.10"; the roadmap says "text and layout prepared from
  0.0.1".
- **Effect.** English users see a few odd lower-case reasons. For the postponed Arabic the roadmap's "translation
  job, not a rebuild" is not true yet (**I**): reasons, glued sentences and paths inside right-to-left text need code
  changes. The XAML itself is clean (no literal words found), and WPF mirrors margins by itself once the direction is
  set.
- **Recommendation (R).** Replace reason texts by a small set of codes (an enum) with the words in `Texts.cs`; keep the
  code in the log. Add a test like the colour one: no sentence literal in `src` outside `Texts.cs` and diagnostics.
  Correct the roadmap sentence until then.

### T-01 UI tests pass without running when `CETOX_EXE` is missing (Medium, S)

- **Evidence (F).** Every UI test starts with `if (string.IsNullOrEmpty(exe)) return;` (17 places, for example
  `PagesTests.cs:40`). The CI log shows the effect in the step "Unit and Windows tests": all 23 UI tests "Passed" in
  1 to 128 ms, for example `Cleaning_in_a_sandbox_holds_restores_deletes_and_recycles [8 ms]`. The real run later takes
  3.6 minutes. Nothing in `ci.yml` checks that the second run really did something; the screenshot step skips quietly
  when there is no picture (`[ -f "$f" ] || continue`). The holding tests have exactly such a guard for the second
  drive (`ActionTests.cs:586`), the UI tests do not. Other quiet exits: no Notepad or one already open
  (`PagesTests.cs:920`, `AppCloserTests.cs:28`), not run from the repository (`UpdateTests.cs:99`).
- **Effect.** A renamed variable or step would turn all end-to-end and accessibility checks into green no-ops, and
  the summary would still say "23 passed". Today's run is real (**F**: times, screenshots).
- **Recommendation (R).** Report these as skipped, not passed (xUnit skip), leave the UI project out of the first
  step, and add one test that fails on CI when `CETOX_EXE` is not set, like the second-drive one.

### T-02 Two speed steps take 12 of 19 minutes and assert almost nothing (Medium, S)

- **Evidence (F), from the log.** Whole build job: 08:59:27 to 09:18:14. File-operation speed test 6 min 53 s;
  real-drive scan 5 min 27 s (1,236,860 files, 325.9 s); UI tests 3 min 37 s; build 53 s; unit and Windows tests 16 s
  (862 + 82 tests); generated-tree test 37 s, of which 25 s make the files.
  Limits: scan of 50,000 files `< 60 s`, measured 0.17 s (`PerformanceTests.cs:39`); hold `< 10 min`, measured 27 s;
  restore none; real drive only `timeout 900` against 326 s measured, and no figure is compared.
  The real-drive step runs only on main and by hand (`ci.yml`, `if: github.ref == 'refs/heads/main' || …`), so a
  version branch never exercises it. `PITFALLS.md` records the runner's disk going from 2 s to more than 5 minutes for
  the same scan.
- **Effect.** A real slowdown of ten times would pass. The one step with a narrow limit (2.8 times the measured time)
  first runs after the merge, on the run that publishes the release (**I**: a slow runner day blocks a release).
  The job limit is 30 minutes with 19 used.
- **Recommendation (R).** Set limits near three to five times the measured values; print files per second. Run the
  real-drive scan on version branches too, or make it report-only (`continue-on-error`) so it cannot block a release.
  Cut the 20,000-file restore to 5,000 on pushes and keep the full size for main.

### T-03 Documents are behind the code (Medium, M)

- **Evidence (F).**
  - `docs/ARCHITECTURE.md` was last changed on 2026-12-12 (0.5). It has no word on the administrator helper and its
    pipe, the diagnostic log, the PDF report, the driver store, closing apps, Windows switches, the Example PC,
    copied folders, program leftovers, the your-files planner, the crash log (grep: 0 hits each). It still says
    "0.3 only measures"; its test table does not list `ActionPerformanceTests`.
  - `docs/ONBOARDING.md` and `docs/AGENT-WORKFLOW.md` are one line: "(to be written)".
  - `docs/STATUS.md` at this commit: "waiting for the owner's yes to publish" and "Next: owner's yes → publish"; the
    commit itself is "Publish 0.11.0 (owner's yes)".
  - Roadmap table: row "0.10 | Arabic (postponed)"; the real 0.10.0 and 0.11.0 have no row.
  - `docs/README.md` (the map) does not list ARCHITECTURE, SECURITY, ONBOARDING, reviews or release notes.
  - `docs/TESTING.md` starts with "At most 5 steps per version" and holds eight checklists (212 lines).
  - `PITFALLS.md` has nothing from 0.9 to 0.11, and not the 0.5.1 crash (progress reporter made on a background
    thread), which is explained only in a code comment (`CleanupPage.xaml.cs:1042-1047`).
  - `CLAUDE.md` engineering rules name "roll-back"; no roll-back code exists (grep), the roadmap puts it in 1.0.
- **Effect.** The next step is handing the tool to colleagues and perhaps a team; the riskiest part added since 0.5
  (a second process with administrator rights) has no description outside the code. `CHANGELOG.md` and the code
  comments are current and good.
- **Recommendation (R).** One pass before 1.0: architecture sections for the 0.9 to 0.11 parts, a real onboarding
  page or delete the two stubs, status updated in the publishing commit, roadmap rows for 0.10 and 0.11, older
  checklists moved to `docs/testing/`.

### S-04 Errors in some click handlers leave the page stuck or vanish (Low, S)

- **Evidence (F).** 21 `async void` methods. `OnUndo` (`CleanupPage.xaml.cs:1147-1168`) disables Undo and Back and has
  no `try/finally`; its neighbours `OnRestoreHeld` and `OnExpiredRemove` have one ("also after an error").
  `OnReview` awaits `Protection.Drives` and the Recycle Bin check outside its `try` (`:399`).
  `App.xaml.cs:65` `TaskScheduler.UnobservedTaskException += (_, ev) => ev.SetObserved();` drops the error without a
  log line; `_ = ShowHoldingAsync()` (`:139`) relies on it. `App.xaml.cs:100-103` turns any command-line failure into
  exit code 2 with no text anywhere. `OverviewPage.xaml.cs:184` swallows the status error without a log line.
- **Effect (I).** After an unexpected error during Undo the user gets the message box and a result page whose Back
  button stays off until restart. A failing `--report` in CI shows only "exit code 2".
- **Recommendation (R).** `try/finally` in `OnUndo`; write unobserved and command-line errors to the diagnostic log
  (and to stderr for the command line). The catch-all blocks elsewhere are fine: each says something to the user.

### S-05 Disk reads on the window's thread (Low, S)

- **Evidence (F).** `AppState.HoldingDays` and `WarnPercent` call `Settings.Load()`, which reads and parses the file
  each time (`AppSettings.cs:53`); `Recompute` → `UpdateHoldingText` asks for it on every tick in the review
  (`CleanupPage.xaml.cs:791`). `StartupPage.Reload` runs `StartupProbe.Read()` on the window's thread, with
  `FileVersionInfo` per entry (`StartupProbe.cs:85`). Before the window shows: `SignInCheck.Repair`, `ReadDrives`,
  history load and save (`App.xaml.cs:108-123`). `SpacePage` saves the history on the window's thread after a scan.
- **Effect (I).** Small on a healthy SSD; a startup entry on a sleeping or network disk can freeze the Startup page
  for seconds. Drives are read safely (fixed and ready only, **F**).
- **Recommendation (R).** Cache the settings in memory after the first load (the store already writes atomically);
  read the startup list with `Task.Run`.

### P-05 One Look walks the user's folders four times and opens each OneDrive file again (Low, M)

- **Evidence (F).** Per Look: big old files (`CleanupProbe.cs:166`), duplicates (`:172`), old downloads (`:157`) and
  OneDrive (`:125`) each walk their trees separately; Review walks again. `Walk` calls `SpaceScanner.IsLink` for every
  entry with the reparse attribute (`CleanupMeasurer.cs:113`), which builds a `FileInfo` and reads `LinkTarget`
  (`SpaceScanner.cs:196-202`); the scanner's own comment says OneDrive placeholders carry that attribute.
  The duplicate finder holds every file path of the user folders in a list, a set and per-folder lists
  (`CleanupMeasurer.cs:167-170`, `:217-218`); `SpaceNode` stores the full path of every folder beside its name.
  The scan is single-threaded. CI: 294,000 files/s on a generated tree, 3,795 files/s on the runner's C:.
- **Effect (I).** In a OneDrive folder with 100,000 files each walk opens 100,000 files extra. I could not measure
  the share on Windows; most of the CI difference is the runner's cold disk. Memory for a profile with a million
  files is some hundreds of MB during the duplicate search (estimate).
- **Recommendation (R).** Measure first on the test PC (the diagnostic log already has the times per place). Then: one
  walk of the user folders feeding all four readers; skip the link check for entries that carry the cloud attributes.
  Parallel scanning only if the owner finds the Space scan too slow.

### T-04 Floating package versions, no lock file (Low, S)

- **Evidence (F).** `Cetox.Windows.csproj:12` `PDFsharp-MigraDoc` `6.2.*` (part of the product),
  `Cetox.UiTests.csproj:14` `Axe.Windows` `2.*` (the check that fails the build). No `packages.lock.json`. The log
  warns that `actions/upload-artifact@v5` runs on a deprecated Node version.
- **Effect (I).** Two builds of the same commit can ship different PDF code; a new Axe rule can turn main red on the
  release run. For the security reviewer: supply-chain side of the same point.
- **Recommendation (R).** Exact versions and a lock file with `--locked-mode` in CI.

### T-05 Tests that depend on the machine; high contrast never shown (Low, S)

- **Evidence (F).** `Overview_follows_a_new_warning_level_at_once` needs the runner's C: below 25 % free (its
  comment; 18.0 % in this run). Windows tests change real settings of the PC that runs them and put them back
  (`WindowsSwitchesTests.cs:63-80` animations, `StartupSwitchTests` a Run entry). One theory,
  `Every_page_opens_and_has_no_accessibility_errors`, also carries six behaviour checks. High contrast appears in
  tests only as a rule and as "same keys" (`LookTests.cs:145`, `OverviewAndThemeTests.cs:125`); no test opens the
  window in it, so Axe and the screenshots never see the mode its users depend on.
- **Recommendation (R).** Use the sandbox or a made-up drive reading for the warning test; note in `TESTING.md` that
  the Windows tests touch real settings; split the behaviour checks into their own tests; add one high-contrast run
  if the runner allows switching it (else a checklist step for the test PC).

### T-06 Core builds clean; no code analysis switched on (Low, S)

- **Evidence (F).** `dotnet build Cetox.Core -c Release` in the copy: 0 warnings, 0 errors, warnings are errors
  (`Directory.Build.props`). With `-p:AnalysisMode=Recommended`: 29 notes, 22 of them CA1305 in `HealthReport.cs`
  (numbers and dates formatted by the PC's regional setting inside English sentences), 3 CA1068 (stop token not last
  parameter), 2 CA1512, 1 CA1859, 1 CA1865.
- **Recommendation (R).** Switch the recommended set on for Core and fix the 29; decide once whether figures follow
  Windows' regional format or the text language.

### S-06 Small structure points (Low, M)

- **Evidence (F).** `ExamplePc.Active` is checked in 20 places in 9 product files (for example
  `ActionLogFile.Append`, `HoldingStore.Batches`): a picture mode for the website inside the deletion path.
  `AppState.WritePdfReport` calls `Pages.CleanupPage.LogSummary` (state depends on a page). `HoldingStore.cs` (672
  lines) also holds `ActionLogFile`. `AdminBridge` has three near-identical pipe loops (`AdminHelper.cs:229-330`).
  Review states are strings.
- **Recommendation (R).** Example PC as a set of stand-in readers chosen once at start; move `LogSummary` to Core
  beside `ActionLogFormat`; one shared loop for the helper talk. Do these when S-02 is done, not before.

## 4. What works well — keep it

- **Layering is real (F).** Core has no reference and no Windows call; the build of Core alone takes 2 seconds and
  is clean. Decisions sit in Core with fake file operations, file work in Windows with real files.
- **The file-action tests are strong (F).** 40 tests in `Windows.Tests/ActionTests.cs` cover links, hard links, files
  in use, power cuts between rename and delete, changed drive letters, lists that could not be saved, paths over 260
  characters, on two real drives, with a test that fails on CI when the second drive is missing.
- **Threading is mostly right (F).** Every progress reporter I found is made on the window's thread before
  `Task.Run`; the 0.5.1 crash is explained where it was fixed. Scans and looks use "only the newest may touch the
  screen" consistently (`_cancel == mine`, `_review`).
- **Catch blocks are narrow (F).** Almost all name the exception types and say something to the user or the log;
  only 18 catch-alls in `src`, each at a page boundary.
- **CI is one honest pipeline (F).** Privacy and no-scripts checks first, the published exe is what the UI tests and
  the end-to-end runs use, the release job only re-uses that build's files, waits for the owner's approval, and
  fails loudly when a release lacks a file.
- **XAML has no literal words and pages no colours (F)**, the second enforced by a test; theme keys are compared
  across the three colour files.
- **Stores are careful (F).** Settings, history and holding lists are written through a temporary file and a rename,
  damaged files are set aside, unknown versions are kept.

## 5. Questions for the owner

1. **Very large batches (P-01).** What should Cetox do with more files than one list can hold?
   A (recommended): split into several batches by itself, each with its own Undo; cost: about a day and a few new
   tests. B: refuse above a limit with a plain sentence ("tick fewer places"); cost: half a day, less convenient.
   C: only raise the limit; cost: an hour, but the same wall comes back later and the log grows with it.
2. **Reason texts (S-03).** Tidy them now or with Arabic?
   A (recommended): now, as codes with the words in the text file, before colleagues' logs fill with the old
   wording; cost: about two days. B: with the Arabic version; cost now: none, later more, and old logs stay mixed.
3. **CI time (T-02).** A (recommended): short speed tests on every push, full size and the real-drive scan on main as
   a report that cannot block a release; saves about 8 minutes per push. B: leave as is.

Cross-area notes, one line each: data safety owns the end-to-end side of P-01 and S-01; security owns the package
pinning in T-04 and the lack of a written description of the administrator helper (T-03); UI/UX owns the missing
Stop buttons in P-02 and P-03 and the high-contrast gap in T-05.

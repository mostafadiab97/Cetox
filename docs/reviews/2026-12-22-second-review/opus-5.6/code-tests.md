Model: Opus 5.6 (claude-opus-5-6)

# Code structure, tests and process — Cetox PC 0.11.0 (commit d44ab63)

**What I looked at and how.** I read most of the App, Windows and Core code (all of the cleaning, holding, admin-helper, scanning and logging paths; `StatusProbe`, `Texts.cs` and the theme only in part), `ci.yml`, the three check tools, the main tests, the living documents, and the CI log of run 50765190986. Greps covered `async void`, catch blocks, `Progress<T>`, literal texts, colours and silent test returns. I built `Cetox.Core` in a copy (0 warnings, 0 errors) and ran a small benchmark against it on Linux in `/tmp/review-opus/build/bench`. **Not checked:** the running app, WPF behaviour, Windows and UI tests (only their CI log), and real speed on the test PC. Container timings show how the code scales, not how fast a user's PC is.

**Size (lines, C# and XAML):** Core 4,718; Windows 4,301; App 5,977. Tests: Core 2,931; Windows 1,539; UI 1,503.
**Test cases in CI:** Core 862 (546 of them, 63 %, are rows of three table-driven classes: duplicate choice 254, contrast 198, copied folders 94), Windows 82, UI 23, plus 2 performance tests. All green.

## Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| S-01 | A very large held batch disappears from Cetox and cannot be restored | High | S | F |
| S-02 | Stop does not work inside a big file, and restore/removal have no Stop at all | Medium | M | F |
| S-03 | Leaving Review does not stop its search; it keeps reading the disk | Medium | S | F |
| S-04 | `CleanupPage.xaml.cs` (1,297 lines) holds rules that no unit test can reach | Medium | L | F |
| S-05 | About 50 user-visible reasons are English text outside `Texts.cs`, two are matched by wording | Medium | M | F |
| S-10 | The 20 GB comparison limit is reached silently | Medium | S | F |
| P-01 | Every locked file costs 0.4 s of waiting | Medium | S | F |
| P-02 | Review repeats the whole duplicate search that Look just did | Medium | M | F |
| P-03 | Restore was 13 times slower than hold in CI and has no limit | Medium | M | F |
| T-01 | UI tests report "Passed" when they did not run | Medium | S | F |
| T-02 | The installer and the update path are never run automatically | Medium | M | F |
| T-03 | Speed tests miss the slow paths and their limits are too loose | Medium | M | F |
| T-05 | Living documents are out of date; one says Cetox writes no logs | Medium | M | F |
| S-06 | Errors of fire-and-forget tasks vanish without a log line | Low | S | F |
| S-07 | An unexpected error in Undo leaves Back switched off | Low | S | F |
| S-08 | "One door per module" is a convention only | Low | M | F |
| S-09 | After the action log rotates, "Show log" loses the older history | Low | S | F |
| P-04 | Slow work on the window's thread | Low | M | F/I |
| P-05 | Duplicate search allocates a new buffer per file | Low | S | F |
| P-06 | The scan-speed target (NFR-08) was never set | Low | S | F |
| T-04 | Two speed steps take two thirds of a main build | Low | S | F |
| T-06 | One UI test depends on how full the runner's drive is | Low | S | F |
| T-07 | A self-test check in CI cannot fail | Low | S | F |
| T-08 | One library version floats | Low | S | F |
| T-09 | A test closes a developer's own Notepad by force | Low | S | F |

Totals: 1 High, 12 Medium, 12 Low.

## Details

### S-01 A very large held batch disappears from Cetox and cannot be restored (High, S)
- **F** The reader refuses a batch list above 64 MB: `HoldingStore.cs:255` `info.Length > HoldingManifest.MaxBytes) return null;` (limit at `Holding.cs:28`). The writer (`HoldingStore.cs:591`) and `Begin` (`:207`) never check the size.
- **F, measured** with the real `ToJson`/`FromJson`: with long cache-style paths, 125,000 files (61.6 MB) read back and 150,000 (74.0 MB) returned null. With short temp paths, 175,000 (61.5 MB) read back and 200,000 (70.3 MB) returned null. `Problem()` found nothing wrong with any of them.
- **When:** one holding batch of roughly 130,000–190,000 files or more. **I** Possible with a neglected Temp folder plus browser caches, or a copied project folder with many small files.
- **Effect:** the move succeeds and the originals are deleted. The batch is then missing from the holding area, and Undo says Cetox could not find it. Restore, Remove, expiry and start-up recovery all skip it. The files still exist under `X:\Cetox Holding`, but only by hand.
- **R** Before the first file moves, refuse or split a batch whose list would be too large. Write compact JSON without the `Held` path (it is worked out again anyway). Raise the reading limit so existing large lists are found. Show unreadable lists instead of skipping them. Add a 200,000-entry round-trip test in Core.

### S-02 Stop does not work inside a big file, and restore/removal have no Stop (Medium, M)
- **F** `ActionRunner` checks Stop only between files; `IFileActions.Hold` and `FileActions.MoveChecked` (`FileActions.cs:168`) take no cancellation token. `HoldingStore.Restore` (`:311`) and `Remove` (`:363`) take none either.
- **F** While they run, the window refuses to close and says "Press Stop, wait for the result" (`Texts.cs:1060`). During a restore there is no Stop button.
- **Effect:** a 50 GB file gives a still progress bar and a Stop that seems dead. A long restore cannot be left except by ending the program.
- **R** Pass the token into the copy loop (the partial copy is already cleaned up on failure), report bytes as well as files, and give restore/removal a Stop that keeps the rest held. No UI test presses Stop today; add one.

### S-03 Leaving Review does not stop its search (Medium, S)
- **F** `CleanupPage.xaml.cs:371` calls `YourFilesPlanner.Plan(...)` without its `cancel` argument, and `PlanBuilder.Files` likewise. Back only raises `_review`, which hides the result.
- **F** The catch block at `:376-379` does not check `mine != _review`, so an abandoned review that fails can write its error over a newer one.
- **Effect:** after Back, up to 20 GB may still be read. Pressing Review again starts a second search beside the first.
- **R** One `CancellationTokenSource` per review, cancelled by Back and by a new Review; check `mine` in the catch.

### S-04 `CleanupPage.xaml.cs` is the hot spot (Medium, L)
- **F** 1,297 lines, the largest file in the product. It covers Look, Review, admin review, drivers, acting, results, holding area and log, steered by about a dozen mutable fields (`_leftovers`, `_adminReview`, `_adminLeftovers`, `_adminDrivers`, `_bulk`, `_filling` …).
- **F** Rules live there: which ways are allowed, mixing of place kinds, the Recycle Bin shortfall, which list rows are offered. There is no test project for the App, so only UI tests reach them.
- **R** Move the review state and its rules into a Core class (`ReviewModel`: rows, ticks, plan, allowed ways). Then split the page into Look, Review and Holding controls. Do it step by step, before new features are added there.

### S-05 User-visible reasons outside `Texts.cs` (Medium, M)
- **F** A grep finds 23 literal outcome reasons and about 20 literal return/refusal strings in Core and Windows, for example `HoldingStore.cs:325` "a newer file has that name". They reach the screen through "Show which", `AdminFailed(why)` and `CopyNotRemovable(why)`.
- **F** `CleanupPage.xaml.cs:677-681` chooses its text by comparing the guard's English sentence. Rewording the guard silently changes what the user sees. "log" is also used as a signal value (`Said`).
- **Effect:** breaks the rule "every on-screen word in one text file", and an Arabic window would show English reasons.
- **R** A `Reason` enum (plus an optional Windows message) in results, turned into words only in `Texts.cs`. Keep reading the old strings from existing logs.
- **F** Other right-to-left points: `FlowDirection` is set nowhere, and review lines are padded with spaces into columns (`{SizeFormat.Bytes(f.Size),10}`), which will not line up in Arabic. No literal words were found in XAML.

### S-10 The 20 GB comparison limit is reached silently (Medium, S)
- **F** `CleanupMeasurer.cs:152` sets `HashBudget = 20L << 30`. When it is used up the search ends (`:185`, `:273`, `:339`) and only the diagnostic log says so (`:198`). `DuplicateFind` carries no flag and `Texts.cs` has no words for it. Copied folders spend the budget first.
- **Effect:** on a drive with many large videos the list is incomplete but looks complete, against "never fail silently".
- **R** Add `Incomplete` to `DuplicateFind` and show one line: "Cetox compared 20 GB and stopped; there may be more."

### P-01 Every locked file costs 0.4 s of waiting (Medium, S)
- **F** `ActionRunner.cs:59` and `:181`: two retries of 200 ms for each file in use, one file after another.
- **F, arithmetic** 1,000 locked files wait 6.7 minutes. 18,600, the example figure in `CHANGELOG.md:132`, would wait about 2 hours.
- **When:** cleaning a browser or app cache while that program is open, a case the page itself expects ("files it is using will be left alone").
- **R** Try every file once, then retry all locked files together after one short pause; or stop retrying in a folder after about 20 locked files in a row.

### P-02 Review repeats the whole duplicate search (Medium, M)
- **F** Look calls `FindDuplicates` in `CleanupProbe.Duplicates`; Review calls it again in `YourFilesPlanner.Plan`. The hash cache lives only inside one call.
- **Effect:** the same reading twice. **I** At 150 MB/s, 20 GB takes a little over 2 minutes each time.
- **R** Keep Look's result in memory with size and changed time, and re-hash only files that changed. The checks just before removal stay as they are.

### P-03 Restore was 13 times slower than hold in CI (Medium, M)
- **F** CI log: `PERF hold 20000 files: 27.1 s; restore: 353.8 s`, that is 1.4 ms against 17.7 ms per file. Both use `MoveChecked`, with one flush to disk and one written-through rename per file.
- **F** The test asserts a limit for hold only (10 minutes); restore has none.
- **I** The runner's slow C: drive is part of the cause: hold writes to D:, restore to C:. A user's SSD may be much faster.
- **R** Measure on the test PC first. If it is slow there too, flush in groups and delete the held copies only after their group is on the disk. Add a limit for restore.

### T-01 UI tests report "Passed" when they did not run (Medium, S)
- **F** Every UI test starts with `if (string.IsNullOrEmpty(exe)) return;`. In the unit step all 23 "pass" this way in 1.5 s; the real run takes 3.6 minutes.
- **F** If `CETOX_EXE` were lost or renamed in `ci.yml`, the UI step would stay green and the release would go on. The holding tests share the pattern, but `ActionTests.cs:586` guards them on CI. The UI tests have no such guard.
- **F** Tests that need links or an answer from Windows also return silently (for example `ActionTests.cs:177`, `WindowsSwitchesTests.cs:63`).
- **R** Leave the UI project out of the unit step. Fail when `CI=true` and `CETOX_EXE` is empty. Use real skips so the log shows them.

### T-02 Installer and update are never run automatically (Medium, M)
- **F** CI packs with `vpk` and uploads the files, but no step runs `Cetox-win-Setup.exe` or updates an older version. `UpdateTests` use a fake feed, and the banner test uses a made-up offer.
- **Effect:** a broken package or start hook is found first by the owner, and for 1.0 by colleagues.
- **R** In CI: install silently, run the installed `--selftest`, update from a local feed with a higher version, check the version, uninstall.

### T-03 Speed tests miss the slow paths (Medium, M)
- **F** Only the plain scan and hold/restore are timed. Not timed: Look, duplicate hashing, copied folders, building the review list, and any batch above 20,000 files (S-01 sits there).
- **F** The scan limit is 60 s against 0.17 s measured, so a slowdown of 300 times still passes.
- **R** Add a duplicate/copied-folder test (about 100,000 small files) and a 200,000-file plan, manifest and log test. Set limits at about 10 times the usual CI time.

### T-05 Living documents are out of date (Medium, M)
- **F** `docs/TESTING.md:211-212`: "keeps its one setting", "It writes no logs". Cetox writes `actions.log`, `crash.log` and `diagnostics\` with real paths, and has five settings. A tester who reads this is told something false about privacy.
- **F** `docs/ARCHITECTURE.md` never names the admin helper, diagnostic log, PDF report, driver store, Windows switches, copied folders, app closing or test modes. Line 55 still says "0.3 only measures". Line 56 gives `%APPDATA%\Cetox\history.json`; the code uses `%LOCALAPPDATA%` (`HistoryStore.cs:18-20`).
- **F** `docs/ONBOARDING.md` is a stub ("to be written"). `docs/STATUS.md` says 0.11.0 waits for the yes to publish, while this commit publishes it.
- **F** Code comments are stale too: `CleanupProbe.cs:9` "nothing is removed in 0.3", `Texts.cs:4` "Arabic follows in 0.10".
- **R** Correct `TESTING.md` now. Rewrite the main-parts list of `ARCHITECTURE.md` before 1.0. Add a check that every file in `src/Cetox.Windows` is named there.

### Low findings
- **S-06 (F)** `App.xaml.cs:65` marks unobserved task errors as seen without logging them. `ShowHoldingAsync` is started with `_ =` (`CleanupPage.xaml.cs:139`), so its unexpected errors leave an old list and no trace. **R** Write a `Diag.Problem` line in that handler.
- **S-07 (F)** `OnUndo` (`CleanupPage.xaml.cs:1158-1163`) switches Undo and Back on again without `finally`; the three sibling handlers have one. An unexpected exception leaves the result page without a working Back. **R** Add `try/finally`.
- **S-08 (F)** Nothing checks "modules with one door": Core namespaces are open to each other, `ActionLogFile` sits inside `HoldingStore.cs:627`, and `ExamplePc.Active` is asked at 20 places in product code. **R** Give the log its own file, add a small dependency test, and hand the Example PC in as a data source.
- **S-09 (F)** Above 20 MB the log becomes `actions.log.1` (`HoldingStore.cs:644`), and nothing reads that file. Measured: one batch of 100,000 files writes 53.9 MB, so the next action hides all earlier entries from "Show log" and the PDF. **R** Read both files, or say that older entries are in the other file.
- **P-04** **F** On the window's thread: building review rows with the guard check of every file (`:390`), parsing the action log (`:1253`, `:1266`), and reading start-up programs and drives (`OverviewPage.xaml.cs:87-92`). Container timings: 1.3 s for 1,000 duplicate groups with 51,000 offered files, 0.6 s to parse a 54 MB log, 0.06 s per tick with 100,000 files. **I** Typical PCs will not notice; very full ones will see short freezes. **R** Move row building and log parsing into `Task.Run`.
- **P-05 (F)** `CleanupMeasurer.cs:364` makes a new 64 KB buffer per hash. With 160,000 small files in copied folders the search allocated 10.4 GB in total and took 5.4 s, against 0.5 s without the folder comparison (which also does the hashing). **R** Reuse one buffer.
- **P-06 (F)** NFR-08 says "target set after first measurement"; I found no target in the design documents. CI took 325.9 s for 1,236,860 files on C:. **R** Measure on the test PC and write a number down.
- **T-04 (F)** The job took 18 min 47 s: hold/restore speed 6 min 53 s, C: scan 5 min 27 s. The first runs on every push. The job limit is 30 minutes, so a slow runner could stop a release build. **R** Use 5,000 files on branches and the full test on main.
- **T-06 (F)** `PagesTests.cs:88-98` needs C: below 25 % free; it had 18.0 %. A roomier runner image would break it. **R** Feed made-up drive figures.
- **T-07 (F)** `ci.yml:78` `! grep -q "failed" selftest.txt` is not the last command, and bash ignores `set -e` for negated commands (tried: the script goes on). The exit code of `--selftest` still catches failures. **R** Use `if grep …; then exit 1; fi`.
- **T-08 (F)** `PDFsharp-MigraDoc` is `6.2.*` and there are no lock files, so the same commit can build with different code. **R** Pin it and add `packages.lock.json`.
- **T-09 (F)** `AppCloserTests.Dispose` (`:19-21`) kills every Notepad started in the last 5 minutes, even when the test itself did nothing. On a developer's PC that can lose unsaved text. **R** Kill only the processes the test started.

## What works well — keep it
- Core is free of Windows calls and packages, builds in seconds without warnings, and warnings count as errors everywhere.
- The runner's order is sound and tested: log line first, guard, "still the same file", act, one outcome per file, closing line.
- Real-disk tests cover crash recovery, links, hard links, long paths, changed drive letters and foreign folder permissions.
- `Progress<T>` is created on the window's thread everywhere, with the reason written down and a UI test for the old crash.
- No colour values were found outside the theme folder; contrast and Axe checks fail the build.
- Release gating is good: read-only rights by default, the owner's approval click, and a check that every release file is there.
- Broad catch blocks nearly always show a message, and file-level catches name the exact exception types.

## Questions for the owner
1. **Very large batches (S-01).** A (recommended): Cetox splits them into several held batches by itself; small cost, nothing to learn. B: Cetox refuses and asks you to tick less; smallest cost, more annoying.
2. **Duplicate search limit (S-10).** A (recommended): keep 20 GB, say when it was reached, and offer "Compare the rest". B: no limit; complete, but it can take very long on a hard disk.

## For other reviewers (one line each)
- **Safety:** just before a duplicate is removed, the copy that stays is checked for existence and size only (`ActionRunner.cs:150-153`); an edit that keeps the same size is not noticed.
- **Safety:** hold and restore copy content, times and basic attributes; I saw no handling of alternate data streams (such as the "downloaded from the internet" mark) or custom file permissions.

# Security and privacy review — Cetox PC 0.11.0 (commit d44ab63)

## 1. What was looked at, and how

Read in full: `docs/SECURITY.md`, `.github/workflows/ci.yml` and `pages.yml`, `tools/check-*.mjs`, all `.csproj` files,
`src/Cetox.Windows/AdminHelper.cs`, `FileActions.cs`, `ProgramLeftovers.cs`, `DriverStore.cs`, `StartupSwitch.cs`,
`RecycleBin.cs`, `CrashLog.cs`, `NetworkProbe.cs`, `AppCloser.cs`; `src/Cetox.Core/Actions/AdminCatalog.cs`,
`SafetyGuard.cs`, `ActionRunner.cs`, `Models.cs`; `Reports/PathPrivacy.cs`, `HealthReport.cs`, `ReportOutline.cs`,
`Diagnostics/DiagnosticLog.cs`, `Updates/UpdateFlow.cs`; `src/Cetox.App/Updater.cs`, `Program.cs`; parts of
`HoldingStore.cs`, `AppState.cs`, `App.xaml.cs`, `CleanupPage.xaml.cs`; `website/index.html`; decisions D-048, D-049,
D-053, D-056; the 0.10 and 0.11 reviews. Greps over `src` for process starts, network calls, environment switches and
masking call sites. The CI log for versions, warnings and signing lines. Read-only GitHub API queries (release
v0.11.0, tag, branch `main`, rulesets, immutable-releases setting, private vulnerability reporting, repository
security settings).

Not checked: nothing was run on Windows (no helper, no prompt, no shell call was exercised); the `release`
environment's settings (the API path is blocked here); the resolved NuGet versions (the log does not print them);
current advisories for Velopack and PDFsharp; the screenshots in `website/img` and the CI log were not inspected
pixel by pixel for personal data.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| X-01 | The update protections the decisions rely on (immutable releases, protected `main`) are not switched on; the approval click can be bypassed by anyone who can push | High | S | F + I |
| X-02 | `docs/SECURITY.md` sends reporters to a button that is switched off; its "sends nothing" sentence leaves out the Internet check | Medium | S | F |
| X-03 | The helper's SHA-256 does not prove the user's approval: any program running as the user can start the helper with its own list; SECURITY.md words this too strongly | Medium | S (text) / M (code) | F |
| X-04 | Supply chain: a shipped library with a floating version, no lock file, CI actions pinned by tag only, no automatic advisories | Medium | S | F |
| X-05 | Crash details, "Copy log" and the PDF's log use the weak scrubber, not the diagnostic mask | Medium | S | F + I |
| X-06 | "Open folder" hands a bare path to the shell: a program with the folder's name next to it may be started instead | Medium | S | I |
| X-07 | The privacy check's hashed word list can be guessed back; the check misses several places | Medium | S | F |
| X-08 | Reports keep the user's folder names and server names even with "hide file names" | Low | S | F |
| X-09 | Update errors show and log Windows' raw message (can name a company proxy) | Low | S | F + I |
| X-10 | Helper hardening: fields and rules not re-checked on the elevated side | Low | S | F |
| X-11 | Third-party notices: direct libraries only, and not shipped with the program | Low | S | F + I |
| X-12 | The release tag is made on "main", not on the commit that was built | Low | S | F + I |

## 3. Details

### X-01 Update protections that are written down are not in place (High)

- **Evidence (F).** D-048 (`docs/design/decisions.md:57`): "main may not be force-pushed or deleted; releases immutable
  once published". D-053 (line 62) rests on "immutable releases". The GitHub API says otherwise today:
  `immutable-releases` → `{"enabled":false}`; every release v0.1.0 to v0.11.0 has `"immutable":false`;
  `branches/main` → `"protected":false`; `rulesets` → `[]`; `rules/branches/main` → `[]`.
- **Evidence (I).** The approval click guards only the `release` job of `ci.yml` on `main`. `ci.yml` also runs on every
  push to a `v*` branch, from that branch's copy of the file. A changed copy can give a job `contents: write` without
  `environment: release` and replace the files of the newest release (`releases.win.json` plus the package). Velopack
  then checks the swapped package against the swapped checksum and accepts it.
- **When.** A token with push rights is misused or leaks (the owner's account, a team chat's session token, a future
  collaborator), or a mistake in a session deletes or force-pushes `main`.
- **Effect.** Every installed copy that checks for updates is offered the false version with the attacker's own
  "what's new" text; one click installs it. SECURITY.md names only "the GitHub account taken over" as the way in.
- **Recommendation (R).** The owner switches on, in the repository settings: immutable releases; a ruleset for `main`
  (no force-push, no deletion); a tag ruleset for `v*` (no update, no deletion); the `release` environment limited to
  the branch `main`. Add a CI step that reads these settings and fails when one is off, so the document cannot drift
  again. Until done, correct D-048's wording. Optional: build provenance attestation for the release files (free for
  public repositories).

### X-02 SECURITY.md: reporting channel is off; network sentence incomplete (Medium)

- **Evidence (F).** `docs/SECURITY.md` "Reporting a problem": use GitHub's "Report a vulnerability" button. API
  `private-vulnerability-reporting` → `{"enabled":false}`, so the button does not exist.
- **Evidence (F).** "It sends nothing anywhere" and "It contacts GitHub only for this" — but `NetworkProbe.cs:17,58`
  fetches Microsoft's test page when the user presses "Check network". The website states both cases correctly
  ("Cetox goes online in two cases").
- **When / effect.** Someone who finds a hole in a tool that deletes files has no private channel and either opens a
  public issue (the hole is public before a fix) or gives up.
- **Recommendation (R).** Owner: switch on private vulnerability reporting (one setting). Copy the website's
  two-cases sentence into SECURITY.md.

### X-03 The helper cannot know what the user approved (Medium)

- **Evidence (F).** The hash on the command line and the plan on the pipe come from the same unelevated sender
  (`AdminHelper.cs:231-236`); the helper only compares the two (`AdminCatalog.cs:201`). The pipe owner check accepts
  the SID given on the same command line (`AdminHelper.cs:35`, `AdminCatalog.cs:176-177`).
- **When.** A harmful program running as the user starts `Cetox.exe --admin-batch|--admin-startup|--admin-drivers`
  itself with "run as administrator", its own pipe and its own list. No Cetox file needs to be changed. The user sees
  a Windows prompt for Cetox and may say yes out of habit.
- **Effect, bounded by the fixed list (F).** It can delete Windows' temporary files older than a day, Windows Update
  downloads, the delivery cache and memory dumps (evidence of a crash or an attack); move a real leftover folder to
  the Recycle Bin; switch any all-users startup entry off or on (for example a security tool's start entry); remove
  old driver packages. It cannot reach other files: the place list, the re-found leftovers, drivers and startup entries
  and the delete-through-handle check hold (see section 4).
- **Honesty of SECURITY.md.** "It accepts only the list you approved (its SHA-256 is on its command line)" claims more
  than the code can give. The accepted-risk paragraphs speak only of changed program files, not of this simpler way.
- **Recommendation (R).** Text now: say that the helper accepts only actions from the fixed list, whoever starts it,
  and add the case above to the accepted risk. Code later (before a wider public): let the elevated helper show its
  own short confirmation ("Cetox will delete N files from Windows' temporary folder…") when started, or drop the hash
  wording. Decide whether all-users startup switching should exclude entries of security products.

### X-04 Supply chain (Medium)

- **Evidence (F).** `src/Cetox.Windows/Cetox.Windows.csproj:13` `PDFsharp-MigraDoc` `Version="6.2.*"` ships in the
  product; `tests/Cetox.UiTests` `Axe.Windows` `2.*`. No `packages.lock.json`, no locked restore. `ci.yml` uses
  `actions/checkout@v5`, `setup-dotnet@v5`, `upload-artifact@v5`, `download-artifact@v5` (tags), while `pages.yml`
  pins full commit hashes. No `.github/dependabot.yml`; API: `dependabot_security_updates` disabled.
- **When.** A new 6.2.x of the PDF library (or a taken-over publisher account) is picked up by the next release build
  without anyone seeing a change in the repository; the release job, which holds write rights, runs whatever the
  action tags point to that day.
- **Effect.** Code nobody reviewed inside a tool that runs with administrator rights for some jobs; builds are not
  repeatable.
- **Good (F).** The CI build shows 0 warnings with warnings as errors, so NuGet's advisory warnings would stop a
  build; the Pkcs override (`csproj:14`) is the right fix for the advisory PDFsharp brings. But it is pinned by hand
  with no reminder, and no document records which advisory it answers.
- **Recommendation (R).** Pin exact versions; add `RestorePackagesWithLockFile` and `--locked-mode` in CI; pin the four
  actions by commit hash as `pages.yml` does; add a Dependabot file for NuGet and Actions (free); note the advisory id
  next to the Pkcs line.

### X-05 Weak scrubber on three copies that leave the PC (Medium)

- **Evidence (F).** `CrashLog.Scrub` (`CrashLog.cs:45-52`) replaces only the own user folder, user name and PC name.
  It is used for the crash record offered as "Copy details" (`MainWindow.xaml.cs:84`), for "Copy log"
  (`CleanupPage.xaml.cs:1266`) and for the PDF's log section (`AppState.cs:147`). `DiagnosticMask` (file names, other
  users, work OneDrive, servers, e-mails, account numbers) is used only for "Copy diagnostic log".
- **When (I).** A crash whose Windows message names a file ("Could not find file '…\Documents\<private name>.xlsx'"),
  a path under "OneDrive - <company>", another user's profile, or a server share.
- **Effect.** The user pastes the crash details into a chat or ticket believing names are hidden; a file name, the
  employer's name or a colleague's account name goes with it. User names shorter than 3 letters are never replaced.
- **Recommendation (R).** Pass crash details and both log copies through `DiagnosticMask.Mask`; keep `Scrub` only for
  writing the file. Add a test with a crash message holding a work OneDrive path and a file name.

### X-06 "Open folder" through the shell with a bare path (Medium, inference)

- **Evidence (F).** `SpacePage.xaml.cs:188`: `Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })`,
  guarded only by `Directory.Exists(folder)`; the path has no trailing backslash.
- **Inference (I, not run on Windows).** The shell can resolve an extension-less name to a program of the same name
  beside it (`Photos` → `Photos.exe` / `.bat` / `.com`). Folder-named programs are a well-known trick on USB sticks
  and in downloaded archives.
- **When.** The user scans such a drive or folder and presses "Open folder" on that row.
- **Effect.** The planted program starts instead of Explorer, from inside a tool the user trusts.
- **Recommendation (R).** Test it on the Windows runner first (folder `X` plus `X.bat`). Then open folders with a
  trailing backslash or the shell's "explore"/folder class, and add that test.

### X-07 Privacy check: guessable word list, blind spots (Medium)

- **Evidence (F).** `tools/check-privacy.mjs:20-29`: eight words as the first 16 hex digits of an unsalted SHA-256.
  Measured: hashing the repository's public account name and two obvious parts of it the same way matches three of
  the eight entries (four guesses, one second). The remaining five can be tried against name and company lists the
  same way.
- **Effect.** The file says the list "does not publish them itself"; in a public repository it does, for anyone who
  tries. If the list holds a real name or an employer, P-002 is broken by the tool that guards it.
- **Blind spots (F).** Skips all pictures, PDFs and office files (`:33`), so the website screenshots and
  `research/catalogue.xlsx` are never looked at; skips `research/raw/` and `research/catalogue*` (8 files); excludes
  `THIRD-PARTY-NOTICES.txt` although the file is `.md`; checks current files only, not commit messages; has no rule
  for `C:\Users\<name>` paths or PC names; words are split on ASCII only, so a name with other letters or joined to
  digits passes. Commit author data is clean (one generic address, checked).
- **Recommendation (R).** Keep the forbidden words out of the repository: read them from a CI secret (the Git host's
  secret store is the place the rules name), with the hashed list only as a fallback using a keyed hash whose key is
  the secret. Add a rule for `\Users\<name>\` paths other than made-up ones, check commit messages of the push, and
  fix the stale file name.

### X-08 Reports keep folder and server names (Low)

- **Evidence (F).** `PathPrivacy.Mask` (`PathPrivacy.cs:17-39`) hides the profile, other users and "OneDrive - …"
  only. "Hide file names" replaces the file name alone (`HealthReport.cs:83`, `ReportOutline.cs:38`). A UNC scan root
  (`\\server\share`) and company-named sync folders pass unchanged.
- **Effect.** A report with names hidden still shows `%USERPROFILE%\Documents\<private folder name>\(.pdf file)` or a
  company file server's name.
- **Recommendation (R).** With "hide file names" on, reuse `DiagnosticMask.MaskPath` rules ("…" below Documents and
  the like, `\\(server)`); rename the tick box only if the owner prefers to keep the folders (question 2).

### X-09 Raw update error text (Low)

- **Evidence (F).** `Updater.cs:44,64` return `ex.Message`; `MainWindow.xaml.cs:241` writes it to the diagnostic log
  and the banner. `NetworkProbe.cs:71` avoids exactly this ("it names the company's proxy server", review 0.2).
  `DiagnosticMask` hides paths, e-mails and account numbers, not host names.
- **Effect (I).** Behind a company proxy the copied diagnostic log can name the proxy.
- **Recommendation (R).** Map update failures to a few fixed reasons, as the network check does.

### X-10 Helper hardening (Low)

- **Evidence (F).** (a) For a leftovers plan `AdminProtocol.Check` (`AdminCatalog.cs:207-215`) does not refuse
  `KeepCopy`, `CopyFolder` or `UserChose`, which `AdminCatalog.Refuse` (`:112`) refuses for Windows places; the runner
  then may remove empty folders inside the leftover folder (`ActionRunner.cs:100-121`) — bounded, but outside what the
  review showed. (b) The "sub-folder a running program still uses" rule of Windows' temporary folder is applied when
  listing (`:88`) and not again when a plan arrives. (c) The "never from %TEMP%" test compares text
  (`AdminHelper.cs:38-39`); a short 8.3 form of the temp path would not match. (d) `reader.ReadLine()` has no size
  limit (`:67`).
- **Recommendation (R).** Refuse those fields for every helper plan; re-apply the in-use rule in the helper; compare
  long path forms; cap the plan size.

### X-11 Third-party notices (Low)

- **Evidence (F).** `THIRD-PARTY-NOTICES.md` (14 lines) lists direct libraries only and holds no licence texts; no
  project file copies it into the published folder; the About page has no licences entry.
- **Inference (I).** The libraries that ship through Velopack and PDFsharp (not restorable here) are not listed. MIT
  and Apache-2.0 ask for their notice to travel with copies.
- **Recommendation (R).** Generate the list from the restored packages in CI, fail on a licence outside the allowed
  four, and ship the file with a link on About.

### X-12 Release tag made on "main" (Low)

- **Evidence (F).** Release v0.11.0: `target_commitish: "main"`; `vpk upload github` gets no commit (`ci.yml:157-158`).
  The tag points to d44ab63 today, which is the built commit.
- **When (I).** A second push reaches `main` while a release waits for the approval click: the tag would name a newer
  commit than the files were built from.
- **Recommendation (R).** Pass the built commit to the upload (or create the tag from `$GITHUB_SHA` first) and check
  after publishing that the tag equals it.

## 4. What works well — keep it

- **Delete through the checked handle** (`FileActions.cs:249-298`): no link following, exclusive open, size and time
  compared on the handle, the handle's real path compared with the listed one, hard links refused. A junction swapped
  into `C:\Windows\Temp` cannot redirect the elevated delete. (F)
- **The helper re-finds everything itself**: fixed places with the real Windows folder, leftovers searched again and
  offered only when the whole tree is writable by administrators alone, drivers and startup entries looked up again,
  driver names matched by pattern. Unknown input is refused as a whole. (F)
- **Pipe design**: random 128-bit name, one instance, access for the account and administrators only, owner checked
  by the helper, identification-level connection so the window cannot borrow the administrator's rights; the helper
  runs before Velopack and writes nothing to disk. (F)
- **No cmd, PowerShell, self-copy or %TEMP% execution** found in `src` (grep); not single-file; documented Windows
  calls only (SetupAPI, shell delete, file handles). `asInvoker` manifest. (F)
- **Holding area**: Cetox trusts only its own list in the private app folder, checks owner and permissions of the
  account folder, and restores a copy only when its SHA-256 matches. (F)
- **Update flow**: nothing downloads before the click, notes shown as plain text, pre-releases never offered, an older
  version needs its own yes; no token in the program. SECURITY.md is open about "no code signing" and "no own
  signature". (F)
- **Diagnostic mask and the CI privacy test of the real report** (user and PC name of the runner must not appear);
  PDF metadata carries no names; the network check uses fixed failure reasons. (F)
- **Website**: one file, no outside requests, no cookies, and its claims match the code (two online cases, unsigned
  installer said plainly). `pages.yml` pins actions by hash and injects the repository name at deploy time. (F)

## 5. Product questions for the owner

1. **Repository settings for X-01 and X-02** — (recommended) switch on immutable releases, the two rulesets and
   private vulnerability reporting now, about ten minutes, no cost; or keep them off and rewrite D-048, D-053 and
   SECURITY.md to say so.
2. **"Hide file names" (X-08)** — (recommended) it also hides your own folder names below Documents, Downloads and
   the like; or keep folders visible and rename the tick box so it promises only what it does.
3. **Helper confirmation (X-03)** — (recommended for 1.0 "colleagues") correct the text only and record the accepted
   risk; before a wider public release, add the helper's own one-line confirmation of what it is about to do.

Cross-area notes: reliability — the elevated helper calls the shell's Recycle Bin delete with no owner window, and
the bin's size is read from the user's own registry settings (`RecycleBin.cs:68-83,104-118`); code — the "older
version" branch of the update flow may be unreachable because Velopack is asked only for newer versions
(`Updater.cs:66-76`).

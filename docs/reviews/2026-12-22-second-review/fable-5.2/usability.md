Model: Fable 5.2 (claude-fable-5-2)

# Usability, wording and product honesty — Cetox PC 0.11.0 (commit d44ab63)

## 1. What I looked at, and how

I walked three users through their tasks: a non-technical friend with a nearly full C:, a colleague on a company
laptop without admin rights, and the IT person who receives the report. I read every on-screen text
(`src/Cetox.Core/Texts.cs`, all 1,136 lines), the page code and layouts (`src/Cetox.App/Pages/*.xaml(.cs)`,
`MainWindow.xaml(.cs)`, `Updater.cs`, `Program.cs`, `AppState.cs`), the report builders
(`Core/Reports/HealthReport.cs`, `ReportOutline.cs`, `PathPrivacy.cs`), the findings logic
(`Core/Overview/Findings.cs`), the cleanup catalogue and way chooser (`Core/Cleanup/CleanupCatalog.cs`,
`Core/Actions/Planning.cs`), the Windows support table (`Core/Status/StatusChecks.cs`), `website/index.html` (all
visible text and links), `README.md`, `docs/STATUS.md`, `docs/TESTING.md`, `CHANGELOG.md`, the roadmap and the
0.11.0 release notes. I decoded the 45 screenshots from the CI log into `/tmp/review-fable/shots-usability/` and
looked at 19 of them (all Light pages, review, result, your files, admin review, selection bar, update banner with
notes, one website picture).

**Not checked:** I could not run the app, so nothing here was clicked. The installer, the SmartScreen warning, the
real Windows prompt on a standard account, the PDF's actual pages, Dark mode screens and high-contrast mode were
not seen. Findings marked **I** are inferences from code or a screenshot and should be confirmed on the test PC.
The screenshots come from a CI runner (a server with two drives), so they do not show a one-drive laptop.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| F-01 | Overview cards say cleaning and turning off startup apps "come later" — both exist | High | S | F |
| F-02 | Report and PDF say "nothing was removed" after a cleaning; Overview says "Cetox changed nothing" | High | S | F |
| F-03 | Website promises things the app does not do (old downloads, "Check first", one prompt per batch) | High | S–M | F |
| F-04 | The main journey (full C: → clean) has no path: low-space card leads to Space, a dead end | Medium | M | F |
| F-05 | On a one-drive PC the holding area does not exist and the Recycle Bin frees nothing; no button to finish | Medium | M | F+I |
| F-06 | Many places show a size but no tick box and no reason why | Medium | S–M | F |
| F-07 | Admin review shows a blank choice and a false reason ("no other fixed drive has room") | Medium | S | F |
| F-08 | One admin cleaning asks for Windows' prompt twice (password twice on a standard account) | Medium | M | F |
| F-09 | "Keep this one" and the "never removed" reason sit off screen in the review list | Medium | S | F+I |
| F-10 | Update: no progress while 80 MB downloads; a failed download says "Could not check" | Medium | S | F |
| F-11 | Holding area: a batch does not say what is in it; "Remove them" deletes for good without saying so | Medium | M | F |
| F-12 | Public README still says "version 0.0.1, a smoke test" and "working name" | Medium | S | F |
| F-13 | No way to reach anyone: "send the report" / "your bug report" name no address; no help, no licence info | Medium | S | F |
| F-14 | "Ask IT" on every status line (home users have no IT); Windows 10 "gets no security fixes" can be wrong | Medium | S | F+I |
| F-15 | Report from IT's view: no action log in the text report, no memory size, incomplete unless pages were visited | Medium | M | F |
| F-16 | Uninstalling with files in the holding area leaves them in a folder nobody can restore from | Medium | M | I |
| F-17 | Settings live on "About"; the sign-in note sits under the wrong setting | Low | S | F |
| F-18 | Overview says "Nothing to look at right now" while it is still reading | Low | S | F |
| F-19 | Result page is headed "Done" even when nothing was done; the result sits under an empty list | Low | S | F |
| F-20 | Wording: several words for one thing, and leftover jargon | Low | S | F |
| F-21 | Cut-off texts at 1024 × 720 | Low | S | F |
| F-22 | Website: "never red warnings" beside a red "Problem" state; pictures show a two-drive PC | Low | S | F |
| F-23 | Startup apps: nothing helps the user decide what is safe to turn off | Low | M | I |

Count: High 3, Medium 13, Low 7.

## 3. Findings in detail

### F-01 Overview cards say the features "come later" (High, S, F)

- **Evidence.** `Texts.cs:923` `FindingCleanupDetail = "Caches and temporary files that rebuild by themselves.
  Removing them comes in a later version."` and `Texts.cs:555` `FindingStartupDetail = "… You can review them now;
  turning them off comes later."` Both are live: `Findings.cs:43` and `Findings.cs:61`. Removing has existed since
  0.5.0, turning off since 0.9.0.
- **When.** After a Look on Clean up finds enough "Safe" space, and on any PC with 6 or more startup programs.
- **Effect.** The friend with the full drive reads on the first page that Cetox cannot remove anything yet, and
  stops. It is the product's own front page contradicting the product.
- **R.** Rewrite both ("Tick them on Clean up and review the list before anything goes." / "Turn off the ones you
  do not need; Undo puts them back."). Add a test that fails on the words "later version" / "comes later" in
  `Texts.cs`. Same sweep: `Texts.cs:925` `CleanupActNote` ("Places marked Safe can be removed") is also behind the
  product — your own files and admin places can be ticked too (`CleanupPage.xaml.cs:282-283`).

### F-02 "Nothing was removed" / "changed nothing" after a cleaning (High, S, F)

- **Evidence.** `Texts.cs:924` `CleanupReportHeading = "What could be cleaned (sizes only; nothing was removed)"`,
  used unconditionally in the text report (`HealthReport.cs:72`) and as a PDF chapter title
  (`ReportOutline.cs:100`). The PDF then adds "Cetox's action log" (`ReportOutline.cs:121`) listing what was
  removed. `Texts.cs:560` `LookedAt = "Looked at HH:mm · Cetox changed nothing"` is likewise fixed text on the
  Overview (`OverviewPage.xaml.cs:73`), also after the user cleaned or switched a Windows setting in this session.
- **When.** Any report made after a cleaning in the same session (the normal case: clean, then send the report).
- **Effect.** The IT person reads "nothing was removed" in a document whose last chapter lists removals. For an
  "honest" tool this is the wrong sentence to get wrong.
- **R.** Heading: "What could still be cleaned (sizes now)". Overview: "Looked at 09:14 · looking changes nothing".
  Put a one-line "What Cetox changed" count near the top of the report (see F-15).

### F-03 Website promises the app does not keep (High, S for words / M for features, F)

The page closes its "Not yet" list with "What's listed on this page is in the version you download today"
(`website/index.html:380`). Three statements are not:

1. `index.html:319` "Your files: Duplicate files, big files untouched for six months, **old downloads**. Listed one
   by one; you choose each file." Old downloads cannot be chosen: `YourFilesPlanner.cs:20-21` handles only big old
   files, duplicates and leftovers, so the place gets no tick box (`CleanupPage.xaml.cs:282`).
2. `index.html:318` "Check first: … Read the line, then decide." There is nothing to decide in Cetox: Check-first
   places are never tickable (`Planning.cs:33` `CanPlan => Risk == Safe`). See F-06.
3. `index.html:434` "Windows' own prompt asks **once for each batch you approve**." It asks twice (F-08).

- **Effect.** A visitor downloads for exactly these (old downloads are the classic space eater) and finds a list
  without tick boxes.
- **R.** Either make them true for 1.0 (recommended for old downloads: the planner already handles the same kind of
  list for big old files) or move them to "Not yet" and reword. Add the page's claims to the release checklist.

### F-04 The main journey has no path (Medium, M, F)

- **Evidence.** The low-space card's button is "See what fills C:" and opens **Space** (`Findings.cs:55-57`). Space
  shows folders and files and one button, "Open folder" (`SpacePage.xaml.cs`); nothing leads on to Clean up. The
  "could be cleaned safely" card appears only after the user has already found Clean up and pressed Look
  (`Findings.cs:41`, `App.State.Cleanup` is null until then), and it is ranked "Info", below every status card
  (`Findings.cs:62` takes the top 3 by level). On Clean up every place is ticked one by one; there is no "tick all
  Safe" (`CleanupPage.xaml`).
- **Effect.** First start with a full C: → a scan of 1–2 minutes → a folder tree ("Users 180 GB") → stuck. The
  feature that solves the problem is one menu entry away and nothing says so. On the CI screenshot the first card
  is instead about a missing security chip ("ask IT").
- **R.** (a) Give the low-space card two buttons: "See what can be cleaned" (primary, opens Clean up and starts
  Look) and "See what fills C:". (b) On Space, after a scan, one line: "To free space safely, open Clean up."
  (c) A "Tick all Safe" button in the selection bar (still review before anything goes). (d) Consider starting
  Look automatically when Clean up is first opened: looking changes nothing.

### F-05 One-drive PC: no holding area, and the Recycle Bin frees nothing (Medium, M, F+I)

- **Evidence (F).** The holding area needs a fixed drive other than the Windows drive (`Planning.cs:75-76`);
  otherwise the Recycle Bin is pre-selected with "This PC has no other fixed drive…" (`Texts.cs:1023`). The bin
  option says "the space comes free when the bin is emptied" (`Texts.cs:1020`). The Recycle Bin place has no tick
  box and no button (screenshot `light-15-SelectionBar.png`; only `windows-old` gets an action,
  `CleanupPage.xaml.cs:284-290`). The result then prints the measured gain (`Texts.cs:1049-1051`).
- **Inference.** Most laptops (the friend's, the colleague's) have one drive. Their run ends with "C: has 0 bytes
  more free space now (measured)" or even "went down", and no button to finish the job. Honest, but it reads as
  "it did not work".
- **Effect.** The headline safety feature on the website (holding area, pictures show drive D:) is absent for the
  typical user, and the fallback does not solve their problem in the app.
- **R.** On the result after a Recycle Bin run say: "The space comes free when you empty the Recycle Bin" with a
  button "Open the Recycle Bin" (the Shell opens it, as for Open folder). Give the Recycle Bin place the same
  button. Say on the website that the holding area needs a second drive (it says "on another drive" once; the FAQ
  answer does not). See question Q1.

### F-06 Places with a size but no tick box and no reason (Medium, S–M, F)

- **Evidence.** Not tickable: classic Teams cache, Spotify, developer package caches, embedded tool caches,
  OneDrive files (all Check first), Recycle Bin, Old downloads, hibernation file (`CleanupCatalog.cs:90-123`,
  `Planning.cs:33`, `YourFilesPlanner.cs:20`). The row simply lacks a box (`CleanupPage.xaml`: `TickVisibility`).
  The tiles at the top add these sizes up ("Check first 559.0 MB", "Your files 131.6 MB" in
  `light-9-Cleanup-after-look.png`).
- **Effect.** The biggest numbers on the page are often exactly the ones the user cannot act on (package caches,
  OneDrive, downloads). Nothing says "Cetox does not clean this; here is how you do it".
- **R.** Each untickable row gets one line "Cetox does not remove this (yet). To do it yourself: …" and, where
  Windows has a page, the button pattern already used for Windows.old. Decide per place for 1.0 (Q2).

### F-07 Admin review: blank choice and a false reason (Medium, S, F)

- **Evidence.** `light-14-AdminReview.png`: the second radio button has no text at all, and the first reads
  "Holding area: no other fixed drive has room for this batch" on a PC whose D: has 146 GB free. Cause:
  `ReviewAdmin` never sets `WayRecycleText` (`CleanupPage.xaml.cs:565-575`; it is only set in the normal review,
  line 412), and `UpdateHoldingText` falls back to `WayHoldingNone` because the drive list is empty (line 791).
- **Effect.** A wrong statement and an unexplained empty control on the one screen where the user is about to
  delete Windows files for good.
- **R.** In admin reviews hide the ways that do not apply and keep only the explanation that is already there
  ("Windows' own files are only deleted for good…").

### F-08 Two Windows prompts for one admin cleaning (Medium, M, F)

- **Evidence.** Listing elevates (`CleanupPage.xaml.cs:538` `AdminBridge.ListAsync`), deleting elevates again
  (line 997 `RunAsync`). The checklists say so: 0.10.0 step 8 "press **Yes** twice", 0.9.0 step 15 "**Yes**
  again". `CLAUDE.md` promises "one Windows elevation prompt per approved batch"; the website says "asks once for
  each batch you approve".
- **Effect.** On a company laptop the colleague must find someone to type an administrator's name and password
  twice within a minute, the first time before any list was shown. The owner could not test this step at all
  (0.10.0 step 8: "no administrator password").
- **R.** Tell the user before the first prompt ("Windows asks twice: once to list the files, once to remove
  them"), and fix the website sentence. Better, if the dev team finds it safe: keep the elevated helper alive
  between list and delete so one prompt covers both (cross-area: security reviewer).

### F-09 "Keep this one" is off screen (Medium, S, F+I)

- **Evidence.** In the review list the button and the "never removed: …" reason are docked to the right of each
  row (`CleanupPage.xaml`, `DockPanel.Dock="Right"`), inside a list that scrolls sideways
  (`Styles.xaml:820`). `light-13-YourFiles.png` shows a duplicate group with "stays" and a tick box, a horizontal
  scroll bar, and no button in sight. The UI test presses it through automation (`PagesTests.cs:532-562`,
  `Invoke`), which works on things a person cannot see.
- **Inference.** Real paths in nested folders are as long as the test's, so many users will never see the button
  or the reason why a copy has no box.
- **R.** Put the button and the reason at the left, before the path, or wrap paths instead of scrolling. Add a
  pointer check that the button lies inside the visible list.

### F-10 Update: silent download, wrong failure message (Medium, S, F)

- **Evidence.** "Update and restart" hides the banner and waits (`MainWindow.xaml.cs:230-244`); nothing says
  "Downloading…". The package is 80.8 MB (`ci-log.txt:1503`). On failure the banner shows
  `UpdateFailed` = "Could not **check** for updates: {raw error}" with a button labelled "Check for updates" that
  in fact starts the download again (line 242; `_bannerAsksFirstRun` is false).
- **Effect.** On a slow line the app looks idle for minutes, then vanishes and restarts. Behind a company proxy the
  user reads a raw .NET message.
- **R.** Keep the banner: "Downloading Cetox 0.12.0…" with the button disabled; own text for a failed download
  ("The download did not finish. Nothing was changed. Try again") and a short list of plain reasons (no internet,
  blocked by the network).

### F-11 Holding area: what is in a batch? (Medium, M, F)

- **Evidence.** A batch is one line: date · drive · file count · size (`Texts.cs:1065`). No place names, no way to
  open the list. "Restore" and "Remove now" work on the whole batch only. The expired card's button is "Remove
  them" (`Texts.cs:1077`) and deletes for good at once (`CleanupPage.xaml.cs:1195-1207`), while the per-batch
  "Remove now" asks "Remove … for good?" first.
- **Effect.** A week later "14 Dec, 09:15 · D: · 13,330 files · 2.6 GB" tells nobody whether it is safe to remove.
  The safety rule says nothing is deleted that the user cannot see listed; here the list was only seen at review
  time.
- **R.** Add the place names to the line ("Temporary files, Edge cache"), a "Show files" toggle (the manifest has
  them), and name the expired button "Remove for good" with the same one-line confirmation.

### F-12 Public README is two months behind (Medium, S, F)

- **Evidence.** `README.md:6` "**Status:** version 0.0.1, a smoke test"; line 4 "Working name"; the product is
  called "Cetox" there and "Cetox PC" everywhere else. The website's footer links to this page ("Source on
  GitHub").
- **R.** Rewrite for visitors: what it is, the download link, the three promises, licence; no version number in the
  text (point to Releases).

### F-13 No way to reach anyone, no help (Medium, S, F)

- **Evidence.** `Texts.cs:582` "Please copy this message into your bug report", `Texts.cs:1043` "This should not
  happen: please send the report", `Texts.cs:976` "send it to whoever helps you" — no address, link or page
  anywhere in the app (About has updates, warnings, diagnostics only: `AboutPage.xaml`). There is no user guide
  (the roadmap's 1.0 row lists one), no link to the website, and the licence and third-party notices are not
  reachable from the app.
- **Effect.** The colleague who hits an error has a clipboard full of diagnostics and nowhere to paste it.
- **R.** About gets three links: "Report a problem", "How Cetox works" (website), "Licences". See Q4.

### F-14 "Ask IT", and the Windows 10 statement (Medium, S, F+I)

- **Evidence (F).** "ask IT" / "tell IT" appears in 10 status lines (`Texts.cs:748-826`), e.g. the first card in
  `light-1-TabOverview.png`. The first audience includes friends at home.
- **Evidence (I).** Any Windows 10 PC gets "Microsoft stopped updating this version on 14 Oct 2025. It gets no
  security fixes; upgrade it." as a red Problem (`StatusChecks.cs:157,189`, `Texts.cs:765`). The code comment
  itself says "paid extended updates aside": a PC enrolled in extended updates does get fixes, so the sentence is
  false there. I found no check for that enrolment.
- **R.** "ask IT" → "ask whoever looks after this PC" (or pick by the join state Cetox already reads: joined to a
  company → "IT"). Windows 10: "…unless this PC is enrolled in Extended Security Updates", state Attention not
  Problem. Also `SupportUnknown` on a server says "does not know … yet", which is not planned at all.

### F-15 The report as IT receives it (Medium, M, F)

- The **text report** has no action log (`HealthReport.cs`), the PDF has (`AppState.cs:146`). IT cannot see from
  the pasted text what Cetox changed.
- **No memory size** anywhere in the report, although "memory in use" is on the Overview; nor the Windows settings
  Cetox may have switched.
- **Incomplete by default:** Space and Clean up say "No space scan yet" / "not looked at since Cetox was opened"
  (`Texts.cs:696,1098`) unless the user visited those pages first. The friend who is told "send me the report"
  sends half of one.
- The summary flags low space below a fixed 10 % (`HealthReport.cs:30`), while the app warns at the user's own
  level (`AppState.WarnPercent`): the two can disagree.
- **PDF:** every startup app that is On is drawn in the "worth a look" colour (`ReportOutline.cs:110`), which makes
  a normal PC look full of warnings; "CPU" is a literal there (line 116) while the app says "processor".
- The report never names the PC (by design, P-002). IT with five tickets cannot tell them apart (Q3).
- **R.** A "Collect everything" button on Report (runs Look and a scan of the Windows drive, then builds); add
  memory, the action log and a "Changed by Cetox" line to the text report; neutral colour for startup rows.

### F-16 Uninstall with held files (Medium, M, I)

- **Evidence.** The uninstall hook only removes the sign-in check (`Program.cs:21-23`). Held files live in a
  holding folder at the root of another drive (`HoldingStore.cs:55`); nothing in the docs or website mentions
  uninstalling. Not tested.
- **Effect (I).** A user who uninstalls keeps gigabytes in a folder they do not know, and cannot restore from it
  without reinstalling.
- **R.** Website FAQ entry "How do I remove Cetox?" that says so; ideally the About page lists where the holding
  folder is. Product question Q5.

### F-17 Settings on "About" (Low, S, F)

`AboutPage.xaml:36-49`: "Keep files in the holding area for" sits under the heading "Space warnings", and the note
explaining the sign-in check (line 49) is placed under the holding-days row, not under its own tick box. A user
looking for "how long are my files kept" will not look under About. **R.** Rename the menu entry "Settings and
about" or split; move the note up; give holding days its own heading.

### F-18 "Nothing to look at right now" too early (Low, S, F)

`banner-light-notes.png`: "Worth a look · 0 / Nothing to look at right now." while the tile still says "Measuring…"
and "Look again" is disabled. The card is drawn before the status reading ends (`OverviewPage.xaml.cs:132`,
status arrives later via `StatusChanged`). **R.** Show "Still looking…" until the first reading is in.

### F-19 "Done" when nothing was done (Low, S, F)

`CleanupPage.xaml.cs:1104` sets the heading to "Done" for every outcome, including "Nothing was removed: Cetox
could not write its action log first" and a failed admin step. The result lines sit below a large, mostly empty
list (`light-12-Result.png`). **R.** Heading by outcome ("Done" / "Nothing was removed" / "Partly done"); result
lines above the list.

### F-20 Wording (Low, S, F)

- One action, four words: **Look** (Clean up), **Scan** (Space), **Check** (network), **Refresh** (Running), plus
  "Look again". "Look" is also the docs' word for the colour mode ("Light look" in the checklist).
- "administrator rights" / "admin rights" / "Needs admin" / "Needs IT (admin rights)" (`Texts.cs:583,732,868,875`).
- "Delete permanently" / "for good" / "Remove now" / "Remove them" for the same act.
- Jargon left: "batch", "fixed drive", "a reserve left" (`:1024`), "hard links" shown after every scan (`:585`),
  "(private) memory" (`:654`), "definitions" (`:758`), "Delivery Optimization", "GitHub" in the first question a
  new user sees (`:728`), "✓ … —" in the log line (`CleanupPage.xaml.cs:1293`).
- `Texts.cs:955` "files that change before then are left alone" — before when?
- `Texts.cs:732` "Cetox could not read this without admin rights or on this PC." is hard to parse.
- **R.** A one-page word list (one word per thing) and a pass over `Texts.cs` before 1.0.

### F-21 Cut-off texts at 1024 × 720 (Low, S, F)

`light-2-TabSpace.png`: the "What grew" sentence is cut ("…Scan it again another day"; `SpacePage.xaml:76`
`TextWrapping="NoWrap"`), and the folder tree shows three rows. Overview tiles: "Host Process for…", "Measuring for
o…", "Windows Server…". Startup columns cut names and paths. With the update notes open the menu's last entries
slide under the colour-mode switch (`banner-light-notes.png`).

### F-22 Website details (Low, S, F)

"Never: A health score, **red warnings** or countdowns" (`index.html:364`), while the status page has a red
"Problem" state (`Light.xaml:58` `#B42318`) and "restore for 7 days". Reword to what is meant ("no alarm
messages"). The four pictures show a PC with drive D:, so every visitor with one drive sees a different review
screen (F-05).

### F-23 Startup apps: no help deciding (Low, M, I)

The table gives name, publisher, scope and path (`light-4-TabStartup.png`); a non-technical user cannot tell
"SecurityHealth" from an updater. Honest, but it leaves them stuck. **R.** One plain line for well-known entries
("Part of Windows Security: leave on"), nothing for unknown ones. The line "Not listed yet: Store apps and
scheduled tasks" is a promise to keep or drop for 1.0.

**For other reviewers (one line each).** Licences: are `THIRD-PARTY-NOTICES.md` and the licence inside the
installer package? Dev: the 1.0 roadmap row names "roll-back", and I found no user-visible way back to a previous
version. Security: F-08 (keeping the helper alive between list and delete).

## 4. What works well — keep it

- The **review screen**: every file listed, the way pre-selected with its reason, the button naming exactly what
  will happen ("Move 567.0 KB to the holding area on D:"), permanent deletion never pre-selected.
- The **"If removed:" line** on every place. It is the best sentence in the product and what sets it apart.
- **Honest results**: "left alone" with the reason per file, and space gained as measured, not as hoped.
- **The first-run question** asks before any network contact and says what it contacts.
- **Privacy in what leaves the PC**: user folder, other users, work OneDrive and company name masked; "Hide file
  names"; the diagnostic copy says what it hid.
- **Error texts** almost always say what was not changed ("Nothing was changed", "Nothing else was changed").
- **Windows settings page**: says plainly which two settings Cetox cannot change and opens Windows' own page.
- The website's **"Not yet" list** and the unsigned-installer explanation are the right kind of candour; they
  only need to be complete (F-03).

## 5. Product questions for the owner

- **Q1. One-drive PCs** (F-05). A: keep the Recycle Bin as the way, add "Open the Recycle Bin" and a clear
  sentence in the result (recommended; small, honest). B: also let Cetox empty the Recycle Bin as a tickable
  "Your files" place with its own review list (more work, completes the job inside Cetox). C: leave as is.
- **Q2. Places without a tick box** (F-06). A: for 1.0 make old downloads choosable file by file, and give every
  other untickable place a "how to do it yourself" line (recommended). B: make Check-first places tickable too,
  with the cost repeated in the review. C: only add the explanation lines.
- **Q3. PC name in the report** (F-15). A: a tick box "Include this PC's name", off by default (recommended, P-001).
  B: never (as now).
- **Q4. Where do problem reports go?** (F-13). A: a link to the public repository's issue page (recommended: free,
  public like the code). B: an e-mail address. C: nothing in the app, colleagues tell the owner directly.
- **Q5. Uninstall with held files** (F-16). A: explain on the website and show the holding folder's place on About
  (recommended). B: ask at uninstall (needs investigation of what the installer allows).
- **Q6. Admin prompts** (F-08). A: say "Windows asks twice" before the first prompt and fix the website now; look
  at one prompt later (recommended). B: one prompt before 1.0.

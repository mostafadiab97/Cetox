# Usability, wording and product honesty — Cetox PC 0.11.0 (prefix F-)

## 1. What I looked at and how

I walked three users (a non-technical friend with a nearly full C:, a colleague on a company laptop without admin
rights, the IT person who receives the report) through first start, finding the problem, cleaning, undoing, sending
the report/PDF/diagnostic log, and updating. Sources: every on-screen text in `src/Cetox.Core/Texts.cs` (read in
full), `Pages/CleanupPage.xaml(.cs)`, `OverviewPage`, `AboutPage`, `ReportPage`, `MainWindow.xaml.cs`, `App.xaml.cs`,
`Updater.cs`, `Overview/Findings.cs`, `Actions/Planning.cs`, `Cleanup/CleanupCatalog.cs`, `Reports/HealthReport.cs`,
`Reports/ReportOutline.cs`, `Diagnostics/DiagnosticLog.cs`, `Status/StatusChecks.cs`; the text of
`website/index.html` and `README.md`; `docs/TESTING.md`, `docs/release-notes/0.11.0.md`, `docs/design/roadmap.md`;
the 45 screenshots decoded from `ci-log.txt` (20 light-mode and banner/website shots read as five contact sheets in
`/tmp/review/shots-usability/`). **Not checked:** the running app (no Windows here), the real installer and
SmartScreen screens, the Windows elevation prompt, the PDF's actual look (only its outline code), dark-mode shots
(not opened), `docs/testing/past-checklists.md` and the CHANGELOG beyond a grep for owner reports, Velopack's exact
exit behaviour during an update.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| F-01 | Website (and tiles) promise cleaning of "Check first", old downloads and more; the app cannot remove them and does not say so | High | S (words) / M (actions) | F |
| F-02 | Overview cards still say "turning them off comes later" and "Removing them comes in a later version" | High | S | F |
| F-03 | Admin review: "Delete permanently" is pre-selected against the website's "never pre-selected"; one option shows a false reason, one has no label | High | S | F |
| F-04 | README on the public repository home page says "version 0.0.1, a smoke test" | Medium | S | F |
| F-05 | A full C: does not lead to cleaning: the low-space card opens Space, which has no way on to Clean up | Medium | S | F |
| F-06 | Review list is hard to judge: raw monospace paths, file names cut off at the right edge | Medium | M | F |
| F-07 | One error sentence ("Measuring failed … Press Refresh") reused in 12 places where it does not fit; update errors mislabelled | Medium | S | F |
| F-08 | "Cetox changed nothing. Please copy this message into your bug report": not guaranteed, and there is nowhere to report | Medium | S | F/I |
| F-09 | No help, no short guide, no link to the website or releases anywhere in the app | Medium | M | F |
| F-10 | The report for IT depends on which pages the user happened to open; text and PDF differ; no memory facts | Medium | M | F |
| F-11 | "Update and restart": no progress for an 80 MB download, and it can be pressed while a cleaning runs | Medium | S | F/I |
| F-12 | Standard-account user must face an administrator password prompt before getting the note for IT | Medium | S | F |
| F-13 | Several words for the same thing (look/scan/refresh, apps/programs, restore/undo, for good/permanently, admin) | Low | M | F |
| F-14 | Website "Never … red warnings" while the Problem state is red; About "sends nothing anywhere" is broader than the website's accurate wording | Low | S | F |
| F-15 | Windows status wording: Windows 10 "gets no security fixes; upgrade it"; "could not read this without admin rights or on this PC" | Low | S | F/I |
| F-16 | PDF/report details: every enabled startup app is marked as a warning; "CPU" vs "processor"; dialog words outside the text file | Low | S | F |
| F-17 | "Done" page: heading says Done whatever happened; large empty list; "Restore this batch" vs "Undo" in the checklist | Low | S | F |
| F-18 | Outdated public docs: `docs/TESTING.md` "keeps its one setting … writes no logs"; diagnostic note says paths are "hidden" | Low | S | F |

### F-01 Website promises cleaning the app does not offer (High)
- **Evidence (F).** `Planning.cs:33` `CanPlan(loc) => loc.Risk == CleanupRisk.Safe && loc.Scanner is null`;
  `YourFilesPlanner.cs:20-21` handles only `BigOldFiles or Duplicates or Leftovers`; `CleanupPage.xaml.cs:282-283`
  gives a tick box only for those plus the four `AdminCatalog` places, old drivers and program leftovers. So these
  rows are shown with a size and **no tick box, no button and no reason**: classic Teams cache, Spotify data,
  developer package caches, embedded tool caches, OneDrive local files (the whole "Check first" tile), Recycle Bin,
  Old downloads, hibernation file. (Windows.old has a button to Windows' storage page; good.)
  Website `index.html:318` "Check first … Read the line, then decide."; `:319` "Your files: Duplicate files, big
  files …, old downloads. Listed one by one; you choose each file."; `:380` "What's listed on this page is in the
  version you download today." Screenshot `light-15-SelectionBar`: Recycle Bin 131.6 MB, no tick box.
  In the app the opposite inaccuracy: `Texts.cs:925` "Places marked Safe can be removed" although your files and
  admin places can be removed too.
- **When.** Every Look. The friend with a full C: sees "Check first 559 MB", "Recycle Bin 131 MB" and cannot act.
- **Effect.** A stated promise is false; the user hunts for a missing tick box and concludes the app is broken.
- **Recommendation (R).** For 1.0 at least: (a) a one-line reason on every row without a tick box ("Cetox does not
  remove this yet: …" plus the Windows way, e.g. a button "Open the Recycle Bin", "Free up space" for OneDrive);
  (b) correct the website lines and `CleanupActNote`. Better: add "Empty the Recycle Bin" (Windows' own call) and
  old downloads to the your-files planner, since both are the first things a full-drive user expects.

### F-02 Overview cards with outdated statements (High)
- **Evidence (F).** `Texts.cs:555` "You can review them now; turning them off comes later." (used at
  `Findings.cs:61`, shown from 6 enabled startup programs); `Texts.cs:923` "Caches and temporary files that rebuild
  by themselves. Removing them comes in a later version." (used at `Findings.cs:43`, shown after a Look that found
  1 GB or more of Safe items, `CleanupCatalog.cs:168`). Both actions exist since 0.5/0.9.
- **Effect.** The first screen tells exactly the users with the most to gain that the product cannot do it.
- **Recommendation (R).** Reword ("Turn off the ones you do not need on Startup apps." / "Tick them on Clean up and
  review the list."); add a unit test that no text contains "later version" / "comes later".

### F-03 Admin review contradicts "never pre-selected" and shows a false reason (High)
- **Evidence (F).** `CleanupPage.xaml.cs:570-571` `WayPermanent.IsChecked = !_adminLeftovers; // the only way for
  each kind`, same for drivers (`:608`). Website `index.html:330` "Delete permanently: never pre-selected", `:432`
  "permanent deletion is never pre-selected", `:281` "you can bring things back". Screenshot `light-14-AdminReview`:
  first option reads "Holding area: no other fixed drive has room for this batch." while D: has 146.6 GB free (the
  text comes from `:791`, `WayHoldingNone`, because no drive is offered in admin review); the second radio button
  has **no text at all** (`WayRecycleText` is never set on the admin path).
- **Effect.** A public promise is false in one flow; a wrong reason is shown; an empty option looks like a bug.
- **Recommendation (R).** In admin review hide the two ways that do not apply and show one sentence (the existing
  `AdminWayWhy` is good) above the button; on the website say "never pre-selected for your files and caches;
  Windows' own files can only be deleted for good, as Disk Cleanup does".

### F-04 README says 0.0.1 (Medium)
- **Evidence (F).** `README.md:6` "**Status:** version 0.0.1, a smoke test." The product is "Cetox" there, "Cetox
  PC" everywhere else; no link to the website or the download.
- **Effect.** The repository is public and the update notes send users to "Cetox's GitHub page"; the first thing
  they read is wrong.
- **Recommendation (R).** Three lines for users (what it is, download link, website) above the developer part; no
  version number in the README (point to Releases) so it cannot age again.

### F-05 A full C: does not lead to cleaning (Medium)
- **Evidence (F).** `Findings.cs:55-57`: the low-space card's only action is `ScanDrive` ("See what fills C:"),
  which opens Space (`OverviewPage.xaml.cs:206`). Space offers only "Open folder" (screenshot `light-2-TabSpace`).
  The "could be cleaned safely" card needs `App.State.Cleanup`, i.e. the user already found Clean up and pressed
  Look. Shortest path today: Clean up → Look → tick (one per place) → Review… → Move = 5 clicks minimum, none of
  them suggested by the Overview.
- **Effect.** The friend lands in a folder tree of sizes and stops; the tool's main job is one tab away, unsignposted.
- **Recommendation (R).** Low-space card: primary button "See what can be cleaned" (opens Clean up and starts Look,
  which changes nothing), secondary "See what fills C:". On Space, one line with a link to Clean up.

### F-06 Review list is hard to judge (Medium)
- **Evidence (F).** Screenshots `light-11-Review`, `light-13-YourFiles`: every row is `size + full path` in a
  monospace font; at the 1024-wide window the path is cut before the file name and a horizontal scroll bar appears;
  200 rows differ only past the cut. For your own files the tick box decides on a line whose file name is not visible.
- **Effect.** "You see every file first" is true on paper; in practice the user approves a list he cannot read.
- **Recommendation (R).** File name first (bold), folder after it with the middle shortened; the place heading
  carries the common folder once. The saved text list can stay as it is.

### F-07 Error sentences that do not fit (Medium)
- **Evidence (F).** `Texts.cs:581` "Measuring failed: {reason}. Press Refresh to try again." is used for a failed
  PDF save (`ReportPage.xaml.cs:62`), a failed list save (`CleanupPage.xaml.cs:860`), a failed cleaning run (`:953`),
  listing (`:379`, `:592`), Windows status (`StatusPage.xaml.cs:66`, `:131`); only Running apps has a Refresh button.
  `{reason}` is the raw exception text. `MainWindow.xaml.cs:242`: a failed download shows "Could not check for
  updates: …" with a button labelled "Check for updates" that actually retries the download (`OnBannerYes`).
- **Effect.** The user is told to press a button that is not there; the message does not say what failed.
- **Recommendation (R).** One text per action ("The PDF could not be saved: … Choose another folder.", "The update
  could not be downloaded: … Try again."), each ending with what to do.

### F-08 "Cetox changed nothing … your bug report" (Medium)
- **Evidence.** (F) `Texts.cs:582`, shown by the global handler `App.xaml.cs:63` for any error on the window's
  thread. (I) That handler also catches errors raised after files were moved (for example while drawing the
  result), so "changed nothing" is not always true. (F) No screen names a place to send a bug report: no address or
  link in About, crash banner or this message (grep for links in `src/Cetox.App`: only the update source).
- **Recommendation (R).** "Something went wrong: … If Cetox was cleaning, Clean up → Show log says what was done."
  plus a "Copy details" button and, on About, one line saying where to send it (owner's choice, question 3).

### F-09 No help or short guide (Medium)
- **Evidence (F).** No help entry in the menu, no first-start explanation, no link to the website/releases;
  `Texts.cs:719` "Read about it on Cetox's GitHub page" without a link. "Holding area" is explained only inside the
  review step, yet the Clean up page opens with a "Holding area" card before anything else (screenshot
  `light-3-TabCleanup`). Roadmap 1.0 row lists "user guide".
- **Recommendation (R).** For 1.0: three sentences on the Overview at first start ("1 Look, 2 Review, 3 Choose how;
  nothing changes before step 3", dismissible), a one-line explanation under the "Holding area" heading, and
  "Website" / "Release notes" links on About (opened only on click).

### F-10 The report from the IT person's view (Medium)
- **Evidence (F).** `AppState.cs` `ReportInputNow` passes `Startup`, `Running`, `LastScan`, `Cleanup` only if those
  pages were opened in this session. `HealthReport.cs`: startup and running sections are then left out **without a
  word** (cleanup and space do say "not looked"/"No space scan yet"). The action log is in the PDF
  (`ReportOutline.cs`, "log" section) but not in the copied text. Neither has installed memory or memory in use,
  although the Overview shows both. Nothing identifies the PC (by design, P-002).
- **Effect.** IT gets a different report from each user and has to ask back; "heavy PC" without memory figures.
- **Recommendation (R).** A button "Collect everything" on Report (one click, reads startup, running apps and
  status; offers Look), or a line per missing part; same sections in text and PDF; add memory. See question 2.

### F-11 Update and restart (Medium)
- **Evidence.** (F) `MainWindow.xaml.cs` `OnBannerYes` hides the banner, then awaits `DownloadAndRestartAsync`; no
  text or bar while about 80 MB download (`ci-log.txt:1503`: 80,767,134 bytes). (F) `App.State.Busy` is checked only
  in `OnClosing` (`:265`), not before updating. (I) If the user presses "Update and restart" while a cleaning runs,
  the restart can end it mid-batch (the next start reconciles, `Texts.cs:1088`, but it is avoidable).
- **Recommendation (R).** Keep the banner with "Downloading… n%" and refuse with `CloseWhileWorking`-style words
  while `Busy > 0`. Cross-area: reliability reviewer.

### F-12 Standard account: password prompt before the note for IT (Medium)
- **Evidence (F).** `CleanupPage.xaml.cs` `ReviewAdmin`: ticking a "Needs admin" place and pressing Review shows
  `AdminListing` and Windows' prompt at once; the note for IT (`ShowAdminReport`) appears only after "No" (D-056).
  The tile is named "Needs IT (admin rights)", the chip "Needs admin", the group "Windows (needs administrator rights)".
- **Effect.** The colleague on a company laptop gets a credential prompt he cannot answer (and may have been told
  never to answer) to obtain a text that needs no rights.
- **Recommendation (R).** On the group heading, a button "Copy note for IT" that works without any prompt; keep
  Review for those who have a password. See question 1.

### F-13 Several words for one thing (Low)
- **Evidence (F), from `Texts.cs`.** Read again: "Look", "Look again", "Scan", "Refresh", "Check network".
  Programs: nav "Startup apps" / heading "Programs that start when you sign in"; nav "Running apps" / column
  "Program". Undo: "Restore", "Restore this batch", "Undo" (startup, settings, and the checklist's word for a batch).
  Deleting: "Delete permanently", "for good", "Remove now", "Clean", "removed". Rights: "admin rights",
  "administrator rights", "Needs admin", "Needs IT". Choosing: "tick" / "selected" / "Untick" / "Choose". Page
  headings differ from the menu (Overview → "This PC", Clean up → "What could be cleaned").
- **Recommendation (R).** A ten-line word list in `docs/` (one word per meaning) and one pass over `Texts.cs` before
  Arabic is written, so the translation starts from consistent terms.

### F-14 Two promises worded too broadly (Low)
- **Evidence (F).** `index.html:364` "A health score, red warnings or countdowns" vs `Light.xaml:58` Problem
  `#B42318` used for the Problem chip (`StatusPage.xaml.cs:108`, `OverviewPage.xaml.cs:140`). `Texts.cs:539` "sends
  nothing anywhere" on About, while the update check and the network check do contact GitHub and Microsoft (the
  website's privacy section says this correctly).
- **Recommendation (R).** Website: "scare warnings"; About: "sends nothing about you or your PC anywhere; it goes
  online only for the two things you allow (updates, internet check)".

### F-15 Windows status wording (Low)
- **Evidence.** (F) `StatusChecks.cs:157,177` every Windows 10 PC is a Problem with `Texts.cs:765` "It gets no
  security fixes; upgrade it." (I) Not true with paid/enrolled extended updates, and not the user's call on a company
  laptop; the website invites Windows 10 users. (F) `Texts.cs:732` "Cetox could not read this without admin rights
  or on this PC." is hard to parse. (F) "ask IT" appears on home PCs too (TPM, Secure Boot).
- **Recommendation (R).** "… unless this PC has extended security updates; plan the upgrade (company PC: IT
  decides)."; "Cetox could not read this (it may need administrator rights)."; "ask IT or whoever looks after this PC".

### F-16 Report and PDF details (Low)
- **Evidence (F).** `ReportOutline.cs` startup lines: `s.Enabled ? CheckState.Attention : CheckState.Fine`, so
  every app that is On carries the warning mark; running apps line contains the literal `" · CPU "` (the app says
  "processor"; also a word outside the text file). `ReportPage.xaml.cs:44` and `CleanupPage.xaml.cs:850`: dialog
  filters `"PDF|*.pdf"`, `"Text|*.txt"` are literals. `Texts.cs:663` "%USERPROFILE%" is jargon for the sender.
- **Recommendation (R).** Neutral mark for On; move the three words into `Texts.cs`; "your user folder is replaced
  by a placeholder".

### F-17 "Done" page (Low)
- **Evidence (F).** Screenshot `light-12-Result`: heading "Done", a large list box holding one line (the skipped
  file), the result sentences small underneath. Buttons "Show which", "Restore this batch", "Back"; the owner's
  checklist calls the same button "Undo" (`docs/TESTING.md`, step 6).
- **Recommendation (R).** Result sentences at the top in body size (freed space first), the list collapsed until
  "Show which"; name the button "Undo (restore these files)".

### F-18 Outdated public docs and one loose claim (Low)
- **Evidence (F).** `docs/TESTING.md:211-212` "keeps its one setting in … settings.json. It writes no logs."
  (there are now an action log, a diagnostic log, crash.log and space history). `Texts.cs:976,980` "paths … are
  hidden" while the copy shows shortened paths such as `%USERPROFILE%\Videos\…\(.jpg file)` (checklist step 7); the
  crash copy says "check the text before you send it", the diagnostic copy does not.
- **Recommendation (R).** Update the "Where things are" list (it is also what an uninstalling user needs: does the
  holding folder on D: stay?); "paths shortened, file names and your names hidden; check it before you send it".

Cross-area, one line each: UI reviewer — clipped texts at 1024 px ("What grew" box, Startup "Program" column,
Overview tiles "Windows Server…", "Host Process for…"). Reliability — F-11. Docs — README (F-04), TESTING (F-18).

## 4. What works well — keep it
- Every place states what removing it would cost ("If removed: …"), in one plain sentence; this is the product's
  best idea and it is done consistently (`CleanupPlaces`).
- The three ways with the recoverable one pre-selected, the reason when it is not ("This PC has no other fixed
  drive…"), "Remember my choice", and the button that repeats the action and size ("Move 567.0 KB to the holding
  area on D:").
- Honest results: "left alone" with the reason, measured free space, "Windows may have deleted up to N…".
- No score anywhere; "Worth a look" instead of alarm; "Cetox changed nothing" after a look.
- The first-run question is one sentence, says exactly what is contacted, and never blocks the window; updates show
  notes first and an older version needs its own, non-highlighted yes.
- Background work only by choice: the sign-in check is off by default and its note says it will appear in the
  startup list and how to remove it; the network check runs only on a button.
- Privacy on export is thought through: placeholders, "Hide file names", status lines that name the company keep
  only the state, the note for IT without paths of the user.
- Messages after "No" at Windows' prompt and for locked settings say what happened and that nothing changed.

## 5. Product questions for the owner
1. **Standard account and admin places (F-12).** (a) Recommended: add "Copy note for IT" directly on the group, no
   prompt; Review stays. (b) Keep as is (prompt first, note after No). (c) On standard accounts show only the note.
2. **PC identity in the report (F-10).** (a) Recommended: a tick box "Include the PC name" on Report, off by default
   (user's choice, P-001), so IT can match a ticket to a device. (b) Never include it (today).
3. **Where do users send problems (F-08, F-09)?** (a) Recommended for colleagues-first: one line on About, "Send the
   report or the diagnostic log to whoever gave you Cetox", plus a link to the releases page. (b) A link to the
   public issue page (needs your yes: public, and reports may contain details). (c) Nothing until a public release.
4. **Rows Cetox cannot clean yet (F-01).** (a) Recommended: for 1.0 add "Empty the Recycle Bin" and old downloads,
   and a reason plus the Windows way on the rest. (b) Words only: reason on each row, website corrected. (c) Hide
   rows that cannot be cleaned (loses the honest "what fills the PC" picture).

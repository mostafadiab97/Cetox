Model: Opus 5.6 (claude-opus-5-6)

# Usability, wording and product honesty: review of Cetox PC 0.11.0 (commit d44ab63)

I walked three people through the product: a non-technical friend with a nearly full C:, a colleague on a company laptop without administrator rights, and the IT person who receives the report. I read all of `Texts.cs`, the code of the Overview, Space, Clean up, Startup, Running, Windows settings, Status, Report and About pages, the main window, the updater, both report builders, the diagnostic log, `website/index.html`, README, SECURITY, TESTING, the start of the changelog, requirements, roadmap and decisions. I decoded the 45 screenshots and the PDF in the CI log and viewed the Light ones as contact sheets. **Not checked:** the running app (no Windows here), the installer and SmartScreen screens, a real standard account, a real update download, screen-reader output, and the Dark pictures. The CI pictures come from a 1024 x 720 window on Windows Server, so "Not known" status lines there say nothing about a normal PC.

Tags: **F** fact (code, picture or log), **I** inference, **R** recommendation.

## Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| F-01 | Overview says cleaning and turning off startup apps "come later"; both exist | High | S | F |
| F-02 | Error messages can say "Cetox changed nothing" or "Measuring failed" after files were removed | High | S | F, effect I |
| F-03 | Website and SECURITY.md make promises the app does not keep | High | S | F |
| F-04 | On a PC with one drive, cleaning frees no space and leads nowhere | Medium | M | F, effect I |
| F-05 | The low-space card leads to Space, which has no way on to Clean up | Medium | S | F |
| F-06 | Overview keeps old figures and "Cetox changed nothing" after a cleaning | Medium | S | F |
| F-07 | Report says "Nothing flagged" when Windows status was never read | Medium | S | F |
| F-08 | Update: no sign of the download, a wrong button after a failure, no check for running work | Medium | M | F, effect I |
| F-09 | Administrator review shows an empty choice and a false reason | Medium | S | F |
| F-10 | Turning off a startup app for everyone says "then deleting" | Medium | S | F |
| F-11 | Many places have no tick box and do not say why | Medium | M | F |
| F-12 | "Remove them" on expired batches deletes for good without saying so | Medium | S | F |
| F-13 | No way to tick all Safe places at once | Medium | S | F |
| F-14 | Home users are told to "ask IT" | Medium | S | F |
| F-15 | Diagnostic log: clipboard only, up to 5 MB, and nowhere to send it | Medium | S | F |
| F-16 | The report lacks basics IT asks for first; the PDF adds the action log unannounced | Medium | M | F |
| F-17 | PDF shows severity by a coloured dot only, and marks every enabled startup app amber | Medium | S | F |
| F-18 | README describes version 0.0.1 and has no download link | Medium | S | F |
| F-19 | Startup apps gives no help in deciding what to turn off | Medium | M | F |
| F-20 | "Press Stop" is shown when there is no Stop button; restores can be long | Medium | M | F |
| F-21 | Uninstalling says nothing about files still in the holding area | Medium | M | F code, effect I |
| F-22 | "Keep this one" can sit outside the visible list | Low | S | F picture, cause I |
| F-23 | "What grew" text is cut off | Low | S | F |
| F-24 | Settings are hidden on About, with a note under the wrong setting | Low | S | F |
| F-25 | The most useful card can be dropped from "Worth a look" | Low | S | F |
| F-26 | Several words for one action, and small wording errors | Low | S | F |

## Details

### High

**F-01. Outdated "comes later" texts on the first page**
- **Evidence (F):** `Texts.cs:923` "Removing them comes in a later version."; `Texts.cs:555` "turning them off comes later." `Findings.cs:43` and `:61` put them on Overview cards. Cleaning shipped in 0.5 and the startup switch in 0.9.
- **When:** after a look that finds 1 GB or more of Safe files, or with 6 or more enabled startup apps.
- **Effect (I):** the user is told the two main actions do not exist and may stop there.
- **R:** "Caches and temporary files that rebuild by themselves. Review the list, then choose how to remove them." and "Each one adds a little to the sign-in time. You can turn off the ones you do not need." Add a test that fails on "later version" and "comes later" in `Texts.cs`.

**F-02. Error messages that can be untrue after a deletion**
- **Evidence (F):** the app-wide handler shows `Texts.cs:582`: "Something went wrong: … Cetox changed nothing." Restore and "Remove for good" have no `catch` (`CleanupPage.xaml.cs:1160`, `:1202`, `:1220`, `:1242`), so an unexpected error in them reaches that handler.
- **Evidence (F):** an error during a cleaning is shown with `MeasureFailed` (`:953`): "Measuring failed: … Press Refresh to try again." (`Texts.cs:581`), under the heading "Done". Clean up has no Refresh button. The same text is used for a failed PDF (`ReportPage.xaml.cs:62`), a failed list save (`:860`) and a failed settings page (`:671`).
- **Effect (I):** rare, but the message can deny a deletion that partly happened, at the moment trust matters most.
- **R:** never claim "changed nothing" in a general handler. Say: "Something went wrong: … If Cetox was working on files, open Clean up → Show log to see what was done." Give cleaning, restoring, saving and opening their own messages, and use a heading other than "Done".

**F-03. Public promises that are not true**

| Promise | What the app does (F) |
| --- | --- |
| "Delete permanently: never pre-selected" (`index.html:330`, again at `:432`) | For Windows' own files and old drivers it is pre-selected and the only way (`CleanupPage.xaml.cs:573`, `:613`; picture `light-14-AdminReview`) |
| "The holding area keeps everything" (`:432`) | Administrator batches never go there (`:565`, `:610`) |
| Windows' prompt "asks once for each batch you approve" (`:434`); SECURITY.md also says "once per batch" | Windows' own files need two prompts: one to list (`:538`), one to delete (`:997`) |
| "Your files: … old downloads. Listed one by one; you choose each file" (`:319`) | Old downloads have no tick box: `YourFilesPlanner.Handles` (`YourFilesPlanner.cs:20`) leaves them out |
| "Check first … Read the line, then decide" (`:318`) | Of the Check first places, only AppData leftovers can be ticked (`Planning.cs:33`) |

- The page also states: "What's listed on this page is in the version you download today" (`:380`).
- **R:** correct the five sentences before sharing. For example: "Your own files are never pre-selected for permanent deletion. Windows' own files can only be deleted for good, and Cetox says so first." Add "compare the website with the app" to the release steps.

### Medium

**F-04. One drive: cleaning frees nothing**
- **Evidence (F):** without a second fixed drive the Recycle Bin is pre-selected (`Planning.cs:72`). The result then says "In the Recycle Bin: … To undo, open the Recycle Bin" plus the measured change in free space (`Texts.cs:1037`, `:1050`). It does not repeat that the space comes free only when the bin is emptied. Cetox has no button to open or empty the bin, and its own Recycle Bin row has no tick box or button (picture `light-16`).
- **Effect (I):** a one-drive laptop is probably the most common PC among colleagues. The friend with a full C: does everything right and gains about nothing.
- **R:** in the result, say "C: gets this space back when you empty the Recycle Bin" with an **Open Recycle Bin** button, and put the same button on the Recycle Bin row. See question 1.

**F-05. No path from "C: is full" to cleaning**
- **Evidence (F):** the low-space card targets Space (`Findings.cs:55-57`). The Space page offers only "Open folder". The "could be cleaned safely" card needs a finished look (`Findings.cs:41`), and nothing on Overview suggests one.
- **R:** give the low-space card a second button, "See what can be cleaned", which opens Clean up and starts the look. Add the same link on Space after a scan.

**F-06. Overview is out of date after Cetox acts**
- **Evidence (F):** drives, the startup count and the "Looked at … Cetox changed nothing" line are set only in `ShowQuickFacts`, called at creation and by "Look again". After a cleaning, `HoldingChanged` redraws the cards from the old drive list (`_drives`).
- **Effect (I):** after a successful cleaning the first page still says C: is nearly full and that nothing was changed.
- **R:** read drives and startup again after every action and when the page is opened. Drop "Cetox changed nothing" or tie it to the action log.

**F-07. False all-clear in the report**
- **Evidence (F):** with no status reading, both builders still print "Nothing flagged by the checks that ran" (`HealthReport.cs:47`, `ReportOutline.cs:216`). The CI PDF has a green dot next to it on page 1, while page 2 says "Windows status was not checked in this session". The text report leaves the status section out without a word (`HealthReport.cs:96`).
- **Evidence (F):** the report uses a fixed 10 % level (`HealthReport.cs:30`), so a drive Overview flags at the user's own level is not in the summary.
- **When:** Report opened before the first status reading is done, or when that reading failed. The page refreshes only when it is opened.
- **R:** wait for the reading, or make the first summary line "Windows status not checked yet" in grey. Use the user's warning level.

**F-08. Updating gives no feedback**
- **Evidence (F):** "Update and restart" hides the banner and then downloads (`MainWindow.xaml.cs:232-239`). No progress is requested or shown (`Updater.cs:82`). The website gives the installer as about 80 MB.
- **Evidence (F):** after a failure the text is "Could not check for updates" and the button reads "Check for updates", but it runs the download again (`:239-242`).
- **Evidence (F):** neither `OnBannerYes` nor `UpdateFlow.InstallAsync` looks at `App.State.Busy`. **I:** the restart can arrive during a cleaning started meanwhile, bypassing the "Cetox is working on files" guard.
- **R:** keep the banner with "Downloading… 40 %"; use a separate message and "Try again" for a failed download; wait for running work before the restart. The last point also concerns the reliability reviewer.

**F-09. Broken choices in the administrator review**
- **Evidence (F):** picture `light-14-AdminReview` shows a radio button with no text, and "Holding area: no other fixed drive has room for this batch" for a 6.1 KB batch on a PC whose D: has 146.6 GB free. `ReviewAdmin` never sets the Recycle Bin text and reuses the "no room" text.
- **R:** hide the choices when there is only one way, and keep the one-sentence reason.

**F-10. "Then deleting" while changing a startup app**
- **Evidence (F):** `StartupPage.xaml.cs:115` shows `AdminWaiting`: "Waiting for Windows' prompt, then deleting." (`Texts.cs:1005`). Nothing is deleted there.
- **Evidence (F):** if the user says No, the first line is "Turned off at startup: 0. They no longer start…" (`:134`), before the real reason.
- **R:** a separate text, "Waiting for Windows' prompt…", and leave out the first line when nothing changed.

**F-11. Rows without a tick box or a reason**
- **Evidence (F):** Recycle Bin, old downloads, OneDrive files, Spotify, classic Teams, developer caches, the embedded tool caches and the hibernation file have no tick box, and no text says Cetox only shows them. The intro says "Places marked Safe can be removed" (`Texts.cs:925`), although Your files and administrator places can now be ticked too.
- **Effect (I):** the user looks for the missing box, or thinks the app is broken.
- **R:** one line on each such row ("Cetox only shows this. To free it: …") with a button where Windows has a page. Update the intro.

**F-12. Expired batches: permanent, but not said**
- **Evidence (F):** the card reads "1 batch in the holding area is older than 7 days (…)." with the button "Remove them" (`Texts.cs:1076-1077`). One click deletes for good (`CleanupPage.xaml.cs:1195-1207`). The button for a single batch does ask "for good?".
- **R:** the one click is the owner's decision (Q36 A), so keep it, but name the result: "Delete 2.6 GB for good", with "Restore is no longer possible afterwards".

**F-13. Ticking Safe places one by one**
- **Evidence (F):** the catalogue has 10 Safe places (`CleanupCatalog.cs:76-95`), and the page has no "tick all". The main task takes up to 10 ticks across several screens.
- **R:** a "Tick all Safe places" button next to the Safe total. Review still lists every file, so no safety step is lost.

**F-14. "Ask IT" for people who have no IT**
- **Evidence (F):** about 13 texts send the user to IT (for example `Texts.cs:748`, `:751`, `:778`, `:819-826`, `:875`, `:1006`), also on a PC Cetox itself describes as "home or workgroup PC" (`:790`). The same group is called "Needs IT (admin rights)", "Needs admin" and "needs administrator rights".
- **R:** on a PC not joined to a company, say "someone who helps you with your PC". Use "Needs an administrator" everywhere.

**F-15. The diagnostic log is hard to send**
- **Evidence (F):** the only way out is the clipboard (`AboutPage.xaml.cs:66`), and the log may hold 5 MB (`DiagnosticLog.cs:38`). The app names no address for problems, although one message says "copy this message into your bug report" (`Texts.cs:582`).
- **Evidence (F):** the note promises "paths … are hidden", but Windows and Program Files paths stay whole (`DiagnosticLog.cs:194`), and names shorter than 3 characters are not replaced (`:165`). The second point is for the security reviewer.
- **R:** add "Save as file…", say "your folders and file names" instead of "paths", and add a "Report a problem" link.

**F-16. The report from the IT person's side**
- **Evidence (F):** neither format gives installed memory, processor or PC model; `ReportInput` has no field for them. Memory is on Overview only.
- **Evidence (F):** space, cleaning and status depend on what was opened before, and the page does not tell the user what to run first.
- **Evidence (F):** the PDF includes the action log (`AppState.WritePdfReport`), which the text on screen does not show. Nothing on the page says so.
- **R:** add memory, processor and model. Show a short "In this report" list with a button for each missing part. Say that the PDF adds the log, or make it a tick box.

**F-17. PDF colours**
- **Evidence (F):** a state is drawn only as a coloured "●" (`PdfReport.cs:159-163`). Status lines also carry the word, but drive lines, the summary's low-space line and the cleaning lines do not. This breaks D-031 (always an icon and a word) and is lost in a black-and-white print.
- **Evidence (F):** every enabled startup app gets the "worth a look" colour (`ReportOutline.cs:282`), Windows Security's own entry included.
- **R:** print the word beside the dot, and give startup entries no state.

**F-18. README**
- **Evidence (F):** "Status: version 0.0.1, a smoke test." There is no link to the website or the download. It is the first page anyone sees at the repository link.
- **R:** what it is, one picture, the download link, the "not code-signed yet" note and how to report a problem. No version number, as on the website.

**F-19. Startup apps without guidance**
- **Evidence (F):** the page shows name, state, publisher, scope and path. FR-03 asks for "what each is and its impact"; neither is there. Windows Security's entry can be ticked like any other. In the pictures the program column is cut to a few letters.
- **R:** start with one honest sentence ("Safe to turn off: chat, music and game launchers. Leave on: security, touchpad, sound") and a note on known security entries.

**F-20. "Press Stop" without a Stop button**
- **Evidence (F):** closing the window during any file work says "Press Stop, wait for the result" (`Texts.cs:1060`). Restores and removals in the holding area have no Stop button, and the administrator step hides it (`CleanupPage.xaml.cs:980`).
- **Evidence (F):** the CI log measured 353.8 s to restore 20,000 files, against 27.1 s to hold them. **I:** a batch like the website's example (13,330 files) could take minutes.
- **R:** add Stop to restore and remove, or change the message to "wait until it is finished". The speed is for the performance reviewer.

**F-21. Uninstall and held files**
- **Evidence (F):** the uninstall step only removes the sign-in check (`Program.cs:22`). The website, TESTING.md and the app do not mention what happens to the holding area.
- **Effect (I):** files stay on the other drive, take space there, and can no longer be restored with a click.
- **R:** put a short text file in the holding folder that explains it, add a website question, and show a hint on Clean up while batches are held.

### Low

- **F-22. "Keep this one" out of sight.** In `light-13-YourFiles` the duplicate that can be ticked shows no "Keep this one" button, though the code makes it visible for that row; the list needs sideways scrolling (F). The long test path makes it worse than on a normal PC (I). R: shorten paths in the middle and keep the button in view.
- **F-23. Cut text.** In `light-2-TabSpace`, "First scan of this folder. Scan it again another day" ends at the card's edge, because the box does not wrap (`SpacePage.xaml:76`) (F). R: wrap it.
- **F-24. Settings on About.** The warning level, sign-in check and holding time sit on About, and the holding time is under "Space warnings" (F). The sign-in note is placed below the holding-time row (`AboutPage.xaml:43-49`), so it reads as an explanation of that setting (F). It says Cetox opens "when a drive is below your level", but only the Windows drive counts (`App.xaml.cs:113-115`) (F). R: a "Settings" page, the note under its tick box, and "when C: is below".
- **F-25. Three cards at most.** Only three cards are shown, ordered by level (`Findings.cs:62`), and low-space cards are added after expired batches, falling free space and Windows status (F). With several warnings, "could be cleaned safely" disappears, and even low C: can (I). R: put the Windows drive's low space first, and show the cleaning card whenever C: is low.
- **F-26. Words (all F).**
  - "Look", "Look again", "Scan" and "Refresh" all mean "read again".
  - "See Holding area below" (`Texts.cs:1058`): it has been at the top since 0.5.1.
  - "1 files" is possible in the result, restore and log lines (`:1036-1038`, `:1065`, `:1074`, `:1087`).
  - The administrator total adds unreadable places as 0, so it can show "0 bytes" while a row says the size is not readable (`CleanupPage.xaml.cs:250`).
  - The log shows "120 ✓ · 1 —" instead of words (`:1293`).
  - TESTING.md says Cetox "writes no logs" and keeps "one setting". It now keeps an action log, a diagnostic log, a crash log and a space history.

## What works well: keep it

- Review lists every file, and the action button names size and destination ("Move 567.0 KB to the holding area on D:").
- "If removed: …" on every place is plain, short and honest about the cost.
- Results give the measured free space and list what was left alone, with the reason.
- The user's own files are never ticked, and one copy of each duplicate always stays.
- The first-start question is one clear sentence with Yes and No, and nothing is downloaded before a click.
- There is no health score, no countdown and no upsell. Windows status uses calm words ("Worth a look").
- Saying No at Windows' prompt gives "Nothing was changed" and a ready note for IT.
- The website explains the SmartScreen warning openly and lists what is missing.

## Most useful order for 1.0

1. The text fixes: F-01, F-02, F-03, F-10, F-12, F-18. All small.
2. The full-C: path: F-05, F-13, F-04, F-06.
3. What IT receives: F-07, F-16, F-17, F-15.
4. The update (F-08) and the administrator review (F-09).

## Questions for the owner

1. **PC with one drive: how should the space come free?**
   - A (recommended): keep the Recycle Bin pre-selected, say clearly that the space comes free when it is emptied, and add "Open Recycle Bin". Small, and nothing new is deleted by Cetox.
   - B: Cetox empties the bin itself after its own question. Medium, and it also deletes things the user put there earlier.
   - C: for Safe places only, suggest permanent deletion. Small, but it changes D-044.
2. **Old downloads: tick box or only shown?**
   - A (recommended): tick each file in Review, like big old files. Medium, and it makes the website sentence true.
   - B: only show them, and correct the website. Small.
3. **Should the report be able to name the PC?**
   - A (recommended): a tick box "Include this PC's name", off at first, so IT can match a report to a machine. Small.
   - B: never, as now.
4. **Planned but not in the app: the "explain this error code" box (FR-21) and hardware advice (FR-07).**
   - A (recommended): move both after 1.0 and say so in the roadmap.
   - B: build them before 1.0. Medium to large.

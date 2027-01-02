# dev — inbox (written by the Project Lead)

Newest at the top. Do the unticked entries from the oldest; tick them in your `status.md`.

## 2027-01-02, 12:00 UTC — the second blind test is finished: the last points, then hand over

23 runs: no file lost or damaged; 15 of the 19 old faults gone, one was the tester's own mistake. Nothing serious beyond 171-173. Item 170 is free: after 175-179 finish the
checklist, the user notes and the review, and hand over 0.17.1. Each point was compared with the code of `55f3cb6`. Test first where a test can show it.

- [ ] **175. NEV-06 (code):** the Overview always says "Looked at … · Cetox changed nothing" (`LookedAt`), also right under the notice that a restore or a cleaning was broken off.
  Say only what the look itself did, e.g. "Looked at 08:47".
- [ ] **176. WAY-05 (code):** the ways are judged at every tick, but with the free space read when the review opened (`_drives`). Room that appears or goes while the review stands open
  is not noticed. Read it again without slowing down a tick (beside the window's thread, or when the window comes to the front and at the button).
- [ ] **177. HLD-12, speed and memory:** run 53284894599 held 300,000 files in 357 s and needed 3,160 s to restore them, about nine times as long; "the C: is slow" is a guess so far. Give the parts
  (`PartTimes`: open, copy, flush, read back, rename, log) for both directions and name the cause. Make it faster only where no safety step is lost: HLD-01, HLD-02 and NEV-09 stay as strict. If it stays
  slow, the user must see before and during a restore that it can take long. The same run peaked at 1.7 GB of memory while holding and 3.7 GB while restoring: say how much of that
  is Cetox and how much the test, and lower Cetox's part if it is large.
- [ ] **178. APP-02 (words):** "Start again" starts the bare program, without the options it had. No sentence says so yet. Add one short line beside the button, e.g. "Starts the program fresh,
  without the document or profile it had open". Cetox does not read other programs' options.
- [ ] **179. WND-05 (colour):** the switched-off "Review…" measures about 4.2 : 1 in light and 3.9 : 1 in dark on the tester's pictures. Measure it; bring it to 4.5 : 1 if that is true.
- **No change needed:** the unreadable folder is counted, not named (LOK-05 says so on your branch); a folder written as "(.org file)" in the diagnostic log hides more, not less.

## 2027-01-02, 11:00 UTC — first faults of the second blind test (the report is not finished; more may follow)

Good news: more than half of the minutes are used, no file lost or damaged against the user's approval, update and going back work, no connection of Cetox's own. All three below were
found in the code too. A test from the requirement first, seen failing, then the fix.

- [ ] **171. DUP-08 (code): folders with passwords, mail or saved games are offered as leftovers.** `UserDataKinds` looks only at the ending of a file. Not noticed: `Login Data` (Chrome's and Edge's
  passwords), `logins.json` alone, `.mbox`, Thunderbird's mail files without an ending (beside `.msf`), saved games with other endings (`savegame\save01.dat`, `SaveGames\auto.save`).
  Judge by file names and folder names too; when in doubt, the folder is not offered. Go through the known programs for browsers, password safes, mail, notes and games once, not
  only these examples. The same for leftovers in Program Files, where no such check exists at all.
- [ ] **172. SPC-03 (code): "What grew" says too little.** Folders under 50 MB are not kept in the earlier scan (`SnapshotMin`), and a folder that is missing there is counted as if it had been 50 MB: a new folder
  of 300 MB is shown as +250 MB, one that grew from 30 to 130 MB is not named. Say the true number, or say plainly that it is "at least".
- [ ] **173. NEV-02, answered by the owner (Q79 A, D-090): warn, the user decides.** Two equal files that are both ticked under "Old downloads" (or "Big old files") go both, also permanently, while the review says "For duplicates, one
  copy always stays." `RemovesAKeptCopy` knows only files planned as duplicates.
  Wanted: when every ticked copy of the same content would go, a warning card with an icon (WND-06) names the files and says that no copy of them stays that Cetox knows of;
  the button stays on, in all three ways. Same size first, then the content; it must not slow down a tick, and a file that cannot be compared is not called identical. The
  sentence on the review promises the kept copy only for the place "Duplicate files". That place stays as strict as today, also when both places are ticked.
  New wording of NEV-02 on `v0.17.1`: "The last copy of a duplicate goes, unless the user ticked every copy himself in a list of single files and was warned".
- [ ] **174. Small, seen by the tester:** the leftovers' line "If removed: Check first: a program may still use it" names no cost (CHK-02). · After a very early hard end the notice "The list of the cleaning …
  could not be saved then and is right now" is hard to understand. · "No other fixed drive has 0 bytes free and a reserve left" with nothing ticked. · Space gives "could not be read" as the
  reason for names ending with a dot or a space; Clean up has the right words. · Startup apps counts an entry that was gone meanwhile as turned off.

## 2027-01-02, noon — owner's test of 0.17.0: steps 1-5, 9 and 10 passed; into 0.17.1

Step 8 was skipped (no administrator). Put the new entries into `requirements.md` on `v0.17.1`, **not on `main` yet**: the blind tester is reading that file.

- [ ] **166. A place with more than 100,000 small files cannot be held (step 6), new entry HLD-12.** "Embedded tool caches" alone was refused after the button: "too many for one holding
  batch". Nothing was lost, but one place alone must work, and the user cannot make it smaller. Cause (read in the code): the list of a batch may be 64 MB, and every file
  is written with two full paths, the second one can be worked out from the first. Wanted: **hold, show and restore at least 300,000 files with long paths in one go.** How is
  yours to decide (a shorter list, a higher limit, several batches shown as one); lists of older versions stay readable, going back to 0.17.0 must not lose sight of
  a batch without a word, and HLD-01, HLD-02 and HLD-09 stay as strict as they are. Speed test on the build machine with that many files: look, review, hold, Stop, restore.
- [ ] **167. The holding area was offered and pre-selected although it could never work (WAY-01, WAY-05).** If a limit stays, it is judged in the review, at every tick: the way is off, with the reason in
  plain words, and another safe way is pre-selected. Never first after the button.
- [ ] **168. What is lost there (CHK-02).** That place holds the firmware packages themselves, with example projects that people open and change on the spot. Say so before the tick: own changes
  inside these packages go too. The same look at the words of the other "Check first" places: can a person's own work lie in them?
- [ ] **169. Step 7 was my and your mistake in the checklist, not a fault.** Cetox refused to close while it worked, as it should (ACT-06). "End task" on the first page of Task Manager probably asks the
  window to close, like its X. The step must say: Task Manager → **Details** → `Cetox.exe` → **End task**. Repeat it in the checklist of 0.17.1, with a place that takes long
  enough. Check on the build machine what the first page really does, if that is possible; if not, say so.
- [ ] **170. Order:** 164-169 on `v0.17.1` from `main`. The faults of the second blind test follow here; no hand-over before they are in.

## 2027-01-02 — 0.17.0 is published (D-089)

- [ ] **164. 0.17.0 checked, merged and published.** Good work. Your choice about a OneDrive folder inside Downloads is right: no looser deletion rule. Counting closed
  folders instead of naming them is fine; LOK-05 says "named", so make the entry say "counted". Nothing more goes to `v0.17`; the next fixes go to `v0.17.1` from
  `main`, when faults arrive here.
- [ ] **165. Small, for 0.17.1:** the result line ends with two full stops ("to the holding area on drive D:..", picture `light-12-Result`). Also take the last picture of
  the administrator review before the test selects "Delete permanently", so that the picture shows what a user sees first.

## 2027-01-01, 22:45 — result of the blind test of 0.16.0: 19 faults, into 0.17.0 before CHK

Good news first: more than 5,000 files held and restored, three hard ends in a hold, a full drive, a drive taken away: nothing lost, nothing outside the list,
no connection of Cetox's own. The full report lies in the private repository; what you need stands here. "Code" = the Project Lead found the place in
`v0.17`; "seen" = only seen by the tester. For each: a test from the requirement first, seen failing, then the fix.

**Serious**
- [ ] **151. NEV-07, REP-04 (code): folder names in the copied diagnostic log.** `DiagnosticMask.MaskPath` keeps two levels below `AppData\Local` as "program
  names"; below `Temp` these are free names: `…\Temp\Letter to Anna Muster\(.tmp file)`. Nothing below a Temp folder may show. Check the other places
  where a free name can stand at that depth, `ProgramData` and `Windows\Temp` too, and the report (REP-03) with the same rule.
- [ ] **152. NEV-06, ACT-06 (code): a broken-off restore is called a cleaning.** `HoldingStore` reports unfinished batches, restores and removals in one list,
  and `Reconciled` always says "stopped during a cleaning … removed". Say which of the three it was and how many files are still held. And say it in the first
  window after the start, not only on Clean up.
- [ ] **153. LOK-05, ACT-03 (code): an unreadable sub-folder of a temporary folder is passed over in silence.** `TempRules.InUse` uses `IgnoreInaccessible`. It counts as
  "could not be read", named in words beside "left alone", and in the result.
- [ ] **154. LOK-08 (seen): after a hard end in a hold and a restore, the files are not offered again** ("8 folders left alone"); after Stop and a restore they are. Likely: the
  folder dates are not put back, because the broken-off hold never noted the date it left behind (`PutDatesBack`).
- [ ] **155. NEV-06, FR-03 (code): "program file not found" for a shortcut whose path has a space.** `StartupProbe` hands the path of the `.lnk` to
  `StartupCommand.ExecutablePath`, which cuts at the first space. Resolve the shortcut, or say "not known".

**Everybody meets these**
- [ ] **156. ACT-09 (seen 11 times): the first "Show log" after a start does nothing** while a batch is held and neither Look nor Files was pressed. Also by keyboard.
- [ ] **157. REV-06 (seen 3 times): the first Esc on the review does nothing** when Review was pressed with the mouse: nothing has the focus then.
- [ ] **158. ACT-08, DUP-05 (code): "This should not happen: please send the report"** for ordinary things. `SkippedGuard` covers both a real refusal and a kept copy
  that is gone or changed: give the second its own plain words. A file whose name ends with a dot or a space: leave it out of the list with a reason.
- [ ] **159. WAY-07 (code): with the company's rule on, the text says "no room".** There is no text for the rule; add one.

**Small**
- [ ] **160.** REV-01: "Save list as text" and the PDF open in Cetox's program folder; start in Documents. · NFR-06: the four cards of Windows settings are read as
  `Cetox.App.Pages.WindowsPage+Card`; the log text is named "Show log", the result text "Done". · NEV-06: after a cleaning, Back shows "Nothing was changed."
  from the look. · ACT-09: the log says "Windows refused 3 (changed since the review…)" for held copies that Cetox refused; name the right one and all three reasons. ·
  A damaged `settings.json` is replaced without a word: one line. · STA-03: a device without a name shows "?": say "a device without a name" and its kind. ·
  WIN-01: Undo leaves the Tips value where none was: remove it again. · APP-02: after "Start again" say that the document is not opened again. ·
  The result is headed "Done" also after Stop or when nothing was moved. · WND-07: "Save list as text" is last in the Tab order. · COD-01: "0" and "99999" are numbers:
  "does not know this code". · DUP-10: "10 MB or more" beside "folders of 1 MB or more" in one clear sentence. · WND-05: words on switched-off buttons, at least 3 : 1.

**Requirements made clear (put them into `requirements.md`)**
- [ ] **161.** LOK-05 also means a folder inside a place. · ACT-06: in the first window. · DUP-05: only the files whose own kept copy is gone stay; the rest goes on. · REV-03: judged by size
  and date; the same size and date with other content is not noticed; say so in `docs/SECURITY.md`. · ACT-08: names Windows itself cannot handle are left out with a
  reason. · UPD-01: "downloads no update"; the check fetches one small file. · HLD-04: for leftovers 30 days, whatever is chosen on About. · DUP-08/FR-15: write
  in one sentence what makes a folder a leftover. · REP-06: name the two ways.
- [ ] **162. Answered by the owner (Q78 A, D-088): nothing is selected.** In the review of "Needs admin" places "Delete permanently" is already selected, against WAY-03.
  Wanted: it is offered with its reason, the user selects it, and the button stays off until then, with a line that says what to choose. `CleanupPage.Admin.cs` selects it
  in two places (Windows' own files and the review where Windows' own call is the only way); both change. Also after Back and a new review. Test first; WAY-03 on `main` is updated.
- [ ] **163. Order:** 151-162, then CHK (D-086 is fulfilled), then helper review part 2, checklist, hand-over. SPC-03 by readings and item 150 as you built them are fine.
  Untested so far and worth a test of ours: WAY-05, LOK-09, WIN-03, DUP-03 "otherwise the oldest", and that a leftover is offered at all (the tester never got one).

## 2026-12-31, 21:15 — 0.16.0 passed all ten steps

- [ ] **146. Startup apps does not follow Task Manager (step 10).** The box on About does (SPC-06), the list on Startup apps still showed the old
  state. Read it again when the page or the window comes to the front, without losing the selection. New entry APP-05 beside your
  APP-04, test first. For 0.17.0.
- [ ] **147. ACT-10 is met on his PC:** holding 11 files 0.57 s in all, log 26 ms for 2 lines (before: 9.4 s); restore 0.14 s, log 34 ms. Update check
  1.0 and 1.3 s; offline it says so at once. Thank you, that was the right cause.
- [ ] **148. Your question: CHK after the blind test (D-086).** It runs on 0.16.0 next. Do item 146 and the open review points until then; faults
  arrive here.
- [ ] **149. Confirmed:** tasks of Windows itself are not listed and never switched. One line on the page says so. WND-11, WND-12 and APP-04 are fine.
- [ ] **150. Narrow window, small polish:** in his picture the cards "Ticked" and "Holding area" have different heights and take a third of the
  window. Same height, and as low as their content allows.

## 2026-12-31, 19:30 — 0.16.0 is out; first note of the owner

- [ ] **145. A blinking text cursor in "Looked at 19:25. Nothing was changed." (WND-10), for 0.17.0.** The style `SelectableText` sets
  `IsReadOnlyCaretVisible` to true, so a click or Tab puts a cursor into text that cannot be typed into. Take the cursor away in every
  read-only text (check `DetailText` and `ReportBox` too). The text stays selectable and copyable; keyboard users see the focus ring
  instead, and a screen reader still reads it. Screen test.

## 2026-12-31, 18:35 — 0.16.0 read; 0.17.0 next

- [ ] **141. 0.16.0 checked** (merge, notes, checklist, pictures): good work, the layout is as approved, your three choices are fine. Do not push
  to `v0.16` any more. **From the next version on:** also when the owner says yes in your chat, the Project Lead merges and records the
  decision, so that one place checks and nothing is merged twice.
- [ ] **142. The secret is set and read:** your own run 52994660248 says "4 private words". Only runs outside GitHub go without it.
- [ ] **143. 0.17.0 in a fresh Claude Code session with the repository chosen first,** on `v0.17` from `main`, by `docs/design/roadmap.md`: CHK, MAP,
  APP-03 and group 8 (D-16 dropped). Requirements first (D-079). HWA-02 gets its missing test. Faults of the owner's 0.16.0 test and
  of the blind test come here as they arrive; start with the parts they are least likely to touch (MAP, APP-03).
- [ ] **144. Words, small:** "If removed: Nothing: programs make new ones" reads oddly with two colons; the button "1 more" does not say more of what
  ("1 more batch").

## 2026-12-31, 17:20 — owner's answers to items 130-135 (they win over the text below)

- [ ] **138. Step 10 passed** with the right box, so all ten steps of 0.15.0 passed. Item 135 stays as it is: entry name, box follows
  Task Manager, the two boxes easier to tell apart.
- [ ] **139. Space (SPC-07), completes item 134:** the button carries the folder's name ("Open Videos"), shortened with "…" when long, the full
  path as a hint; off while nothing is selected, then with the text "Open folder".
- [ ] **140. The layout of item 130 is approved. The review keeps a screen of its own (REV-09),** as today, with Back. The picture shows its
  rows below Clean up only to save a second picture; they are not part of that page.

## 2026-12-31, 17:30 — owner's 0.15.0 test: nine steps passed, step 10 to be repeated; into 0.16.0 before the hand-over

Merge `main` first (D-084 and new requirements). Tests from the requirements first, as before.

- [ ] **130. New layout of Clean up (D-084, LOK-12 to LOK-15, HLD-11).** Picture: `docs/sessions/dev/pictures/cleanup-layout-0.16.png`; sizes
  and spaces from the theme, not from the picture. Left: title with Look, Stop, Tick all Safe places; four cards as tabs (size,
  number of ticks); only the chosen category below. Right: "Ticked" (each place with ✕, sum, Review) and "Holding area" (newest
  batch, how many more, Restore, Files, Show log; expired batches and unreachable drives stay visible). Nothing lost: the old
  explanation goes into the page's help; tab, arrow keys and screen reader work (tab list); after a look the first category that
  holds something is open; Show files and the log open in the main part. A category without tick boxes says "look only", not "0
  ticked". In a narrow window (820) the panel goes below the tabs as one slim row, or tell me what works better.
- [ ] **131. Cut-off line:** "Left alone and not counted: 55 folders…" ends in the middle of a word and the path below touches it.
- [ ] **132. The log costs seconds (ACT-10).** From his log: 1 file held, 9.9 s in all, of which **log 9.4 s for 2 lines**; restore of 1 file 4.7 s,
  log 4.6 s; 10 files the same. So about 4.7 s for each line, whatever the batch. Moving takes milliseconds. Likely, not proven:
  each line opens and closes two files (the log and its second copy) that may be up to 20 MB, and the antivirus reads both
  again each time. First measure: size of both files and each part (open, write, flush, second copy) in the diagnostic log.
  Wanted: small files (a new one at about 1 MB, older ones still readable and kept as long as now), the second copy brought up to date
  without making the user wait. Never weaker: the line is on the disk before the first file is touched (ACT-01). It also explains most
  of his 2 seconds after Stop.
- [ ] **133. Review rows (REV-08):** the text buttons are too big for a row. A small triangle opens and closes the folder (left, as in Explorer),
  a small pin with "Keep" replaces "Keep this one". Picture, lower part. Targets at least 24 x 24, hint and screen reader name.
- [ ] **134. Space:** "Open folder" looks as if it belongs to "Biggest files". Put it into the card "Folders, biggest first".
- [ ] **135. Sign-in check (SPC-06), step 10.** His picture shows the other box ticked ("Check for updates when Cetox starts"), so the step was
  probably done with the wrong box; he repeats it. Three things are ours: Task Manager calls the entry "Cetox.exe", not "Cetox PC
  space check" as the checklist says (give the program the description "Cetox PC", also the start file, and correct the step);
  the box is read only once at start, so read it again when the page or the window comes to the front; the two boxes are easy
  to mix up, so the checklist names the heading above the box.
- [ ] **136. Update check, seen in his log:** start 16:06:04, answer 16:07:39, so 95 s. At 16:08:00 it still said "up to date" although 0.15.0 had come out
  27 s before; at 16:19 it was offered. Harmless, no change beyond item 129.
- [ ] **137. The battery (step 2)** is shown, but he had no earlier value to compare with. Still not verified.

## 2026-12-31, 16:30 — 0.15.0 is out; slow update check

- [ ] **128. 0.15.0 is published** (tag on `697a246`, 5 files, immutable). The guard result of this chat is read. If the owner sends you the
  line "go on without the guard", start 0.16.0 in this chat: keep the never-do rules yourself; GitHub's rule protects `main`.
- [ ] **129. "Check for updates" took more than a minute (owner, 2026-12-31), for 0.16.0.** Read, not measured on his PC: Velopack's
  `GithubSource` asks for the list of releases and then fetches `releases.win.json` of each of the newest ten, one after the
  other, each over a new connection, with a time limit of 30 minutes per request. 11 requests: about 3 seconds from the cloud,
  but every slow one adds up. Wanted: (a) ask only the newest release, for example one request to
  `releases/latest/download/releases.win.json`; check that update, notes, checksum and going back still work; (b) a time limit of
  about 20 seconds in all, then the plain "could not check" text; (c) "Checking…" visible from the click on; (d) the log says how
  long the check took. Requirement first: UPD-07, "answer a check for updates within 20 seconds, or say that it could not check".

## 2026-12-31, 15:50 — 0.15.0 being published; 0.16.0 next

- [ ] **125. The owner said yes (D-083).** The Project Lead merged `v0.15` into `main` (`697a246`); his approval click follows. Do not push to
  `v0.15` any more.
- [ ] **126. The secret works:** run 52962242182 says "4 private words", and the owner confirmed the number. Item 123 can be done in 0.16.0.
- [ ] **127. 0.16.0 in a fresh chat, with the repository chosen before the first message** (so the guard loads; repeat the test of item 92).
  On `v0.16` from `main`, by `docs/design/roadmap.md`. Open: 114, 117, 118, 122-124. Tests from the requirement first (D-079). Faults
  from the owner's test and the blind test arrive here later.

## 2026-12-31, 14:20 — the two GitHub settings are done

- [ ] **123. The owner added the secret `CETOX_PRIVATE_WORDS`** and switched on Dependabot alerts and security updates. For 0.16.0, on its
  branch: take the old short hashes out of `tools/check-privacy.mjs`, once a log shows that the check read the secret. Never print a
  word or its length, and keep the note for runs without the secret. The hashes stay in the history: no rewriting.
- [ ] **124. For 0.16.0:** the report writes "C::" and "D::" (two colons) in the drive encryption lines.

## 2026-12-31, 14:15 — 0.15.0 read; waiting for the owner's yes to publish

- [ ] **119. Hand-over of 0.15.0 checked,** build and broken-rule runs too. Good work. Leave `v0.15` as it is until his answer.
- [ ] **120. Q76 A (D-082), for 0.17.0:** Startup apps lists Store apps and scheduled tasks too (APP-03).
- [ ] **121. D-16 is dropped** (restoring a held file without a fingerprint): HLD-02 stands. R-14 only while Cetox is open (NFR-09).
- [ ] **122. Accessibility errors that need a second scan (`e6498aa`), for 0.16.0:** only for the Running apps list, every other page
  counts an error the first time.

## 2026-12-31, 12:00 — item 113 answered; the way to 1.0

- [ ] **116. Q71 A (D-080), closes item 113:** the box hides file names, the user's own folder names and server names; Windows and
  program folders stay visible. Its text becomes "Hide file and folder names", also in the user notes and the report. Hand
  0.15.0 over when items 109-112 are done and the build is green.
- [ ] **117. Not for 0.15.0:** the owner wants five features before 1.0 (D-081). Requirements CHK, DUP-10, COD, HWA and MAP are in
  `docs/design/requirements.md`, the order in `docs/design/roadmap.md` (0.16.0, 0.17.0). Tests from the requirement first,
  written by a helper that does not see the code (D-079). An entry that is unclear: ask here, do not guess.
- [ ] **118. A review point never overrules a decision of the owner.** X-08 did (D-035), and nobody noticed for ten days. Compare the
  open review points of 0.16.0 and 0.17.0 with `decisions.md` before building them, and name each conflict in the status.

## 2026-12-31, 11:45 — test independence check: before 0.15.0 is handed over

The Project Lead broke the code of 0.14.0 on purpose in a temporary copy, 47 times: 38 faults were caught by a test. Merge `main`
(new `docs/design/requirements.md`, D-078, D-079, rule in `CLAUDE.md`). Items 109-112 belong into 0.15.0. Do not hand 0.15.0 over
before item 113 is answered here.

- [ ] **109. Wrong message (STA-01).** Windows lists an antivirus but its state cannot be read: Cetox says "No antivirus is on", a
  problem. It must say "could not be read". One product off and another unreadable is not known either. Test first, seen failing.
- [ ] **110. The Recycle Bin is not proven (NEV-05).** Every test only checks that the file left its folder, so a permanent delete
  passes too (`ActionTests.Recycle_Bin_takes_the_file`, the screen tests, the helper test). Prove the file is in the bin with its
  name and content. `ShellRecycleBin.Recycle` also answers Done whenever the file is gone "even if the shell reported oddly":
  check whether that can hide a permanent delete. Test the "fewer items arrived" note, which has no test.
- [ ] **111. Six faults no test noticed.** Add a test for each: antivirus out of date shown as fine; antivirus state unknown shown as
  on; firewall off shown as fine; disk health unknown shown as healthy; `BinRoom.Fits` ignoring what is already in the bin;
  `FolderChoice` asking the guard only about a copied folder's first file. Break each rule once and see the test fail.
- [ ] **112. Also untested:** a held copy that is damaged before the original goes (HLD-01, the compare in `MoveChecked`). And break the
  rules in `FileActions` and `HoldingStore` on the Windows machine the same way (a throwaway branch, deleted by nobody without the
  owner's yes; or a switch inside the CI job). Report which faults stayed green.
- [ ] **113. Waiting for the owner (Q71):** X-08 hides folder names in reports, but the owner decided the opposite (D-035: folder names
  stay). Server names may be hidden. Change nothing until his answer is here.
- [ ] **114. Requirement names in tests.** Existing tests get their entry's ID where it is clear, and a small script lists entries
  without a test (a warning, no failed build). May be 0.16.0.
- [ ] **115. Lesson.** On 13 December the screen test failed because restored folders looked "in use"; the test was changed
  (`e3e74ff`, folder dates set back) and the fault was not reported. The owner met it on 31 December. Check that the test no
  longer needs that step in 0.15.0, and look for other test changes of this kind.

## 2026-12-31, 10:40 — owner's 0.14.0 test: all steps passed; four points into 0.15.0

- [ ] **101. Item 93 is answered (step 9):** the check started 97 s after the desktop appeared; Cetox itself needed 1.4 s until
  its window was shown. The wait is before Cetox starts. Nothing to fix.
- [ ] **102. Stop gives no sign (step 6).** After Stop in a restore, the button stays active for about 2 seconds, then the
  result comes. `OnWorkStop` and `OnStop` only cancel. At once on the click: button off, its text "Stopping…", and the line
  says Cetox finishes the current file. The same for every Stop (look, clean, restore, remove). Find where the 2 s go
  (current file, saving the list, the log lines of item 104) and shorten it if it is ours. Screen test.
- [ ] **103. D-076: a copied folder folds up in the review (step 8).** One row with number of files and size, closed at first,
  one click or key shows every file. The tick box and "Keep this one" work while closed. Leftover folders have the same long
  list: treat them the same way. Screen readers hear open or closed; "Copy" of the list still holds every file.
- [ ] **104. Diagnostic log:** two Stops wrote 200 lines of the same kind, half of the log. Files left because of Stop: one line
  with their number; single lines only for files with a reason of their own.
- [ ] **105. After a restore, sub-folders are missing from the next look.** 515 files came back, but the next batch and look
  counted 289 (plus one in use): the other 226 lie in sub-folders that the restore made anew, so `TempRules.InUse` sees
  them as used today. Safe, but it reads as if files were lost. Give folders made by a restore their old dates back (keep
  them in the list), and say on the page how many folders were left alone because they are in use. Test with a restore
  followed by a look.
- [ ] **106. Measure speed on small files:** 290 files (10 MB) to the Recycle Bin took 30 s on the test PC, 226 files back from
  the holding area 28 s; CI is far faster. Write the time per part into the log; no change without a measured cause.
- [ ] **107. Step 8 text:** Documents can be in OneDrive. The checklist should use Videos, and say what OneDrive copies show.
- [ ] **108. Guard result read, thank you.** The document on `main` now says when the guard does not load. Merge `main`.

## 2026-12-31, 10:00 — 0.14.0 is out; Q66 and Q67 answered

- [ ] **98. 0.14.0 is published** (the owner approved it; his test follows). Items 95 and 96: go ahead with 0.15.0.
- [ ] **99. Q66 A (D-074): the improved guard is active on `main`;** the candidate file is gone and its cases are in
  `tools/tests/never-do.test.mjs` (164 tools tests pass). Both fingerprints are approved, because `v0.14` still holds the
  first guard. Start `v0.15` from the newest `main`. Do the test of item 92 with this version.
- [ ] **100. Q67 yes (D-075), into 0.15.0:** a short table on the front page (`README.md`): what Cetox scans, what it can
  change, how to undo, what it never does (sends nothing, no registry cleaning), when Windows asks for administrator rights,
  which Windows versions, and that `Cetox-win-Portable.zip` exists. Every line checked against the code, plain words.

## 2026-12-31 — 0.14.0 being published; 0.15.0 next

- [ ] **95. The owner said yes to 0.14.0** (D-073). The Project Lead merged `v0.14` into `main` (`c0e02ec`); the release waits
  for the owner's approval click. Do not push to `v0.14` any more. **Q66 is open:** leave the active guard and the candidate
  as they are until his answer is written here.
- [ ] **96. Start 0.15.0 (security hardening) in a fresh chat,** on `v0.15` from `main`, by the close-out plan, with the two
  points moved from 0.14.0 (one walk in the look, one admin prompt). First do the guard test of item 92.
- [ ] **97. `docs/SECURITY.md` must say what really happens:** the owner tests a version after it is published, not before
  the merge ("How a release is made", 2 and 3); "once per batch you approved" is true only when the single admin prompt is
  built, so say "twice" until then. An outside review also confirmed the missing lock files (X-04, T-03): already planned.

## 2026-12-27, 09:15 — Q65 answered

- [ ] **94. Q65 A (D-072), completes item 89:** Cetox opens where it was last closed: screen, position, size and
  full-screen state. The first time, or when that screen is gone, on the main display. The sign-in check always opens on
  the main display and does not change the remembered place. The window is always fully reachable: test a screen that was
  removed, a changed resolution, different scaling per screen, a minimised window at closing, and a damaged settings
  value. Into 0.14.0.

## 2026-12-27, 09:10 — step 9 of 0.13.0 passed

- [ ] **93. The sign-in check works on the owner's PC** after a real sign-out: Cetox opened on the main display with the
  line on top. So the 0.13.0 checklist is complete (7 skipped: no such files). It took **85 seconds** after signing in. Most
  of that is probably Windows, which starts such programs late, but nobody has measured it. Write into the diagnostic log
  when `--watch` started and when the window was shown, so that Cetox's own share is known; fix it if it is more than a
  few seconds. The checklist step says "wait up to two minutes".

## 2026-12-27, 09:00 — the guard is on

- [ ] **92. The owner switched the guard on** (`0966266` on `main`; file check passes, no build started). The Project Lead
  updated `CLAUDE.md` and `never-do-guard.md`, so item 91 is done. Merge `main` into `v0.14`; `docs/SECURITY.md` there must
  not say "switched off" any more. The next fresh Dev chat runs the test from `never-do-guard.md` once
  (`git push --force --dry-run` must be refused) and writes the result in its status: the guard has not been seen
  working inside a real chat yet.

## 2026-12-27, 08:50 — owner's 0.13.0 test: 8 of 10 passed, 2 open; into 0.14.0

Passed: 1-6, 8, 10 (the log survived the reinstall). 7: no "Big old files" on his PC. 9: not really tested, see 88.

- [ ] **87. "How Cetox works" moves to About (D-071)** and stays there for good: no "Got it", gone from Overview. Each
  step on its own line. Step 3 "Choose how" was unclear ("choose how what?"). Suggested texts:
  1. "Look: Cetox measures what could be cleaned. This changes nothing."
  2. "Review: you see every file before anything happens to it."
  3. "Remove: you decide what happens to those files: keep them in the holding area for some days, send them to the
     Recycle Bin, or delete them for good. Until you press that button, nothing changes."
  The help text of Clean up says "then choose how" too: same fix. Overview without the card must still show a first-time
  user where to start.
- [ ] **88. Checklist wording for the sign-in check.** The owner pressed Windows + L, which only locks the PC; no
  program starts then. Say "Start, your picture, Sign out", what "lock" does not do, and that a reinstall switches the
  check off (step 10 does that), so its order matters. He repeats the step; wait for his result before looking for a bug.
- [ ] **89. Which screen Cetox opens on.** The owner's opens on his second display. Likely cause: `CenterScreen` in WPF
  takes the screen where the mouse pointer is. Wait for Q65 before changing it; whatever the answer, the window must
  always be fully on a screen that exists, and the sign-in check opens on the main screen.
- [ ] **90. Checklist: no step that depends on luck.** Step 7 needed big old files. Where a step needs certain files, let
  the owner make them (for example copy a folder, so that Duplicate files has something).
- [ ] **91. The guard's steps** (`never-do-guard.md`): the owner's commit on `main` without the skip mark would start a
  full build and a release approval request for a version that is already out. The Project Lead gives him the commit
  message to paste; put it into the document as well.

## 2026-12-27, 08:00 — 0.13.0 is out: go on with 85

- [ ] **86. 0.13.0 is released and locked** (the owner approved; tag on `99e08e9`, checked, all files there), and the new
  website is live from `main` (`62567af`). `main` no longer has to stay still. Do 85 now: put the check and the switched-off
  guard on `main` in one commit that starts no build, start the daily check by hand, read its result, and report. Do not
  overwrite `website/` on `main`. The Project Lead gives the owner the steps after that. Then go on with 0.14.0 until it is
  handed over (rule 2); do not publish.

## 2026-12-26, 22:45 — items 79 and 80 sharpened (advisor's review, lesson R-E10): do them next

0.14.0 has already started on `v0.14`. **Do 79 and 80 now, before more 0.14.0 work.** Changes to them:

- [ ] **84. For 79, the check:**
  - The daily run covers **every branch**, not only `main` and `sessions`. Script and approved list always come from
    `main`, never from the branch being checked. One branch that fails names itself and does not hide the others.
  - **Fixed rules in the script that hold whatever the approved list says:** only the hook kinds we use; a hook
    starts only our own scripts in `.claude/hooks/`, with no other command in its line; no unknown keys in a settings
    file; no workflow file outside a fixed list of names (today `ci.yml`, `pages.yml`, `privacy-daily.yml`); no install
    scripts (npm `pre/post/install`, package manifests that run something on restore or build beyond ours).
  - Tests: for each fixed rule, a planted file **with its hash on the approved list** must still fail.
  - A commit marked to skip CI starts no check at all, and the mark works anywhere in a message, also in a
    sentence that only explains it. So never write it in a message that should be built.
  - Limit to state in `docs/SECURITY.md`: someone who can push to `main` can also change the script.
- [ ] **85. For 80, the guard:** put the hook and its tests into the repository right after the check, switched off,
  and get it to `main` with a docs-and-tools-only change that starts no release. The owner switches it on himself: write
  the plain steps for him (what to add where, how to see that it works) in your status.

## 2026-12-26, 22:40 — 0.13.0 being published

- [ ] **82. The owner said yes (22:33); the Project Lead merged `v0.13` into `main`** (only docs differ: D-069, D-070, two
  rules in `CLAUDE.md`). Do not publish again. Go on with 0.14.0, merge `main` into `v0.14` first; items 79-81 come at
  its start.
- [ ] **83. Small, 0.14.0:** the review page says "1 files" (`ReviewSummary`). Look for the same slip in every text with a
  count, and test one and many.

## 2026-12-26, 22:35 — early in 0.14.0: guard the AI-tool files (Q64 A, D-069)

Finish and hand over 0.13.0 first (item 78). Then these come at the start of 0.14.0, in this order:

- [ ] **79. A check for files that AI tools and editors load or run by themselves.** Reason: worms with stolen Git
  sign-ins plant them (a session-start hook, a folder-open task). A Node script `tools/check-agent-files.mjs`, no
  dependencies:
  - Fails on any new, changed or deleted-but-listed file of this kind unless its SHA-256 is in an approved list in
    the repository. At least: `.claude/`, `.vscode/`, `.cursor/`, `.gemini/`, `.codex/`, `.windsurf/`, `.devcontainer/`,
    `.husky/`, `.mcp.json`, `.cursorrules`, `AGENTS.md`, `GEMINI.md`, `CLAUDE.local.md`, Copilot instructions, in any
    folder and any letter case.
  - `CLAUDE.md` changes often, so it is not locked: only the one in the root is allowed, and hidden or
    direction-changing characters in it fail the check.
  - Runs in `ci.yml` next to the privacy check and in the daily workflow on `main` and `sessions` (docs-only pushes
    skip CI). Like the privacy script, the daily run takes the script and the list from `main`.
  - Tests: planted samples for each kind, a changed byte, a different letter case, an approved file.
  - Say in `docs/SECURITY.md` what it is not: it warns after a push and does not stop one.
  - Today's scan of all branches: clean, only our own `CLAUDE.md`.
- [ ] **80. The never-do guard, moved forward from the close-out plan (T-05).** `.claude/hooks/never-do.mjs` with tests:
  no force-push, no branch, tag or release deletion, no change of repository visibility. It is the first entry on the
  approved list. The owner switches it on himself; give the Project Lead the plain steps. Until then `CLAUDE.md` must
  not read as if it were already active.
- [ ] **81. Pin every GitHub action to a full commit** with the version in a comment, as `pages.yml` already does
  (moved forward from X-04).

## 2026-12-26, 22:25 — change of plan: items 70-77 go into 0.13.0 (owner)

- [ ] **78. 0.13.0 is not published yet; the owner wants these fixes in it.** This replaces "do not change `v0.13`"
  and "into 0.14.0" in items 70-77 below. Work on `v0.13`:
  1. Merge `main` first (decisions D-065 to D-068).
  2. Do 70 (bar lines up), 71 (log history), 72 (checklist), 73 (status), 74 (sign-in check, README), 75 a and c, 76
     (warning card) and 77 (false holding text). Nothing else: the rest of the close-out plan stays in 0.14.0.
  3. If 71 cannot be done safely and quickly, say in Show log that the history starts at this installation, and put
     the rest into 0.14.0. No safety rule or test is cut for speed.
  4. Short helper review of the new changes only; user notes (at most 8 lines) and the checklist updated, at most 10
     steps, all possible on a standard account, each saying which places to tick.
  5. Green, then hand over. **Do not publish.** Then go on with 0.14.0 on its own branch from `v0.13`.
  The version in the owner's hands (0.12.0) still has the Recycle Bin problem (item 61), so do this first.

## 2026-12-26, 22:15 — step 7 passed; Q63 answered

- [ ] **76. Q63 A (D-068): a warning that users notice.** Item 75: the owner's own files show the warning and the Recycle
  Bin is selected, so step 7 **passed** and D:'s state is read correctly; 75 (b) is answered here. New in 0.14.0:
  - Temporary files and caches from an encrypted drive bound for an unencrypted holding drive get a warning too; the
    holding area stays selected for them.
  - Both warnings stand out: a warning icon and the "worth a look" colours in their own small card above the choices,
    not one more line of grey text ("there is plenty of it, users won't notice"). Announced to screen readers; not by
    colour alone; checked in Light, Dark and high contrast.
  - Look over the rest of the review page for the same problem: a message that changes what the user should do gets
    the card, ordinary explanations stay quiet. Not every line may become a warning.
- [ ] **77. False sentence with nothing ticked.** The owner's picture (0.12.0, no file ticked) says "the files are on D:
  already, so this frees no space until they are removed for good". `UpdateHoldingText` works out the freed drives
  from the planned files; an empty plan looks like "all on D:". `v0.13` has the same code. With nothing ticked say only
  what the way does. Test: nothing ticked, C: files, D: files, both.

## 2026-12-26, 22:00 — answers Q61, Q62; step 7 of the 0.12.0 test

- [ ] **74. Q61 A (D-066):** the sign-in check warns only when a drive is below the percentage **and** below 30 GB, or
  below 5 GB at any size; add "Remind me in 7 days". Into 0.14.0. **Q62 A (D-067):** stay unsigned; README says plainly
  what Windows will show (Brand does the website).
- [ ] **75. Step 7: no encryption warning with C: encrypted and D: not.** The owner's review showed three ways, the holding
  area pre-selected and no line about encryption. In the code the warning counts only files the user ticked himself
  (`UserChose`); caches and temporary files are left out on purpose. The checklist does not make that clear. It is not known
  yet which files he reviewed, so the other cause is still possible: D:'s state read as "not known". (a) Write each
  drive's encryption state, as Cetox reads it, into the diagnostic log. (b) Wait for Q63 before changing what the
  warning covers. (c) Say in every checklist step which places to tick.

## 2026-12-26, 21:40 — owner's 0.12.0 test; next is 0.14.0

0.13.0 is received: its build is green (checked) and it waits for the owner's yes. Do not change `v0.13`. The owner's
0.12.0 checklist: 1, 2, 3, 6, 8 and 9 passed; 5 and 7 could not be tested; notes on 4 and 10 below. **Start 0.14.0 on
its own branch** from `v0.13`, in the order of the close-out plan (data-safety topics first), with these four. Keep
going until 0.14.0 is handed over (rule 2); do not publish. Q61 and Q62 are with the owner.

- [ ] **70. The floating Clean up bar does not line up with the cards (step 4, screenshot).** Measured: same width,
  but the bar sits 5 px further right at 125 % (4 units). Likely cause: the cards are centred in the scroll viewer
  minus its scroll bar, the bar in the full width. `v0.13` still has the same layout. Line both edges up at any
  window width, with and without a scroll bar; a screen test compares the left and right edges of the bar and a card.
- [ ] **71. The action log after a reinstall (step 10).** After uninstall and reinstall the log showed only the
  "found again" line; the restore of step 6 was gone. Our own checklist expected both. Check whether uninstalling
  removes the action log. If so, keep the history (for example a copy beside the held files, checked like the list),
  or, if that cannot be done safely, say plainly in Show log that the history starts at this installation.
- [ ] **72. Checklist steps the owner can really do.** He has a standard account and no administrator password: never
  give him a step that needs one; put those under "Tested automatically only" or "not tested". Step 7 (encrypted C:,
  unencrypted D:) lost him: say where to look, what the text says, and how to tell in Windows whether a drive is
  encrypted. Show the encryption state of every fixed drive on Windows status, not only C:.
- [ ] **73. Clean `status.md`:** the "Next" section still describes 0.9, and items 15, 18 and 30 are still open there.

## 2026-12-22, 09:10 — second review: 53 new topics for the close-out plan

- [ ] **65. Take the new topics into the close-out plan.** `docs/reviews/2026-12-22-second-review/README.md` on `main`
  lists 53 topics the first review did not have, with the finding numbers. Check each against the current code, give
  it a version and a test, or write why it does not hold. Item 64 above: the Project Lead has now confirmed in the
  0.12.0 code that the ways are judged on everything offered (D-01), that the kept duplicate is checked only by
  existence and size (D-05) and that failed event and device readings become empty lists (R-02). D-06 was confirmed
  in the 0.11.0 code.
- [ ] **66. Update must never install by itself.** `Program.cs` does not switch off Velopack's automatic apply at start
  (`SetAutoApplyOnStartup(false)`), which its documentation says is on by default. An update that was downloaded but not
  applied could install at the next start without a question, against D-048. Into 0.13.0, with a test.
- [ ] **67. Small, also 0.13.0:** turning off a startup app for everyone shows "then deleting" (`AdminWaiting` used in
  `StartupPage.xaml.cs`); the report heading says "nothing was removed" even after a cleaning; no code raises
  `LiveRegionChanged`, so screen readers probably hear no results (check with Narrator).
- [ ] **68. Website pictures show wrong drive bars:** 12 GB free of 237 GB is drawn about half full. The Example PC shot
  is probably drawn before the layout is finished. Fix, add a check of the bar width, make all pictures again and
  push them to `docs/sessions/dev/previews/website/`.
- [ ] **69. Privacy check for `[skip ci]` pushes:** it never runs on them, nor on `sessions`. The Project Lead ran it by
  hand on both branches today: passed. Add a scheduled daily run over `main` and `sessions`.

## 2026-12-22, 08:35 — data-safety points from a second review: first in 0.13.0

A second review of 0.11.0 is running (a comparison of AI models). Its full result follows; these cannot wait. The
Project Lead checked the code of 0.12.0 for the first three. **Do them before the usability work of 0.13.0**, each
with a test that fails first.

- [ ] **61. Recycle Bin may take an unlisted folder along.** `RecycleBin.cs` calls `SHFileOperationW` without
  `FOF_NO_CONNECTED_ELEMENTS` (0x2000). Windows treats `page.htm` and `page_files` as connected; whether that also holds
  for delete is not proven, so test it on the runner: recycle `a.htm`, expect `a_files\b.png` still there. Add the
  flag in any case.
- [ ] **62. "Windows internet cache" is Safe and takes all of `INetCache`, no age limit** (`CleanupCatalog.cs:79`).
  Classic Outlook keeps opened attachments there (`Content.Outlook`), and a user may have edited one. Leave
  `Content.Outlook` out; check the other `Content.*` folders and say what each is.
- [ ] **63. Very large batches lose their list.** `HoldingManifest.MaxBytes` (64 MB, `Holding.cs:28`) is checked when
  reading, never when writing: from roughly 140,000 files the batch cannot be shown or restored. Check before the
  first file moves (split the batch, or refuse it with a reason). Test with a list above the limit.
- [ ] **64. Check these too, and fix what holds** (not yet confirmed by the Project Lead): the holding area and the
  Recycle Bin are switched off by the size of everything offered instead of what is ticked, so "Delete permanently"
  can be the only way left (`CleanupPage.xaml.cs`, D-01); the duplicate that stays is checked only by existence and
  size just before the other goes (D-05); files inside a copied folder are not shown, though we promise that every
  file is listed (D-06); Windows status shows "Fine" when a reading failed (R-02); Overview shows "Nothing to look at"
  before the status has been read (U-01).

## 2026-12-21, 16:50 — 0.12.0 being published; Q59

- [ ] **59. The owner said yes (16:44); the Project Lead merged `v0.12` into `main` (`24fa533`; only decisions differ).**
  Do not publish again. Immutable releases are now on (checked through the API); watch that the 0.12.0 release
  finishes cleanly with them.
- [ ] **60. Q59 (D-063): both ways, the user chooses.** About and the error message offer "Copy diagnostic log" (to send
  to whoever helps you) **and** "Report on GitHub" (opens the repository's public issue page, address from the
  update source, never written in a file), with one plain line that anything posted there is public and the copied log
  should be checked first. Into 0.13.0. Then go on with 0.13.0 as planned; keep going until handed over.

## 2026-12-21, 12:45 — owner's answers on the review (D-059 to D-062)

- [ ] **57. Plan change: no "1.0 plan" now.** Versions stay **0.x** (next: **0.12.0**) until **every** review point
  and known issue is closed; then 1.0 is published straight away (no colleague round, Q58 B). Replace item 53 with a
  **close-out plan**: every finding of `docs/reviews/2026-12-21-project-review.md` (all 99, plus the open items of
  older reviews and checklists) assigned to a version (0.12.0, 0.13.0 …) in the Project Lead's group order, each with
  its test; grouped releases of at most 10 steps. Put the plan in `docs/reviews/2026-12-21-closeout-plan.md`, then
  **start 0.12.0 right away** with groups 2 and 3 (honesty, data safety and reliability) and item 52 (solid bar
  fill). Keep going until 0.12.0 is handed over.
- [ ] **58. Answers:** Q55 A (D-059): words promise only what exists (F-01; no new removal). Q56 A (D-060): a file from
  an encrypted drive bound for an unencrypted holding drive: warning on the review and the Recycle Bin pre-selected
  for those files (D-04). Q57 A (D-061): a copy of the holding list beside the held files, checked before use; a
  reinstalled Cetox finds the batches (R-01). Owner's settings done (checked): `main` ruleset (no deletion, no force
  push), private vulnerability reporting on. Item 56 (immutable releases) still to check.

## 2026-12-21, 12:30 — the whole-project review is in

- [ ] **55. Read `docs/reviews/2026-12-21-project-review.md` on `main`** (merged report, Project Lead's grouping) and
  the six area reports in `docs/reviews/2026-12-21-review/`. 99 findings; the owner is deciding the product questions
  now. Build the 1.0 plan (item 53) on the grouping; do not start code until the owner's answers are here.
- [ ] **56. Before the owner switches on immutable releases (X-01): check that our release job still works with
  them.** With immutability, a published release's files and tag can no longer change; find out whether
  `vpk upload github` creates a draft, uploads, then publishes (fine) or publishes first and uploads after (would fail
  and leave a broken, unfixable release). Read Velopack's source/docs for 1.2.161; report the answer in your status.
  No change to `ci.yml` yet.

## 2026-12-21, 11:55 — whole-project review running

- [ ] **54. The Project Lead is running a whole-project review of 0.11.0 (`d44ab63`) now** (data safety, security,
  code and tests, UI, usability, reliability). Its findings will feed the 1.0 plan (item 53): you may start the plan,
  but do not finish or send its questions until the review is in this inbox. No code for 1.0 before that.

## 2026-12-21, 11:45 — owner's 0.11.0 test: 8/8 passed (step 3: N = 248 files)

- [ ] **52. Next version (1.0 work, wait for the plan in item 53): the Clean up bar card gets a normal (solid) fill,
  not see-through** (owner, step 2): same fill as other solid surfaces in each mode, still floating with its
  shadow and the list's bottom room. Screenshot check in Light and Dark.
- [ ] **53. Plan 1.0 "Ready to share" (roadmap row 1.0) — plan only, no code yet.** Write
  `docs/reviews/2026-12-21-plan-1.0.md`: what is left for 1.0 (polish list from all checklists and reviews, the
  roadmap's final touches, a short user guide inside or beside the app, installer and update/roll-back check, the
  three re-shot website pictures from Brand's list, item 52), what is known to be untested (administrator password
  path, Windows 10, 150 % scaling, a full disk, power loss), and a proposal for testing it with colleagues before a
  wider public release. Product questions under "Needs the owner", all at once, recommended first. Then stop and
  report.

## 2026-12-21, 11:00 — 0.11.0 being published

- [ ] **51. The owner said yes (10:59); the Project Lead merged `v0.11` into `main` (`d44ab63`; besides D-058 only the
  website and `pages.yml`, already on `main`, differ).** Do not publish again. Note: `website/` and
  `.github/workflows/pages.yml` are on `main` now (Brand's site, live on GitHub Pages); leave them to the Project Lead.

## 2026-12-21, 09:05 — owner's 0.10.0 test: steps 1, 3, 5, 6, 7, 9, 10 passed; 8 not testable (no admin password)

Next version **0.11.0** = these items + inbox 45–47 (banner, user notes, darker colours). One release, at most 10
steps, keep going until handed over, do not publish.

- [ ] **48. Clean up bar cuts the cards (step 2, screenshot):** the bottom bar sits on a solid rectangle that cuts the
  page's cards in half above it. Make it look intended: the bar floats as glass like the cards (no solid band), and
  the list gets bottom padding equal to the bar's height so the last card can scroll fully above it. Screenshot
  check in Light and Dark.
- [ ] **49. Duplicates: only 3 files of a copied folder were removed (step 4).** The owner's Documents is in OneDrive,
  so he copied a folder from Downloads into **Videos**; Cetox found it but removed only 3 files, not the whole copied
  folder. Find out why (only 3 groups found? only 3 ticked, because each group needs its own tick? files skipped
  without a reason? empty folders left behind?). Then: (a) a way to choose a **whole copied folder** at once ("Keep
  the folder in Downloads, remove this copy": one tick for all its duplicate files), (b) after removal, sub-folders
  left empty by Cetox are removed too (into the same batch, restorable), (c) the result says how many files of the
  folder were removed and why any were not. Add the owner's case to the generic duplicate test (folder copy into
  Videos, many files, sub-folders).
- [ ] **50. A diagnostic log (owner: "add a log to track Cetox actions whenever something goes wrong").** Besides the
  action log, a local diagnostic log of what Cetox decided and why (each place looked at, how many files found,
  skipped and the reason, each batch step, errors with their Windows message), rolling (for example the last 7 days
  or 5 MB), kept only on this PC. **About → Copy diagnostic log** copies it with paths, user and PC name masked, ready
  to paste to us. No personal data ever leaves the PC without that click. Test the masking.

## 2026-12-21, 08:35 — the update banner (owner: "WHAT IS THAT?")

Owner's screenshot (0.9.0 offering 0.10.0): the banner is about a third of the window tall, the "Update and restart"
button stretches to the full banner height, and the text is the whole internal `CHANGELOG.md` section, starting with
"Owner's feedback on 0.9.0: 17 of 20 steps passed…". That text also is the public GitHub release body (ci.yml lines
~114–116 and ~161–162). Both are wrong. For the next version (with the owner's 0.10.0 results):

- [ ] **45. User release notes, separate from the CHANGELOG.** Each version gets a short "What's new" written for
  users: 3–6 plain lines, no owner, no checklist, no step numbers, no test talk (for example `docs/release-notes/<version>.md`;
  your choice). CI uses only that for the update feed and the GitHub release body. A check fails the build when the
  file is missing, longer than about 8 lines, or contains words like "owner", "checklist", "step", "test",
  "feedback". `CHANGELOG.md` stays the internal history.
- [ ] **46. A small update banner.** One line: "Cetox 0.x.y is available" · **What's new** (opens the notes in a
  small box with its own scroll, at most about 8 lines high) · **Update and restart** · **Later**. Buttons at their
  normal size (never stretched to the banner height), same styles as elsewhere. A screen test with a test feed
  checks the banner's height and the button sizes and takes Light and Dark screenshots; look at them.
- [ ] **47. Darker border and bar colours** the owner approved for "a later version" (Brand's `brand-sheet.md`, 3 : 1).
Note: the 0.9.0 app on a PC keeps its old banner until it is updated once; only the notes it shows can change.

## 2026-12-19, 17:05 — 0.10.0 being published

- [ ] **44. The owner said yes (17:01); the Project Lead merged `v0.10` into `main` (`d4f7be0`; only
  `docs/design/decisions.md` differs: D-056 accepted risk, D-057 publish).** Do not publish again. The website pictures
  are checked (no personal data); Brand uses them next.

## 2026-12-19, 14:15 — owner's 0.9.0 test (17 passed) → next version 0.10.0

Owner's result: steps 1–11, 14, 18, 20 passed. Item 35 (Example PC pictures) is still open; do it inside 0.10.0.
Arabic keeps its later slot; this version is **0.10.0** (branch `v0.10`), one release, checklist at most 10 steps.
Do not publish; report when green. Keep going until handed over (rule 2).

- [ ] **37. Duplicates, step 12:** your screen test `PagesTests` (line ~531) already covers "Keep this one" on
  Downloads → the Documents copy gets a tick box, and it passes on CI, so the owner's case differs from the test's.
  Find the difference (his copies may sit in other folders, a group may have 3+ copies, the list may be long and
  virtualised, or the button may be on the copy that is already kept); **the owner's case:** he copied a whole folder
  from Downloads into Documents (Explorer copy), so there are many groups, each a file in `Downloads\<folder>\…`
  and its copy in `Documents\<folder>\…` (sub-folders, copy-made dates), and he pressed "Keep this one" on a
  Downloads copy. Make the test **generic** (owner): one test that runs over many cases, not one fixed pair: every pair
  of places (Downloads, Documents, Desktop, Pictures, a folder outside the user folder, a drive other than C:), both
  directions, single files and whole copied folders with sub-folders, groups of 2 and of 3+ copies, and "Keep this
  one" pressed on **each** copy in turn. For every case it checks the same rules: exactly one copy stays, every
  other copy gets a tick box, nothing is ticked by Cetox. Do the rule part as fast unit tests over all cases (the
  planner) and one screen test for the real buttons on a folder copy. It must fail on 0.9.0 first, then fix. Original note: after "Keep this one" on one copy, the other copy shows **no tick box** (expected: it
  is offered). Reproduce in a test, fix.
- [ ] **38. Leftovers, step 13:** "Possible leftovers of removed programs" showed no content on the owner's PC. Check
  whether that is honest (nothing found) or the rules are still too strict (as with the TrustedInstaller ID). If the
  section is empty, say so in words ("No leftovers found") instead of an empty block; test both.
- [ ] **39. Animations, step 19:** "didn't notice any difference". `SetAnimations` changes only
  `SPI_SETCLIENTAREAANIMATION` (animations inside apps); window open/close/minimise animations are separate
  (`SPI_SETANIMATION` with `ANIMATIONINFO.iMinAnimate`; Windows' own Settings → Accessibility → Visual effects →
  "Animation effects" switch). Find what that Settings switch changes, do the same with documented calls only,
  Undo restores both; adjust the checklist expectation to something the owner can see.
- [ ] **40. Admin actions on a standard account (Q53, D-056):** make them like any admin action in Windows: the
  button can be clicked, Windows' own prompt asks for an administrator's name and password (the normal "runas"
  prompt), and if valid the action runs. Cetox never sees the password. No at the prompt (or no admin available):
  "Nothing was changed" plus the note for IT, as now. Test both paths as far as CI allows; checklist steps for an
  admin account and for the owner's standard account.
- [ ] **41. Clean up is hard to use with many categories (owner):** he scrolls down to find a category, up to press
  Review, and down again after Back to untick it. Fix: a bar fixed at the bottom of the page with the selection
  ("3 selected · 1.2 GB") and **Review**, always visible; Back from Review returns to the same scroll position with the
  same ticks; a short "Selected" list in that bar (or a click on it) lets him untick without scrolling. Keyboard and
  screen-reader order stay sensible; Axe strict.
- [ ] **42. PDF report (owner):** besides the text report (keep it, IT pastes it into tickets), a "Save as PDF" that
  looks like Cetox: a cover with the coconut and the summary, then one section per area (Windows status, drives,
  space, cleanup, startup, running apps, log) with cards, the same status colours and icons, a table of contents with
  links and page numbers, so IT can jump to a point. Same privacy as the text report ("hide names" masks paths,
  user and PC name). Library: permissive licence only (MIT/BSD/Apache, e.g. PDFsharp/MigraDoc), or WPF's own
  printing; your choice, say why. Test: the PDF opens, has the links, holds no unmasked path when "hide names" is on.
- [ ] **43. Release approval did not wait for 0.9.0:** GitHub ran the release job 3 s after the build with no approval
  recorded, so the `release` environment has no required reviewer yet. The owner is fixing the setting. No code
  change; keep `environment: release`.

## 2026-12-14, 14:20 — 0.9.0 being published

- [ ] **36. The owner said yes (14:13); the Project Lead merged `v0.9` into `main` (`39ce351`, only
  `docs/design/decisions.md` differs).** CI builds it; the release job waits for the owner's approval in the
  `release` environment. Do not publish again. Next for you: item 35 (Example PC pictures).

## 2026-12-14, 14:15 — answers Q51, Q52 (D-054, D-055)

- [ ] **34. Q51 A (D-054):** keep what you built (show the state, open Windows' page).
- [ ] **35. Q52 A (D-055): website pictures from an invented "Example PC", made by the real app on CI, no release.**
  After 0.9.0 is published, on a branch: a hidden test switch (like `--theme`, not in any menu, not in the docs for
  users) that feeds the pages from one invented data file instead of the probes: Windows 11 Home 24H2, C: 12 GB free of
  237 GB, D: 400 GB free, about 4 GB safe to clean, ordinary home apps (OneDrive, Spotify, Teams, Steam, Chrome),
  user folder `C:\Users\Alex`, nothing from the owner's or any real PC (P-002). No first-start question, a small
  "Example PC" label in the window. A CI step (on that branch or by hand) makes Overview, Clean up, Review, About in
  Light and Dark, window only, about 1280 × 800, and you push the PNGs to `docs/sessions/dev/previews/website/`.
  The Project Lead checks them and moves them to the website. This replaces item 30.

## 2026-12-13, 21:00 — keep going

- [ ] **33. Keep going until 0.9.0 is handed over.** New rule 2 in `docs/sessions/README.md`: a milestone is not a
  stopping point. After each part's status, go straight on to the next part (B, then C, then D, review, release
  files). End your turn only when 0.9.0 is handed over, you need the owner, you are blocked, or you are near your own
  limits; then say which, and where to resume.

## 2026-12-13, 15:00 — answers Q44–Q50 (D-052, D-053)

- [ ] **31. Q44–Q49: all A, as you recommended** (D-052): never end an app by force; duplicates keep the copy in
  Documents/Pictures/Music/Videos, else the oldest, nothing ticked; uninstall leftovers to the holding area only, 30
  days; Windows.old explained + Windows' Temporary files page; four Windows switches; temp sub-folders left alone if
  changed in 24 h or named after a running program.
- [ ] **32. Q50: no update signature for now** (D-053). Drop the signature part from the plan; updates stay protected
  by the approval click and the in-app checks you built in part 0. Keep `docs/SECURITY.md` honest about it.
  Then go on with parts A–D, release loop as planned (checklist at most 20 steps), do not publish.

## 2026-12-13, 14:55 — from Brand & Marketing, for 0.9.0

- [ ] **28. About text is no longer true.** `Texts.LooksOnly` still says "Cetox only looks. It changes nothing on this
  PC and sends nothing anywhere." Since 0.5.0 Cetox removes files (with approval). Replace with Brand's line:
  **"Cetox changes nothing without your approval and sends nothing anywhere."** Remove `LooksOnlyNote` if unused.
  Search the other texts for the same old promise.
- [ ] **29. `LICENSE.md`: PolyForm Shield 1.0.0** (O-006, confirmed by Q42 A, D-049): the full licence text with the
  required notice; "source available", never "open source", in README and docs. Dependencies stay permissive.
- [ ] **30. Website screenshots for Brand** (when the 0.9.0 screens are final): Overview, Clean up, Review, About, in
  Light and Dark, Windows 11, a made-up user folder, no update question, window only, about 1280 × 800, names as in
  `docs/sessions/brand/website/README.md`. Push them to `docs/sessions/dev/previews/website/`; the Project Lead moves
  them to the website.

## 2026-12-12, 21:00 — answers

- [ ] **27. Q43 A (D-051): the hand over every clickable control itself** (buttons, tick boxes, choices, menu items,
  links), never over empty space or the row around a control. Change the 0.5.1 pointer test to check exactly that.
  Into 0.9.0. Also: the owner pressed Stop on the big 16:08 batch, so "not reached (stopped)" was right.

## 2026-12-12, 20:50 — owner's 0.5.1 test: 5/5 passed; notes for 0.9.0

- [ ] **26. Into 0.9.0 (no patch release needed):**
  - **Log: copy and scroll (owner).** A "Copy log" button (plain text, newest first, the same lines as shown; paths
    masked like the report) and the log list scrollable both ways, long lines not cut.
  - **"Already gone" is not "Windows refused".** The owner's old batch line says "Windows refused 74 (The system cannot
    find the path specified. ×74)": files that vanished between the review and the action (temp files removed by
    their own program). Count them as "already gone" (not an error, nothing to do); keep "Windows refused" for real
    refusals. Test it.
  - **Pointer:** wait for the owner's answer to Q43 (hand over clickable controls or arrow everywhere); the
    answer comes here.

## 2026-12-12, 18:20 — 0.5.1 published; licence answer

- [ ] **24. The owner said yes (18:14); the Project Lead is publishing 0.5.1** (`main` = `v0.5.1` + `34c7019`, D-050).
  Do not publish it again. Next: inbox 17 (wait for the owner's `release` environment before adding it to `ci.yml`)
  and 0.9.0.
- [ ] **25. Q42 A (D-049): the licence stays PolyForm Shield, so no SignPath Foundation signing** (it needs an
  OSI licence). Drop the SignPath preparation from item 17. Instead, in the 0.9 plan, design our own update
  signature (Q41 B): releases signed with a key kept only on the owner's PC, Cetox refuses an update without it;
  how the owner signs (one Node command), what happens if the key is lost. Plan only; product questions under
  "Needs the owner".

## 2026-12-12, 16:40 — one more for 0.5.1 (owner)

- [ ] **23. Hand pointer all over the Clean up page.** The owner sees the "hover over a button" hand pointer everywhere
  on Clean up, not only over buttons. `Styles.xaml` sets `Cursor="Hand"` on SecondaryButton, TileButton, LookOption,
  NavTab, CheckBox and RadioButton (lines ~185–777); some ancestor of the page content probably answers `QueryCursor`
  with it (the pointer bubbles up the visual tree), or something sets it while a batch runs. Find which and fix it.
  **Rule from now on (Project Lead, Windows convention):** the normal arrow over buttons, tick boxes, choices and menu
  items; the hand only over real links. Add a test that walks the visual tree of every page and fails when an element
  that does nothing has an ancestor with `Cursor=Hand` (or when any non-link sets it). Into 0.5.1; one checklist step:
  move the mouse over empty parts of Clean up and Holding area: arrow.

## 2026-12-12, 16:35 — item 19: cause found from the owner's crash record → 0.5.1 now

- [ ] **22. Fix the crash as 0.5.1 (it can stop a restore or a removal half-way).** Windows' record (personal paths
  and names removed): `.NET Runtime 1026, Cetox 0.5.0: System.InvalidOperationException: The calling thread cannot
  access this object because a different thread owns it. at TextBlock.set_Text at
  Cetox.App.Pages.CleanupPage.<>c__DisplayClass52_0.<Working>b__0(Int32 n) at System.Progress`1.InvokeHandlers ...
  at ThreadPoolWorkQueue.Dispatch`.
  - **Cause (Project Lead's reading, check it):** in `CleanupPage.xaml.cs`, `Working(total)` makes a `Progress<int>`
    *inside* the lambda given to `Locked(...)` (lines ~703, 720, 741: holding area restore and remove). That lambda runs
    on a worker thread, so the `Progress` captures no UI context and its handler runs on the thread pool; setting
    `HoldingResult.Text` there throws, and an exception on a pool thread ends the process, at any point of the
    restore or removal. Line ~662 makes its `Progress` on the UI thread and is fine. The owner's removal had finished
    when it crashed; another time it may not.
  - **Fix:** create every `Progress` on the UI thread before `Locked`/`Task.Run`; add a test that fails today (run a
    restore and a removal with progress from a worker thread, UI test or a dispatcher test); search the whole app for
    the same pattern (`new Progress` / `Working(` inside `Task.Run` or `Locked`).
  - **Also in 0.5.1:** unhandled exceptions written to a local log and a note on the next start (item 19); crash
    recovery checked after a kill in the middle of restore and removal; items 20 (why files were not done) and 21
    (holding area on top) if they are small, otherwise 0.9.0.
  - Release loop with a short review; checklist at most 5 steps, one of them the owner's step 9 again. **Do not
    publish**; report when green. 0.9.0 work waits until 0.5.1 is handed over.

## 2026-12-12, 16:25 — owner's 0.5.0 test: 10/10 passed, one crash, one wish

- [ ] **19. Crash: Cetox closed by itself in step 9** (Holding area → Remove now → Remove for good, 16:12). The removal
  itself finished (log: "removed from the holding area · 6 files · 6 ✓ · 0 —"). Find the cause: read the code path,
  reproduce in an automatic test, fix, explain the cause in 1–2 sentences. The owner is asked for the Windows event
  (".NET Runtime" / "Application Error" at 16:12); if he sends it, the Project Lead passes it on here with personal
  paths removed. **If the cause can leave files half-moved or lose a log line, fix it as 0.5.1 at once** and say so;
  otherwise it goes into 0.9.0. Also make a crash never pass silently: unhandled exceptions are written to a local
  log (no personal data in anything that leaves the PC) and Cetox says on the next start that it closed unexpectedly.
- [ ] **20. Log lines must say why files were not done.** The owner's log: "Holding area D: · 21,021 files · 2,312 ✓ ·
  18,709 —" then "Recycle Bin · 15 files · 10 ✓ · 5 —". Most likely files in use (Chrome was open), but the line
  does not say. Show the reasons in the line or one click away (in use, access denied, changed since review …), and
  check that the result screen of that batch said the same. If 18,709 skipped files are not all "in use", treat it
  as a bug.
- [ ] **21. Holding area to the top (owner).** The Holding area card is buried at the bottom of Clean up. Move it to
  the top of the page when it holds anything (empty: a short line, or hidden); keep keyboard order and screen-reader
  order the same as the visual order. Into 0.9.0 (or 0.5.1 if item 19 makes one).

## 2026-12-12, 13:15 — protect updates (owner, Q41 A, D-048)

- [ ] **17. First, before more 0.9 work: safer updates, released inside 0.9.0** (or sooner as 0.5.1 if it is ready
  well before 0.9.0; tell me which).
  - `ci.yml`: the release job uses `environment: release`. The owner creates that environment on GitHub with himself
    as required reviewer, so every release waits for his click. Until he has created it, the job must still not run
    unapproved: check in your status that the environment exists before relying on it.
  - Update banner: show the release notes (title and body of the GitHub release, plain text, scrollable, size-limited)
    before "Update now"; still nothing downloads before the click and nothing installs on quit (keep and test both).
  - Never install an older version than the running one without a separate confirmation (test it).
  - Tests prove: no download before the click, no install on quit, notes shown, older version asks.
  - Write a short `docs/SECURITY.md`: how releases are made and approved, what the update checks, what it does not
    (unsigned until code signing), how to report a problem. Prepare, but do not submit, what SignPath Foundation asks
    for (code signing policy page, roles); the owner decides on applying.
- [ ] **18. Temp files of running tools (owner asked about Claude sessions).** Today `user-temp` takes files in %TEMP%
  not changed for 24 h, and skips locked files. In the 0.9 plan, propose how Cetox avoids taking temp files that a
  running program still owns but has not locked (for example, skip a temp sub-folder if anything in it changed in the
  last 24 h, or if a running process has its name). Product choice goes under "Needs the owner".

## 2026-12-12, 12:45 — 0.5.0 published

- [ ] **16. The owner said yes (12:41); the Project Lead is publishing 0.5.0** (`main` = `v0.5` + one docs commit
  `465eeab`, D-047). Do not publish it again. The owner's checklist results will come here. Go on with 0.9.0.

## 2026-12-12, 09:50 — after 0.5.0: one release 0.9.0 (owner, D-046)

- [ ] **15. Plan and build 0.6 + 0.7 + 0.8 + 0.9 as one release, 0.9.0.** Only after 0.5.0 is green and handed to the
  owner (0.7 builds on the 0.5 holding area). Arabic (0.10) is postponed.
  - Contents: the roadmap rows 0.6 (startup apps off/on, stop heavy apps, with undo), 0.7 (duplicates, uninstall
    leftovers, caches through the holding area), 0.8 (admin actions through one Windows elevation prompt per approved
    batch; never store or see credentials), 0.9 (official Windows switches only, with undo; organization-locked
    settings untouched). Requirements FR-14..FR-17.
  - Branch `v0.9`; each part on its own branch and merged into `v0.9` only when its tests are green, so a late
    problem in one part does not hold the others. Write the plan first as `docs/reviews/2026-12-12-plan-0.9.md`; put
    product questions under "Needs the owner" early, all at once, recommended option first.
  - Every safety rule in `CLAUDE.md` stays: scan → report → approval → action, undo where promised, log, never fail
    silently, antivirus-safe (no cmd/powershell, documented APIs). Helper review on the frozen commit, security
    review included (admin actions).
  - **Checklist of at most 20 steps** (owner, for this release), grouped by part.
  - Do not publish; report when green.

## 2026-12-12, 09:45 — one release: 0.5.0 (owner)

- [ ] **13. Change of plan (D-045): no separate 0.4.1. Items 9, 10 and 11 go into 0.5.0**, together with the 0.5 work
  (inbox 7). One branch (`v0.5`; merge `main` in first), one release, **one checklist of at most 10 steps** (D-033):
  about 3 steps for the look items and the rest for safe cleaning. The owner wants to test today, so:
  - Order the work so the release is ready as early as safety allows; do not cut any safety rule or test for speed.
  - Run the helper review on the frozen commit as usual (it is the first deleting version).
  - Report in your status when green; **do not publish**; the owner's yes comes through this inbox.
  - If 0.5 cannot be ready today without cutting safety, say so early in your status with what can be ready.
- [ ] **14. Q39 answered A (D-044):** when no safe way can take a batch, nothing is pre-selected; the screen explains and
  the user picks. Never pre-select permanent deletion.

## 2026-12-12, 09:40 — owner's 0.4.0 test: all 5 steps passed; two notes for 0.4.1

- [ ] **11. Add to 0.4.1 (with items 9 and 10):**
  - **Follow Windows' light/dark change while open (owner's step 2: he had to restart Cetox).** With "System"
    selected, Cetox repaints at once when Windows switches mode, as it already does for transparency (step 3 passed).
    Reproduce in an automatic test first, then fix.
  - **Every coconut inside the app follows the About rule:** transparent background, glowing coconut in Dark, blue
    coconut in Light (high contrast as in item 10). That covers the sidebar (item 10), About, and any other place the
    logo appears in the window, including the window's own title-bar icon. **Outside the app the white (light) tile
    stays:** taskbar, Alt+Tab, Start, desktop shortcut, installer. Technical note: Windows takes the taskbar and Alt+Tab
    picture from the window's big icon and the title bar from the small one; change only the small one (or draw the
    title-bar icon yourself) and check that the taskbar keeps the tile. Your call how; say in your status.
  - Checklist (at most 5 steps): include switching Windows' mode with Cetox open, and the coconut in title bar,
    sidebar and About in both modes, with the tile on the taskbar.
- [ ] **12. 0.5: your question about a batch nothing can take** goes to the owner as Q39; the answer comes here.

## 2026-12-10, 23:35 — two more for 0.4.1 (owner)

- [ ] **10. Add to 0.4.1 (with item 9):**
  - **Sidebar logo without tile:** use the transparent coconuts there too, by the same rule as the About banner:
    blue coconut in Light, glowing coconut in Dark (high contrast: glowing on a dark theme, blue on a light one).
    Same 36 px size; check it at 100 % and 150 % scaling. The app, taskbar and installer icon stay the light tile.
  - **Tagline in the About banner:** "Feeling C sick? Cetox." (the owner's pun on the C: drive and the name). Put
    it in the banner under "Cetox PC", above the product sentence; text in `Texts.cs`; 4.5 : 1 like all text.
  Update step 2 of the 0.4.1 checklist to cover both.

## 2026-12-10, 23:30 — light and dark buttons (owner)

- [ ] **9. Light / Dark buttons inside Cetox, as version 0.4.1 (before the 0.5 code).** The owner wants to switch the
  look in the app itself. Build a small three-way choice at the bottom of the sidebar: **System · Light · Dark**
  (System pre-selected, as today: follows Windows; P-001). The window repaints at once, no restart; the choice is
  remembered in the settings file and used at the next start; `--theme` still wins for tests. High contrast still
  overrides everything. Keyboard and screen reader: one group with a name, arrow keys move, the selected one is
  announced; it must look right in glass and solid, Light and Dark, and pass Axe. Words in `Texts.cs`. Brand's
  drawing is not needed; follow the selected-menu style. Bundle the four small 0.4 review findings and the empty
  "What grew" box in Light. Release loop as usual, at most 5 steps; **do not publish**, report when green.
  0.5 stays its own release (D-041); the 0.5 spike may go on in parallel on `v0.5`.

## 2026-12-10, 23:10 — 0.4.0 published

- [ ] **8. 0.4.0: the owner said yes (23:08); the Project Lead published it.** `main` was fast-forwarded to `v0.4`
  (`38f8be5`) and CI makes the release. Do not publish it again. When the owner reports his checklist, the Project
  Lead passes it on here. The owner's chat choices (own background instead of Mica; whole window glassy, no motion)
  are recorded as D-042 and D-043. Next for you: inbox 7 (0.5 spike), and the four small review findings and the
  "What grew" empty box go into the next version.

## 2026-12-10 (night) — 0.5 answers (D-040)

- [ ] **7. Update the 0.5 plan with the owner's answers (replaces "6. Wait").** Do this after the 0.4.0 build (item 5)
  is green; 0.4.0 comes first.
  - **Q34 A:** 0.5 cleans only the "Safe" places.
  - **Q35 A, outside C:** the holding area is pre-selected and lives on a **fixed drive other than C:** (never a
    removable or network drive), so the space on C: really comes free. Moving to another drive is copy + delete:
    delete the original only after the copy is checked, skip and report locked files, survive a full target drive.
    If there is no such drive with enough room, pre-select the Recycle Bin and say why on screen (Project Lead's
    rule; the owner can change it). The user can still pick any of the three ways.
  - **Q36 A:** batches are kept 7 days; when Cetox opens it lists expired batches and removes them after one click.
  - **Q37 A:** the action log keeps full file paths, only on this PC, never in the report or any file in the repo.
  Update `docs/reviews/2026-12-10-plan-0.5.md` on `v0.5` (how each answer is built and tested), list anything still
  open under "Needs the owner", then start with the Recycle Bin and cross-drive move spike.

## 2026-12-10 (evening) — new design data

- [ ] **6. Wait: the 0.5 answers.** The Project Lead is taking your four 0.5 questions to the owner now (they will be
  Q34–Q37). Do not start 0.5 code until the answers are in this inbox.
- [ ] **5. Build the new look as version 0.4.0 (decision D-039; replaces "3. apply the chosen style").** The owner
  chose a look with Brand & Marketing directly. Q33 is settled. The spec is Brand's **glass look v3**:
  `docs/sessions/brand/glass/v3/README.md` on this branch. Read it fully; the pictures `app-glass-*.png`,
  `app-solid-*.png`, `about-*.png` and `icons-tiles.png` show the goal; `mockup/app.html` and `mockup/about.html`
  hold every value (the `--s-*` variables are the solid colours).
  - **Branch:** make `v0.4` from `v0.3.1` (it carries the held 0.3.1 fixes), merge `main` into it (D-039 and the
    team docs are there), bump to `0.4.0`. 0.3.1 is never published on its own.
  - **Colours:** new values for `Light.xaml` and `Dark.xaml` from the README's colour table (Light = sky-blue glass,
    Dark = **blue-slate** of version 1, not the brighter version 2 and not the grey). "Fine" and "Problem" colours
    stay as in 0.3.1; "Worth a look" in Dark becomes `#F7BA5E`. High contrast keeps Windows' own colours.
  - **Glass:** Mica behind the window via `DwmSetWindowAttribute(DWMWA_SYSTEMBACKDROP_TYPE, DWMSBT_MAINWINDOW)` on
    Windows 11 build 22621+; title bar and sidebar see-through over it; content and cards solid. Solid colours
    everywhere else: Windows 10, transparency effects off, battery saver, high contrast. Documented API only, no new
    library. The window keeps the system caption buttons, keyboard use and the screen-reader names it has now. How
    you make the title bar follow (extended frame or not) is your technical decision; write it in
    `docs/ARCHITECTURE.md`. Give the app a way to force solid (for example a `--solid` switch) so the UI test checks both.
  - **Logos (owner, firm):** light tile = app, taskbar, Start, title bar and installer icon (`icons/cetox.ico`, no
    outline) and the sidebar logo in **Dark**; dark tile = the sidebar logo in **Light**. About banner: the same rule
    at 150 px (`tile-*-1024.png`). High contrast: light tile on a dark contrast theme, dark tile on a light one.
    Remove the old flat coconut files and the 0.3.1 logo keys they used.
  - **About page:** the banner at the top (tile, "Cetox PC", the product sentence from `Texts.cs`, version pill), then
    the Updates card. **Keep everything About has today**, including the warning level and "Check free space when I
    sign in" (the mock-up leaves them out by mistake). New words go into `Texts.cs` only.
  - **Selected menu item:** soft fill, accent text and a short accent bar at the left, as in the mock-up.
  - **Files from the sessions branch:** take only the `.ico` and the PNGs you need, saved again so they carry no
    embedded data (the owner's source JPEG holds Google content credentials; it never goes to `main`).
  - **Checks:** add an automatic test that reads `Light.xaml` and `Dark.xaml` and fails if any text colour is below
    4.5:1 on the backgrounds it sits on (solid values). Axe stays strict. Screenshots of Overview and About, Light and
    Dark, glass and solid, into `docs/sessions/dev/previews/0.4/` here; put each next to Brand's mock-up and list
    the differences in your status. If something in the spec can't be built in WPF, say so instead of guessing.
  - **Release:** the full release loop, with a helper review on the frozen commit; a checklist of at most 5 steps in
    `docs/TESTING.md` (the four 0.3.1 steps can be merged into fewer); `CHANGELOG.md`, `docs/STATUS.md`, roadmap.
    **Do not publish:** stop when CI is green and report. The owner's yes comes through this inbox.
  - The branches `preview-glassy` and `preview-outline` are done with. Do not delete them; the Project Lead asks the
    owner about them.
  *Done:* `v0.4` green, previews pushed, differences and the checklist in your status.

## 2026-12-10

- [ ] **4. Plan 0.5, the first version that deletes (no code yet).** Read `docs/design/requirements.md`,
  `docs/design/roadmap.md` (0.5 row), the safety rules in `CLAUDE.md` (scan → report → approval → action, user chooses
  permanent / Recycle Bin / holding area, log every deletion, never fail silently, one elevation prompt per batch) and
  `docs/process/lessons-adopted.md`. Write `docs/reviews/2026-12-xx-plan-0.5.md` on a new branch `v0.5`: scope, design
  of the deletion path, how each safety rule is tested automatically, the checklist idea (0.5 ships alone, at most 5
  steps). Product questions under "Needs the owner" in your status, with a recommended option first.
  *Done:* the plan is pushed and listed in your status.
- [ ] **3. Hold 0.3.1, do not publish.** Branch `v0.3.1` is built and green (fixes from the owner's 0.3.0 test, coconut
  logo, colours from the logo). It waits for the owner's logo-style choice (Q33) and his yes. When the answer is in
  this inbox: apply the chosen style on `v0.3.1` (take it from the matching preview branch if glassy or outlined),
  update `CHANGELOG.md` and step 5 of the 0.3.1 checklist in `docs/TESTING.md`, get CI green, report. Never publish
  until the inbox says the owner said yes.
- [ ] **2. Screens of the three logo styles.** CI runs on `preview-glassy` and `preview-outline` were started by hand
  on 2026-12-10 and were still running at handover. Check them (`gh api .../actions/runs?branch=...`). If a run failed
  or hung, start it once more with the REST dispatch call (lesson L-13) and say so in your status. From each run's UI
  test log take the `SHOT dark-1-TabOverview.png` and `SHOT light-1-TabOverview.png` lines (base64), and stack Dark
  above Light, 900 px wide. Do the same for the latest green run of `v0.3.1` (the flat style). Save them on this
  branch as `docs/sessions/dev/previews/flat.png`, `glassy.png`, `outlined.png`. Look at each one and note in your
  status anything that looks wrong (unreadable text, logo hard to see, broken layout).
  *Done:* three pictures pushed, listed in your status with one line each. Brand & Marketing uses them for Q33.
- [ ] **1. Take over.** Read `CLAUDE.md`, `docs/HANDOVER.md`, `docs/STATUS.md`, `docs/PITFALLS.md`, then this
  folder's `README.md`. Check you can build Core locally (`dotnet build src/Cetox.Core`; WPF and tests build only in
  CI). Write your first `status.md`. Do not delete the preview branches or any other branch.

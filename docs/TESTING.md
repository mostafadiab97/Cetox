# Manual test checklist

At most 5 steps per version (owner's rule). Everything else is automatic (unit, Windows, performance, end-to-end and accessibility
tests in CI). Feedback by step number: "test 3 failed: …".

## Manual test checklist — v0.17.1 (at most 5 steps)

Every step works on a standard account. No step asks for an administrator.

1. **About** → **Check for updates** → **Update and restart**. *Expected:* "Version 0.17.1", and your settings are as before.
2. **Clean up** → **Look** → card **Check first** → **Embedded tool caches**. *Expected:* it says that example projects and your own changes inside the
   packages go too. (If you changed an example there, copy it elsewhere first.)
3. Close STM32CubeIDE and CubeMX, tick it, **Review**. *Expected:* **Holding area** is selected, without a warning about the number of files. Move it. This can take
   several minutes.
4. While it works: Task Manager → **Details** → `Cetox.exe` → **End task**. Start Cetox again. *Expected:* a line at the top of the window says that a cleaning was
   broken off and how many files are still held; **Holding area** shows them as **one** batch. (**End task** on Task Manager's first page only
   asks the window to close, and Cetox refuses that while it works. That is on purpose.)
5. **Restore** this batch and let it finish. *Expected:* everything is back, the holding area is empty, and STM32CubeIDE opens a project as before.

Tested automatically only: the warning when every copy of a file is ticked, leftover folders with a person's own data, "What grew", startup entries that are gone.

## Manual test checklist — v0.17.0 (at most 10 steps)

Every step works on a standard account. Windows asks for an administrator once, in step 8; without one, skip that step.

1. **About** → **Check for updates** → **Update and restart**. *Expected:* "Version 0.17.0", and your settings are as before.
2. **Space** → scan **Documents** → **Map**. *Expected:* bigger folders have bigger areas, with the same numbers as **List**. Click an area, then **Up**.
3. **Startup apps**. *Expected:* Store apps and scheduled tasks are listed too. Turn one app off in Task Manager, click on the Cetox window.
   *Expected:* Cetox shows it as off. Turn it on again.
4. **Clean up** → **Look** → card **Check first**. *Expected:* nothing is ticked; each place says what you lose and what to close first. Press **Tick all Safe
   places**. *Expected:* nothing under **Check first** is ticked. Take the ticks away again (✕ at the right).
5. Card **Your files** → tick **Old downloads** → **Review**. *Expected:* each old file has its own empty tick box, its size and its date. Tick one file you do
   not need, **holding area**, move it, **Back**, then **Restore**. *Expected:* the file is in Downloads again with its old date.
6. In one **Check first** place you use (for example a package cache), close its program, tick it, **Review**, **holding area**, move it. Start the program.
   *Expected:* it works, a little slower once. Then **Restore** or leave it.
7. Move **Temporary files** to the holding area and end Cetox in Task Manager while it works (too quick for that? skip this step). Start Cetox. *Expected:* a line at the top of the window, on
   every page, says that a cleaning was broken off and how many files are still held. **Restore** brings them back.
8. Tick a place under **Needs admin** → **Review**, say **Yes** at Windows' prompt. *Expected:* **Delete permanently** is offered but not selected, and the
   button is off until you select it. Press **Back**: nothing is deleted.
9. **Report** and **About** → **Copy diagnostic log**: look for names of your own folders. *Expected:* none (with **Hide file and folder names** ticked in the report).
10. Make the window narrow. *Expected:* on **Clean up** the cards **Ticked** and **Holding area** are equally high and nothing is cut off.

Tested automatically only: folders that cannot be read, a damaged settings file, the rule of an organization for the Recycle Bin, a shutdown during a cleaning.

Not tested at all: Narrator, Windows 10 on a real PC, classic Teams and Spotify themselves (the tests use made-up folders).

## Manual test checklist — v0.16.0 (at most 10 steps)

Every step works on a standard account. No step asks for an administrator.

1. **About** → **Check for updates** → **Update and restart**. *Expected:* "Version 0.16.0". This check is still the old, slow one. Then
   **Check for updates** again. *Expected:* "Checking…" at once, then "Cetox is up to date." within a few seconds.
2. Switch the internet off (flight mode), **Check for updates**. *Expected:* within 20 seconds it says that it could not check. Switch it on again.
3. **Windows status** → paste into the box at the top and press Enter:

   ```
   Something went wrong (error 0x80070005)
   ```

   *Expected:* "0x80070005: Access denied…" and what to do. Below, **Advice about memory and drives**: memory says "Not enough measured yet: 1 day
   of at least 5"; each built-in drive has a line that fits what you know about it.
4. Make the window as large as the screen. **Clean up** → **Look**. *Expected:* four cards at the top, the places of one category below, "Ticked" and "Holding area" at the right. Click each
   card once. *Expected:* only that category's places show; no sentence is cut off.
5. Card **Your files**: set **Duplicate files: list from** to **1 MB**, then **Look**; **Your files** stays open. Tick **Duplicate files**, **Review**. *Expected:* the review has the
   whole screen. In its rows, the small triangle opens and closes a folder, and the pin **Keep** makes that copy the one that stays. **Back**.
6. Press the ✕ beside "Duplicate files" at the right. Tick **Temporary files** (card **Safe to clean**) → **Review** → **holding area** → move them → **Back**.
   *Expected:* **Holding area** at the right shows this batch with its size and the days left. Press **Files** and **Show log** there: each opens at the left, and **Back to the places** returns.
7. Press **Restore**. *Expected:* a line at the right says how many files came back. Then
   **About** → **Copy diagnostic log** and paste it to the Project Lead: it says how long the log lines of steps 6 and 7 took.
8. Make the window as narrow as it goes. *Expected:* the two cards of the right side stand below the list; nothing is covered.
9. **Space** → scan **Documents**, select a folder. *Expected:* the button under the folder list says "Open" and that folder's name, and opens it.
10. **About** → under the heading **Space warnings**, tick **Check free space when I sign in**. In Task Manager → **Startup apps** turn "Cetox PC" off, then click
    on the Cetox window. *Expected:* the box on About is no longer ticked. Leave it as you like it.

In five days of use, look at the memory line of step 3 again: it then gives advice, with numbers.

Tested automatically only: a check that never answers, damaged settings, codes in many forms, advice for failing, full and unreadable drives.

Not tested at all: a really failing drive, a drive on hardware RAID or Storage Spaces (its line may say "could not be read"), Narrator,
Windows 10 on a real PC.

## Manual test checklist — v0.15.0 (at most 10 steps)

Every step works on a standard account. Windows asks for an administrator once, in step 7: press **No** there.

1. **Before updating:** **Windows status**, write down the line about the battery (skip this on a PC without one). Then **About** →
   **Check for updates** → **Update and restart**. *Expected:* "Version 0.15.0".
2. **Windows status**. *Expected:* the battery line is the same as in step 1 (one percent more or less is fine). It is read in a new way.
3. **About** → **Licences**. *Expected:* a text file opens, "Cetox PC uses the free libraries below".
4. **Clean up** → **Look**. *Expected:* it finishes, and **Duplicate files**, **Big old files** and **Old downloads** show about the same
   sizes as in 0.14.0. It should not be slower. Under **Temporary files** a line may say how many folders were left alone.
5. **Space** → scan your **Documents** folder, select a folder, **Open folder**. *Expected:* Explorer opens that folder.
6. **Report** → tick **Hide file and folder names**. *Expected:* no name of one of your own folders or files is left in the
   text; "Documents" and "Downloads" may stay. Read it once from top to bottom: anything you would not post is a bug.
7. **Clean up** → tick only **Windows' temporary files** → **Review**. *Expected:* the text says Windows asks only this once. At
   Windows' prompt press **No**. *Expected:* "You said no at Windows' prompt. Nothing was changed." and a note for IT.
8. In Explorer, copy a folder with a few files (more than 1 MB together) from Downloads into **Videos**. Not into Documents: that can
   be in OneDrive, and Cetox then shows "stays" or "never removed" for that copy, because it does not touch OneDrive. In Cetox:
   **Look**, tick only **Duplicate files**, **Review**. *Expected:* each copy is one row with "Show … files"; a click opens it, a second
   click closes it. The tick box and **Keep this one** work while it is closed. **Back**, then delete your copy in Explorer.
9. Tick only **Temporary files** → **Review** → **holding area** → move them → **Back**. **Restore**, and at once **Stop**. *Expected:* the
   button says "Stopping…" at once, then a line says how many came back. **Restore** again, then **Look**. *Expected:* Temporary
   files shows about as many files as before. Then **About** → **Copy diagnostic log** and paste it to the Project Lead: it now says
   where the time of a cleaning goes.
10. **About** → tick **Check free space when I sign in**. In Task Manager → **Startup apps** turn "Cetox.exe" off. Restart
   Cetox. *Expected:* the box on About is no longer ticked. Tick it: Task Manager shows it as on again (close and open Task
   Manager). Leave it as you like it.

Only with an administrator's password, so probably not for you: step 7 with **Yes**. The list appears; **Delete … for good** works
without a second prompt.

Tested automatically only: the administrator helper refuses files it did not list, a folder swapped for a link, a folder taken into
use, and gives up when nobody answers; update errors in plain words; the locked libraries and their licences.

Not tested at all: a real Windows prompt with **Yes**, a real battery (step 2 does it), why small files take long on the test PC (step 9 measures it), a OneDrive folder moved by a link, Narrator,
Windows 10 on a real PC.

## Manual test checklist — v0.14.0 (at most 10 steps)

Every step works on a standard account; none needs an administrator's password. If Windows ever asks for one, press
**No** and write down which step it was.

1. **About** → **Check for updates** → **Update and restart**. *Expected:* "Version 0.14.0". The page has "How Cetox works" with
   three steps, each on its own line, and **Holding area** as a heading of its own.
2. Move the Cetox window to your other display, make it smaller, close it, start it again. *Expected:* it opens there, in
   that size. Make it full-screen, close, start. *Expected:* full-screen again. (One display: move it into a corner.)
3. **Overview**. *Expected:* no card "How Cetox works" any more; "Start here: see what could be cleaned" instead. Press **Look
   now**. *Expected:* Clean up opens and measures.
4. When it has finished: **Tick all Safe places**. *Expected:* only places marked "Safe" are ticked. Press **Show selected** in
   the bar at the bottom and untick everything except **Temporary files**.
5. Press **Tab** until **Review** has the ring around it, then **Enter**. *Expected:* the list opens. Press **Esc**. *Expected:*
   back to the places, the tick is still there.
6. **Review** → **holding area** → move the files → **Back**. In **Holding area** press **Restore** and at once **Stop**.
   *Expected:* a line says how many came back and how many are still held (with few files it may finish first). Press
   **Restore** again. *Expected:* all are back.
7. Tick only **Temporary files** → **Review** → **Recycle Bin** → move them. *Expected:* the result says the space comes free
   when the Recycle Bin is emptied, and **Open the Recycle Bin** opens it.
8. In Explorer, copy one file of more than 10 MB (a video, an installer) from Downloads to Documents. In Cetox: **Look**, tick
   only **Duplicate files**, **Review**. *Expected:* the list shows your two copies and opens clearly faster than the look
   took for "Duplicate files". Tick nothing, **Back**, then delete your copy in Explorer.
9. **About** → tick **Check free space when I sign in**, choose 25 %. Then **Start** → your picture → **Sign out**, and sign in
   again. (Windows + L only locks the PC; nothing starts then. Reinstalling Cetox switches this check off.) Wait up to two
   minutes. *Expected:* if C: has less than 30 GB free, Cetox opens on the main display with a line on top saying why.
   Then **About** → **Copy diagnostic log** and paste it to the Project Lead: it now says which part of the wait was
   Windows' and which was Cetox's. Untick the box again if you do not want the check.

Tested automatically only: recovery after a crash and after a hard stop, partly read lists, long paths, short names, a
full holding drive, cloud-only files, other regions, install and going back to an older version; for the window: a display that
is gone, another resolution or scaling, closing it minimised, a damaged settings value.

Not tested at all: a real power cut, a real contrast theme, Narrator, Windows 10 on a real PC, two real displays with different
scaling (step 2 does it if yours differ).

Some tests change real settings of the PC that runs them and put them back (Windows animations, one startup entry, a
Notepad window): run the full test suite on CI or a spare PC.

## Manual test checklist — v0.13.0 (at most 10 steps)

Every step works on a standard account; none needs an administrator's password. If Windows ever asks for one, press
**No** and write down which step it was.

1. **About** → **Check for updates** → **Update and restart**. *Expected:* "Version 0.13.0". Press **Report on
   GitHub**. *Expected:* your browser opens the new-issue page of Cetox's repository; close it without posting.
2. **Overview**. *Expected:* a card "How Cetox works"; **Got it** hides it, also after a restart. Press **Help for this
   page** (bottom left) on two pages. *Expected:* a short text about that page; Esc closes it.
3. **Clean up** → **Look** → tick only **Temporary files**. *Expected:* the bar at the bottom starts and ends exactly
   where the cards do. Make the window narrow, then full screen. *Expected:* still in line.
4. **Windows status**. *Expected:* one line "Drive encryption (BitLocker) on …" for each fixed drive. To compare: in
   Explorer → **This PC**, an encrypted drive has a small padlock on its icon. Note which drives say **On**.
5. **Clean up** with only **Temporary files** ticked → **Review**. *Expected:* each row shows size, file name, then the
   folder in grey. If step 4 said C: **On** and D: **Off**: a coloured card with a warning sign above the choices says D:
   is not encrypted, and the holding area stays selected. If step 4 said anything else: no such card, and that is right.
6. Same review: move the files to the holding area. *Expected:* under "Done" first a card with what was moved (a tick,
   or "!" when some files were left alone), below it only the files left alone. Press **Back**.
7. Untick **Temporary files**, tick only **Big old files** → **Review**, and tick none of the files listed. *Expected:*
   the holding area's line says nothing about space. (No such files on this PC: skip.) Tick one file. *Expected:* the
   line now names the space; with C: **On** and D: **Off** the card appears and the Recycle Bin is selected. **Back**.
8. Close Cetox, start it, go straight to **Report**. *Expected:* after a moment it lists startup apps, the programs using
   the most memory, Windows status, "Memory: …" and the action log. Tick **Include the PC name**: a line "PC name: …"
   appears; untick it: gone.
9. **About** → tick **Check free space when I sign in**, set the level to 25 %, sign out and in. *Expected:* Cetox opens
   only if C: has less than 30 GB free (or less than 5 GB). If it opens, a line on top says why; press **Remind me in
   7 days**: it names the date. Untick the box again if you do not want the check.
10. With the files of step 6 still held: uninstall Cetox (Settings → Apps → Installed apps), install 0.13.0 again from
    Setup.exe, open **Clean up** → **Show log**. *Expected:* the removal of step 6 is still listed, and a line that the
    held batch was found again. **Restore** works.

Not tested by hand, because it needs an administrator's password: Windows' own temporary files, program leftovers, old
drivers, startup apps for everyone.

Tested automatically only: the low-space card leading to Clean up, folders on a network or substituted drive, Store-app
and saved-game folders never called leftovers, English numbers and dates on any region setting, the error sentence of
each action, Space at a small window, Startup and Running columns, the focus ring, the high-contrast colours; and the
data-safety fixes of the second review: the Recycle Bin takes only the listed file (a web page's "_files" folder stays),
Outlook's and Office's copies in the internet cache stay, a very large holding batch is refused before anything moves,
the ways follow what is ticked, a duplicate goes only when its twin is byte for byte the same, every file of a copied
folder is listed, a failed status reading says "could not be read", an update never installs at start by itself, results
are announced to screen readers.

Not tested at all: a real contrast theme, Narrator.

## Manual test checklist — v0.12.0 (at most 10 steps)

1. **About** → **Check for updates**. *Expected:* the notes of 0.12.0 are 7 short lines for users. **Update and
   restart**; then "Version 0.12.0" on **About**, and the About text says Cetox goes online only for the two things
   you allow.
2. **Overview**. *Expected:* no card says that something "comes later" or "in a later version".
3. **Clean up** → **Look**. *Expected:* **Recycle Bin**, **Old downloads** and any **Check first** place each say in
   one line why they have no tick box; **Open the Recycle Bin** and **Open Downloads** open them in Windows.
4. Scroll the list under the bar at the bottom, in **Light** and **Dark**. *Expected:* the bar is solid: no text of
   the list shows through it; its sides line up with the cards.
5. Tick **Windows temporary files** → **Review**. *Expected:* only "Delete permanently" is shown, with the sentence
   why; no choice without words. Press **Back**.
6. Hold a few of your own files (for example from **Big old files**, holding area). In **Held files** press **Show
   files**. *Expected:* each file listed; tick one → **Restore selected** → only that file is back, the others still
   held.
7. If C: is BitLocker-encrypted and D: is not: review some of your files again. *Expected:* a line says D: is not
   encrypted, and the Recycle Bin is pre-selected. (Skip if not so.)
8. With files still held: uninstall Cetox (Settings → Apps), install it again from Setup.exe, open **Clean up**.
   *Expected:* "Cetox found 1 held batch from an earlier installation"; the batch is listed and **Restore** works.
9. With Cetox open, start it again from the Start menu. *Expected:* the open window comes to the front; no second
   window.
10. **Clean up** → **Show log**. *Expected:* the restore of step 6 and the batch found again in step 8 are listed.

Tested automatically only: a completely full Windows drive (the reserve), an update pressed during a cleaning, a
drive that cannot be reached.

## Manual test checklist — v0.11.0 (at most 10 steps)

1. **About** → **Check for updates**. *Expected:* under the notes of 0.11.0 you see a few short lines for users (no
   "owner", no step numbers). This 0.10.0 window still has the old banner; the new one-line banner shows from the
   next update on. **Update and restart**. *Expected:* "Version 0.11.0" on **About**.
2. **Clean up** → **Look** → scroll to the very end. *Expected:* the bar floats like a card over the list; the last
   card is fully visible above it, nothing cut in half. Switch to **Dark** and look again.
3. Your step 4 again: the folder copied from Downloads into **Videos** → tick **Duplicate files** → **Review**.
   *Expected:* a line "Copied folder: 2 identical copies, N files …" with one line per copy; the Videos copy "stays"
   (it is in a main folder). Tell me N and whether it matches the files in the folder.
4. Press **Keep this one** on the Downloads copy, then tick the Videos copy. *Expected:* the summary says N files.
5. Choose the **holding area** (or Recycle Bin) and remove. *Expected:* "Copied folder …: N of N files removed, and …
   empty folders." The folder is gone from Videos; the one in Downloads is untouched.
6. Restore it (holding area: the batch's **Undo**; Recycle Bin: Windows' **Restore**). *Expected:* the folder is back
   in Videos with all its files and sub-folders.
7. **About** → **Copy diagnostic log**, paste into Notepad. *Expected:* lines of today's look and removal; no user
   name, no PC name; paths like %USERPROFILE%\Videos\…\(.jpg file).
8. Light look: the secondary buttons (for example **Look again**) have a clearly visible border; bars on **Overview**
   and **Space** are a deeper blue.

## Manual test checklist — v0.10.0 (at most 10 steps)

1. **About** → **Check for updates** → **Update and restart**. *Expected:* "Version 0.10.0" on **About**.
2. **Clean up** → **Look**. *Expected:* a bar at the bottom shows "Nothing selected yet"; it stays while you scroll.
   Tick two places far apart. *Expected:* the bar says "2 selected · …"; **Review** in the bar works without
   scrolling up.
3. In Review press **Back**. *Expected:* the list is where you left it, with the same two ticks. **Show selected** →
   **Untick** on one. *Expected:* it is unticked in the list too.
4. Repeat your step 12 (a folder copied from Downloads into Documents, **Duplicate files** → **Review**, **Keep this
   one** on a Downloads copy). *Expected:* the Documents copy gets a tick box, or its line says "never removed: in
   OneDrive …" if your Documents folder is in OneDrive. Tell me which one you saw. Press **Back**.
5. **Possible leftovers of removed programs** (after **Look**). *Expected:* either it lists folders to choose, or it
   is not in the list at all (nothing found) — never a section with nothing in it. If it says Cetox could not look
   inside, tell me.
6. **Windows settings** → **Animation effects** → **Turn off**, then minimise a window. *Expected:* it drops to the
   taskbar at once instead of sliding; menus open without fading. **Undo**. *Expected:* sliding again.
7. On your **standard account**: tick **Windows temporary files** → **Review**. *Expected:* Windows asks for an
   administrator's name and password. Press **No**. *Expected:* "Nothing was changed" and the note for IT with **Copy
   report**.
8. Same as step 7 on the **administrator account** (or type an administrator's password on yours) and press **Yes**
   twice. *Expected:* the list, then "Deleted: …".
9. **Report** → tick **Hide file names** → **Save as PDF**. Open the PDF. *Expected:* a cover with the coconut and the
   summary, contents whose lines jump to each chapter, page numbers at the bottom; no file names and no user name.
10. Same PDF: the bookmarks panel of your PDF reader lists every chapter.

## Manual test checklist — v0.9.0 (0.6–0.9 together, D-046; at most 20 steps, grouped by part)

Updates (3 steps)

1. In Cetox 0.5.1: **About** → **Check for updates**. *Expected:* it says 0.9.0 is available and shows what is new;
   nothing is downloaded yet.
2. Press **Update and restart**. *Expected:* Cetox downloads, restarts as 0.9.0 ("Version 0.9.0" on **About**).
3. **About** → **Check for updates** again. *Expected:* "Cetox is up to date."; no offer to install anything.

Your 0.5.1 notes (3 steps)

4. **Clean up** → **Show log**. *Expected:* the log scrolls, and **Copy log** copies it (paste it into Notepad).
5. Move the mouse over empty space, then over buttons and tick boxes. *Expected:* the arrow over empty space, the hand
   only over things you can click.
6. Clean **Temporary files** again (holding area). *Expected:* no "Windows refused" lines for long paths; files already
   gone say "already gone".

Startup and background (4 steps)

7. **Startup apps**: tick one app of yours → **Turn off at startup**. *Expected:* its state says off; Windows' own
   Settings → Apps → Startup shows it off too.
8. **Undo**. *Expected:* it is on again, in Cetox and in Windows' Settings.
9. Open Notepad. **Running apps** → **Close** on Notepad. *Expected:* Notepad closes as if you clicked its X (an app
   with unsaved work asks you, as usual; Cetox never forces an app closed).
10. Press **Start again** in Cetox. *Expected:* Notepad opens again.

Deeper cleanup (4 steps)

11. Put a copy of a big file (10 MB or more) from **Documents** into **Downloads**. **Clean up** → **Look** → tick
    **Duplicates** → **Review**. *Expected:* the copy in Documents says "stays"; nothing is ticked.
12. Press **Keep this one** on the Downloads copy, then tick the Documents copy. *Expected:* now the Downloads copy
    stays and only the Documents copy is offered. Press **Back** without removing anything (or remove and restore it
    from the holding area).
13. If **Possible leftovers of removed programs** shows anything: tick it → **Review**. *Expected:* each folder has one tick box
    for all its files; **Delete permanently** cannot be chosen. Press **Back**.
14. Tick **Temporary files** while a tool you use is open (for example a browser). *Expected:* its temp sub-folder is
    not in the list.

Admin (3 steps)

15. Tick **Windows temporary files** → **Review**. *Expected:* Windows' own prompt (Yes/No) appears; after **Yes** the
    list shows files; only **Delete permanently** can be chosen. Press the action button and **Yes** again.
    *Expected:* "Deleted: …".
16. If **Old drivers** shows anything: tick it → **Review**, tick one driver → remove (Windows asks). *Expected:*
    "Deleted: 1" (or "Windows asks for a restart…"); Settings and devices keep working after a restart.
17. Tick **Windows temporary files** → **Review**, and at Windows' prompt press **No**. *Expected:* "You said no at
    Windows' prompt. Nothing was changed."

Windows settings (3 steps)

18. **Windows settings** (new page in the menu). *Expected:* four cards: Animation effects, Tips and suggestions,
    Power mode (with the mode Windows uses now), Apps working in the background.
19. **Animation effects** → **Turn off**. *Expected:* windows open without animation; **Undo** turns them back on.
20. **Power mode** → **Open Windows' power settings**. *Expected:* Windows' own Power page opens.

## Manual test checklist — v0.5.1 (crash fix and the notes of the 0.5.0 test; at most 5 steps)

1. In Cetox 0.5.0: **About** → **Check for updates** → **Update and restart**. *Expected:* Cetox restarts as 0.5.1
   ("Version 0.5.1" on **About**).
2. **Clean up**. *Expected:* the **Holding area** is at the top of the page (with the keyboard, Tab now reaches it
   before **Look**). Move the mouse slowly over empty parts of
   the page, the tick boxes, the buttons and the holding area. *Expected:* the normal arrow everywhere, never the hand.
3. Your step 9 again: tick **Temporary files**, **Review**, move them to the holding area, **Back**; in the **Holding
   area**, press **Restore** on that batch, then hold them again and press **Remove now** → **Remove for good**.
   *Expected:* the progress line counts up each time, the result line says "Restored: …" and then "Removed for good:
   …", and Cetox stays open.
4. **Show log**. *Expected:* each line that has files not done says why, e.g. "in use by another program 1,234".
5. Close Cetox and open it again. *Expected:* no message that Cetox closed unexpectedly (there was no crash).

## Manual test checklist — v0.5.0 (safe cleaning and the 0.4.0 look notes; grouped release, at most 10 steps, D-045)

Look (3 steps)

1. In Cetox 0.4.0: **About** → **Check for updates** → **Update and restart**. *Expected:* Cetox restarts as 0.5.0;
   **About** shows the coconut, "Cetox PC", "Feeling C sick? Cetox." and "Version 0.5.0". The title bar shows the
   coconut; the taskbar and Alt+Tab still show the white tile.
2. Leave **Colour mode** (bottom of the menu) on **System** and switch Windows between light and dark (Settings →
   Personalization → Colors → Choose your mode) while Cetox is open. *Expected:* Cetox repaints at once, no restart;
   the coconut in the menu and title bar turns blue in Light and glowing in Dark.
3. Pick **Dark** in Cetox, close it and open it again, then pick **System**. *Expected:* Dark stays after the restart;
   System follows Windows again.

Safe cleaning (7 steps)

4. **Clean up** → **Look**. Tick **Temporary files** and the cache of a browser you use → **Review…**. *Expected:*
   every file listed with its size; the holding area on another drive is pre-selected (on a PC with one drive: the
   Recycle Bin, with the reason); **Save list as text…** saves the list.
5. Keep that browser open and press **Move … to the holding area on …**. *Expected:* a result with the files moved,
   "In use by another program, left alone: …" for the files the browser is using, and how much more free space C:
   has; the browser keeps working. **Show which** lists the files left alone and why.
6. Press **Restore this batch**. *Expected:* "Restored: …"; open the folder of one restored file in Explorer: it is
   there.
7. **Back** (Cetox looks again). Tick **Thumbnails** → **Review…** → choose **Recycle Bin** → act. *Expected:* the
   thumbnails appear in Windows' Recycle Bin.
8. Again: tick **Temporary files** → **Review…** → choose **Delete permanently**. *Expected:* the button says "Delete …
   permanently"; the result says "Deleted: …".
9. Hold one more batch (any Safe place → holding area). In **Holding area** press **Remove now**. *Expected:* Cetox
   asks "Remove … for good?"; **Keep** changes nothing; **Remove now** → **Remove for good** removes it from the list.
10. **Show log**. *Expected:* one line for each thing done in steps 5–9 (holding area, restored, Recycle Bin, deleted,
    removed), newest first.

## Earlier — v0.4.0 checklist (new look, with the 0.3.1 fixes)

1. In Cetox 0.3.0: **About** → **Check for updates** → **Update and restart**. *Expected:* Cetox restarts as 0.4.0;
   **About** starts with a big coconut (no tile, no box around it), "Cetox PC" and "Version 0.4.0"; below it Updates
   and the space warnings.
2. In Windows dark mode, look at Cetox, the taskbar and the Start menu entry; then switch Windows to light mode
   (Settings → Personalization → Colors → Choose your mode) and start Cetox again. *Expected:* the light tile as the
   icon everywhere; Dark is blue-slate with the light tile in the sidebar and the glowing coconut on About; Light is
   sky-blue with the dark tile and the blue coconut.
   The whole window looks like frosted glass over soft blue clouds (menu, page and cards), the same whatever your
   wallpaper. All text easy to read in both.
3. Turn off Settings → Personalization → Colors → **Transparency effects** while Cetox is open. *Expected:* the window
   turns solid at once, same colours; turn it back on and the glass returns.
4. On **About**, set the warning level above your C: (for example 25 %), then open **Overview** without pressing
   anything else. *Expected:* C: already shows "Below your warning level of 25 %". Set it back.
5. On **Space**, scan C:, copy a big file into Downloads, scan again; then **Report**. *Expected:* "Today: … free"
   under "Free space on C:" shows less free space after the second scan; the report says "What could be cleaned:
   not looked at since Cetox was opened" until you press **Look** on **Clean up**.

## Not published — v0.3.1 checklist (merged into 0.4.0 above)

1. In Cetox 0.3.0: **About** → **Check for updates** → **Update and restart**. *Expected:* About shows 0.3.1.
2. On **About**, set the warning level above your C: (for example 25 %), then open **Overview** without pressing
   anything else. *Expected:* C: already shows "Below your warning level of 25 %". Set it back.
3. On **Space**, scan C:, copy a big file into Downloads, scan again. *Expected:* the line "Today: … free" under
   "Free space on C:" shows less free space after the second scan.
4. Close and reopen Cetox, open **Report** without pressing **Look** on Clean up. *Expected:* the line "What could be
   cleaned: not looked at since Cetox was opened". Then **Clean up** → **Look**, back to **Report**: the sizes are listed.
5. Look at the taskbar, the Start menu entry and the window in Windows dark mode, then switch Windows to light mode
   (Settings → Personalization → Colors → Choose your mode) and start Cetox again. *Expected:* the dark coconut as the
   icon everywhere; in dark mode navy and cyan with the dark coconut in the sidebar; in light mode pale blue-grey and
   navy with the light coconut. All text easy to read in both.

## Previous checklist — v0.3.0 (grouped release 0.3 + 0.4, up to 10 steps, D-033)

1. In Cetox 0.2.0: **About** → **Check for updates** → **Update and restart** in the bar at the top. *Expected:*
   Cetox restarts as 0.3.0; the menu has a new **Clean up** page.
2. Open **Clean up** and press **Look** (a few minutes is normal; duplicates take longest). *Expected:* the line under
   the buttons names each place as it is looked at, then "Looked at … Nothing was changed."; four totals (safe, check
   first, your files, needs IT) and cards per group, each row with size, risk in words and "If removed: …".
3. Check two rows against Windows: the **Recycle Bin** size against the Recycle Bin's own properties, and one browser
   cache you use. *Expected:* close to what Windows shows; passwords, sign-ins and history are not listed anywhere.
4. Look at **Your files** (old downloads, big old files, duplicates). *Expected:* the paths listed are yours and make
   sense; a duplicate set lists the same file twice in different places. Nothing was moved or deleted.
5. On **Overview**: *Expected:* if the safe total is 1 GB or more, a card "About … could be cleaned safely"; your
   drives as before.
6. On **About**, set **Warn me when a drive has less free space than** to a level above your C: (for example 25 %).
   *Expected:* the Overview at once shows C: as worth a look with "Below your warning level of 25 %". Set it back.
7. Tick **Check free space when I sign in**, open **Startup apps**. *Expected:* "Cetox PC space check" is listed.
   Sign out and in once: with a level above your C:, Cetox opens by itself; otherwise it stays closed. Untick it.
8. On **Space**, scan C: twice (copy a big file into Downloads between the two scans if you like). *Expected:* a card
   "Free space on C:, last 30 days" (fills from the second day) and "What grew since the scan of …" naming the folder.
9. On **Windows status**. *Expected:* disk errors now say which disk; Store app updates that failed show as Fine
   ("A Store app update failed …"); the sign-in line reads "The work account's sign-in key could not be used …".
10. On **Report**, tick **Hide file names**, **Copy report**, paste it into the chat. *Expected:* a section "What could
    be cleaned" with sizes; your files shown as "(.iso file)" and similar; no company, PC or user name.

## Where things are

- Cetox is installed in `%LOCALAPPDATA%\Cetox`. Its settings are in `%APPDATA%\Cetox\settings.json`.
- On this PC only, in `%LOCALAPPDATA%\Cetox`: the action log (every file removed, held, restored), the diagnostic
  log (7 days), the crash log, the space history and the holding lists.
- Held files are in `<drive>:\Cetox Holding\<account>\<batch>` on the drive you chose, with a copy of their list
  beside them. Uninstalling Cetox leaves them there; a reinstalled Cetox finds them again (D-061).
- Remove Cetox with Settings → Apps → Installed apps → Cetox PC → Uninstall. The diagnostic log, the
  crash log and the space history go with it. Settings, held files and a copy of the action log
  (`%LOCALAPPDATA%\Cetox history`) stay, so a reinstalled Cetox still shows what it did; delete that folder to remove
  it too.

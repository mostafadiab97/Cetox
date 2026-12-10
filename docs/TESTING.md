# Manual test checklist

At most 5 steps per version (owner's rule). Everything else is automatic (unit, Windows, performance, end-to-end and accessibility
tests in CI). Feedback by step number: "test 3 failed: …".

## Manual test checklist — v0.3.0 (grouped release 0.3 + 0.4, up to 10 steps, D-033)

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

## Previous checklist — v0.2.0

1. Cetox should offer the update itself: open Cetox 0.1.0, go to **About** and press **Check for updates**, then
   **Update and restart** in the bar at the top. *Expected:* Cetox restarts as 0.2.0 with the new look (left menu, cards); light or dark
   follows your Windows setting (Settings → Personalization → Colors → app mode). If no update is offered, install
   **Cetox-win-Setup.exe** from `https://github.com/<owner>/cetox/releases/tag/v0.2.0` instead.
2. Look at **Overview**. *Expected:* "Worth a look" shows at most three cards (a drive under 10 % free, many startup
   apps, a Windows status card after a few seconds); the four tiles and the drive bars match the PC.
3. Open **Windows status** and wait a few seconds. *Expected:* security, updates, disks/battery/devices, sign-in and
   recorded problems, each line with Fine / Worth a look / Problem / Not known in words. If the TPM error you saw
   (0x80090027) happened in the last 14 days, it appears with its error code. Then press **Check network**.
4. On **Space**, scan C:, then press **Scan** a second time. *Expected:* the second scan runs (0.1.0 bug); the summary
   line can be selected and copied; the folder list opens at the top with bars.
5. On **Report**, tick **Hide file names**, press **Copy report** and paste it into the chat; then **Run self-test**
   and **Copy self-test results**. *Expected:* the report starts with a summary of what needs attention, file names
   show as "(.mp4 file)" and similar, no company, PC or user name appears; each button copies only its own text.

## Where things are

- Cetox is installed in `%LOCALAPPDATA%\Cetox` and keeps its one setting in `%APPDATA%\Cetox\settings.json`.
  It writes no logs. Remove it with Settings → Apps → Installed apps → Cetox PC → Uninstall.

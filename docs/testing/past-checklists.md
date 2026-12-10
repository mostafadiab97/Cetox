# Past checklists

Older manual checklists, newest first.

## Checklist — v0.2.0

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

## v0.1.0

1. Open `https://github.com/<owner>/cetox/releases/tag/v0.1.0` and download **Cetox-win-Setup.exe** under "Assets",
   then run it. *Expected:* Cetox PC installs into your user folder without asking for admin rights and opens. Windows
   may show **"Windows protected your PC"**: **More info** → **Run anyway**. Note any antivirus or policy message word for word.
2. Answer the question at the top ("check for new versions when it starts?"), then look at **Overview**.
   *Expected:* the same Windows edition, version and build as Settings → System → About; free space per drive close
   to Settings → System → Storage. A drive under 10 % free shows a warning.
3. Press **See what fills C:** and wait for the scan (a few minutes is normal). *Expected:* the biggest folders and
   files of C: appear; folders you may not open are counted, not an error. Press **Stop** once on a second scan:
   it stops and says the sizes cover only what was scanned.
4. Open **Startup apps** and **Running apps**. *Expected:* the startup list matches Task Manager → Startup apps
   (Store apps are not listed yet); the running list shows the programs using the most memory.
5. On **Report**, press **Run self-test**, then **Copy report** and paste it into the chat. On **About**, press
   **Check for updates**. *Expected:* every self-test line passes; the report shows your user folder as
   %USERPROFILE% and holds no PC or user name; the update check says you have the newest version.

## v0.0.1 (smoke test)


1. Open the release page `https://github.com/<owner>/Cetox/releases/tag/v0.0.1`
   and download **Cetox-0.0.1-win-x64.zip** under "Assets".
   *Expected:* the download finishes. Note any warning from the browser or the antivirus, word for word.
2. Right-click the zip → **Extract All…** → choose a folder inside your user folder, for example `Documents\Cetox`.
   *Expected:* a folder `Cetox` with `Cetox.exe` and other files. Note any antivirus message.
3. Double-click `Cetox.exe`.
   *Expected:* the "Cetox smoke test" window opens. Windows may first show **"Windows protected your PC"**: press
   **More info** → **Run anyway**. If a policy blocks it, note the exact message and stop here.
4. Compare the window with Settings → System → About and Settings → System → Storage.
   *Expected:* the same edition, version and build as Settings, and free space on C: close to what Storage
   shows (Cetox counts 1 GB as 1024 MB, like Explorer).
5. Press **Copy results** and paste the text into the chat.
   *Expected:* the text pastes, and it contains no PC name and no user name.



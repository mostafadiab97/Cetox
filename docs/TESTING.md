# Manual test checklist

At most 5 steps per version (owner's rule). Everything else is automatic (unit tests and the end-to-end report run in
CI). Feedback by step number: "test 3 failed: …".

## Manual test checklist — v0.0.1 (smoke test)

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

## Where things are

- Cetox 0.0.1 writes nothing on the PC: no settings, no logs. Closing the window and deleting the folder removes it.

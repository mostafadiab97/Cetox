# Architecture

Cetox PC is one Windows desktop program in three layers. Each layer may only use the layers below it.

| Layer | Project | What it holds | May use |
| --- | --- | --- | --- |
| Window | `src/Cetox.App` (WPF) | Pages, theme (`Theme/`), command line, updater (Velopack) | Windows, Core |
| Windows readers | `src/Cetox.Windows` | Registry, drives, startup list, running processes, Windows status (WMI, event logs, TPM, join), opt-in network check, settings file, self-test | Core |
| Core | `src/Cetox.Core` (net10.0) | Space scanner, report builder, Overview findings, status rules (`Status/`), Windows support dates, startup/usage calculations, size format, all screen texts | .NET only |

Rule of thumb: anything that can be tested without Windows lives in Core and has unit tests there.

## Main parts

- **Space scanner** (`Core/Space/SpaceScanner.cs`): walks a folder with an explicit stack, never follows junctions or
  symbolic links, counts unreadable folders and goes on, counts cloud-only (OneDrive) files apart, keeps the 100
  biggest files, adds sizes up from the leaves. Stopping marks the result incomplete.
- **Report** (`Core/Reports/HealthReport.cs`): plain text for a chat or a ticket. The user folder is shown as
  `%USERPROFILE%` (`PathPrivacy`); no PC name, no user name.
- **Startup** (`Windows/StartupProbe.cs`): Run keys of the user and the PC (64- and 32-bit) and both Startup folders;
  on/off from `StartupApproved`. Store apps and scheduled tasks are not listed yet.
- **Running apps** (`Windows/ProcessProbe.cs`): two samples one second apart, grouped by program; memory is private memory.
- **Settings** (`Windows/AppSettings.cs`): `%APPDATA%\Cetox\settings.json`, written atomically (temp file, then rename),
  unknown keys kept, a broken file set aside instead of lost.
- **Updates** (`App/Updater.cs`): Velopack, from the GitHub releases of the repository CI names at build time. Asks
  once at first start whether to check at start; never updates without a click. Velopack keeps its own log and
  packages under `%LOCALAPPDATA%\Cetox`; they stay on the PC and are never part of the report. Updates are not
  code-signed yet, so their integrity rests on the GitHub account.
- **Texts** (`Core/Texts.cs`): every word on screen, one `TextSet` per language (English now, Arabic later).
- **Theme** (`App/Theme/`): `Tokens.xaml` (sizes, spacing, fonts, icons), `Styles.xaml` (how every element looks),
  and one colour file per mode (`Light`, `Dark`, `HighContrast`, same keys, checked by a test). Windows' app mode picks
  light or dark; high contrast always wins; `--theme light|dark` forces one (tests). Pages never write a colour.
- **Glass** (`App/Glass.cs`, rule in `Core/Look/GlassRule.cs`, D-039): the window keeps **Windows' own title bar**
  (caption buttons, snap, keyboard and screen-reader names stay Windows' own; no custom chrome). With glass on, Cetox
  sets the documented DWM attributes: system backdrop `DWMSBT_MAINWINDOW` (Mica), dark title text in Dark
  (`DWMWA_USE_IMMERSIVE_DARK_MODE`), and extends the frame into the whole window (`DwmExtendFrameIntoClientArea`,
  -1) with a transparent WPF background, so Mica shows behind the title bar and through the see-through sidebar
  brush (`SidebarGlass`); pages and cards stay solid. Glass is on only on Windows 11 build 22621+, with transparency
  effects on, battery saver off, no high contrast and no `--solid`. Otherwise everything is solid and, on Windows 11,
  the title bar takes the solid sidebar colour (`DWMWA_CAPTION_COLOR`). The choice is made again when Windows sends a
  settings, power or composition change. The window's UI Automation item status says `glass` or `solid` (UI test).
  Why not an extended custom title bar: it would need our own caption buttons and hit-testing, which loses Windows'
  snap layouts and costs accessibility work for no visible gain, since Mica already reaches the system title bar.
- **Overview findings** (`Core/Overview/Findings.cs`): at most three "Worth a look" cards, most serious first, facts only.
- **Windows status** (`Core/Status/`, `Windows/StatusProbe.cs`): facts read without admin rights (null = not known),
  turned into lines by pure rules (tested without Windows). Recorded problems: a short list of event-log entries that
  mean a real problem, grouped, with error codes; never the raw message (it can hold names). Lines that name the
  company (domain, organisation, VPN) are marked private and reports leave their text out.
- **Network** (`Windows/NetworkProbe.cs`): opt-in; one name lookup and Microsoft's connectivity test page.
- **Cleanup** (`Core/Cleanup/`, `Windows/CleanupProbe.cs`): a catalog of places (paths with tokens and "*"), each with
  a group and a risk level; measured like the space scanner (no links followed, cloud-only files skipped). Special
  readers: Recycle Bin, OneDrive local copies, old downloads, big old files, duplicates (size → hash of 64 KB → hash
  of the file), possible leftovers. 0.3 only measures.
- **Space history** (`Core/Watch/`, `Windows/HistoryStore.cs`): `%APPDATA%\Cetox\history.json` (format version 1):
  one free-space point per drive per day (400 days) and folder sizes of the last 10 finished scans per folder.
  `--watch` (opt-in, one HKCU Run value) records and opens the window only below the user's warning level.

## Tests

| Kind | Where | Runs |
| --- | --- | --- |
| Unit | `tests/Cetox.Core.Tests` | every push |
| Windows readers, settings, self-test | `tests/Cetox.Windows.Tests` | every push (Windows runner) |
| Performance (50,000 generated files) | `PerformanceTests.cs`, `Category=Performance` | every push, alone |
| End to end: report and self-test of the published exe | `ci.yml` | every push |
| Pages in light and dark, glass and `--solid`, screenshots, accessibility (Axe.Windows fails the build), behaviour checks | `tests/Cetox.UiTests` | every push |
| Text contrast of the colour files (4.5 : 1, see-through colours composited, gradients at every stop) | `LookTests.cs` | every push |
| Real drive scan (C:\ of the runner, ~1.2 M files) | `ci.yml` | main and manual runs |

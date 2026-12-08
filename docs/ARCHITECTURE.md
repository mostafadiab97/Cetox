# Architecture

Cetox PC is one Windows desktop program in three layers. Each layer may only use the layers below it.

| Layer | Project | What it holds | May use |
| --- | --- | --- | --- |
| Window | `src/Cetox.App` (WPF) | Pages, theme, command line, updater (Velopack) | Windows, Core |
| Windows readers | `src/Cetox.Windows` | Registry, drives, startup list, running processes, settings file, self-test | Core |
| Core | `src/Cetox.Core` (net10.0) | Space scanner, report builder, startup/usage calculations, size format, all screen texts | .NET only |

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
- **Theme** (`App/Theme.xaml`, `ThemeHighContrast.xaml`): every colour and size; the high-contrast file is used when
  Windows high contrast is on.

## Tests

| Kind | Where | Runs |
| --- | --- | --- |
| Unit | `tests/Cetox.Core.Tests` | every push |
| Windows readers, settings, self-test | `tests/Cetox.Windows.Tests` | every push (Windows runner) |
| Performance (50,000 generated files) | `PerformanceTests.cs`, `Category=Performance` | every push, alone |
| End to end: report and self-test of the published exe | `ci.yml` | every push |
| Pages, screenshots, accessibility (Axe.Windows fails the build) | `tests/Cetox.UiTests` | every push |
| Real drive scan (C:\ of the runner, ~1.2 M files) | `ci.yml` | main and manual runs |

# Pitfalls

Every mistake that cost time, by area, with the fix. Read the area's entries before changing it. Lessons from the
owner's earlier project: `docs/process/lessons-adopted.md`.

## Build

- **NETSDK1135 "SupportedOSPlatformVersion … cannot be higher than TargetPlatformVersion 7.0"** (0.0.1): with
  `net10.0-windows` the target platform version defaults to 7.0, so a `SupportedOSPlatformVersion` of Windows 10 fails.
  Fix: put the Windows version in the target framework, `net10.0-windows10.0.17763.0`.
- **The cloud container cannot reach NuGet**: WPF and test projects build only on the Windows runner. Check core logic
  locally with `dotnet build src/Cetox.Core`, and a throwaway console project if needed.

- **Changing a library's version** (0.15.0): the build restores exactly what `packages.lock.json` says. Change the version
  in the project file and push; the build fails with NU1004 and prints new lock files as `LOCK <file> <base64>` lines in the
  log. Look at the difference, put them into the repository, push again.
- **`TargetFramework` with a Windows version ships a Microsoft bridge library** (`Microsoft.Windows.SDK.NET`) under the
  Windows SDK licence, whether or not it is used. It is switched off in `Directory.Build.props`; `global::Windows.*` calls
  therefore do not compile. Use the classic Windows calls.
- **A search that filters out a folder name also hides its files** (0.15.0): `grep … | grep -v Cetox.Windows` hid the one use of
  that bridge, because the filter matched the path. The build found it.

- **A test that passes says nothing about the rule it should guard** (0.15.0): after a new safety rule, add its fault to
  `tools/break-rules.mjs` and see a test fail. Core faults run in the cloud session, Windows ones with the workflow "ci", "faults" ticked.

## Windows facts

- **Windows 11 reports "Windows 10 …" as ProductName** in the registry. Build 22000 or later is Windows 11
  (`WindowsNaming.FriendlyName`, tested).

## A restyled TabControl hides its pages from screen readers (0.2)
WPF exposes the selected page to UI Automation only through a ContentPresenter named `PART_SelectedContentHost`. A
custom TabControl template without that name still draws the page, but screen readers, FlaUI and Axe.Windows see an
empty tab; the accessibility check then passes because it sees nothing. Keep the name in `NavTabControl`.

## A text replacement that silently did nothing (0.2)
A scripted edit of `Texts.cs` used `str.replace` without checking that the old text was found; one sentence kept its
old wording and only the owner's report showed it. Every scripted replacement asserts that it matched.

## The CI runner's disk is sometimes very slow (0.3)
On 2026-12-10 the same scan of C:\Program Files took 2 seconds in one run and more than 5 minutes in the next (also
headless, so not a window problem). The page test now scans C:\Program Files\dotnet. A slow scan on CI is not by
itself a Cetox bug; compare with the other run of the same job before chasing it.

## A control inside a tab control's template is hidden from screen readers (0.5)
The colour mode switch was first placed inside the menu's TabControl template. UI Automation exposes only the tab
items from there, so the UI test (and a screen reader) could not find it, and Axe.Windows did not complain because it
never saw it. Anything the user must reach goes in the window itself, not into the tab control's template.

## A tick box changed by keyboard or screen reader does not raise Click (0.5)
WPF raises `Click` for a mouse click, but a toggle through UI Automation (screen readers, FlaUI) only changes
`IsChecked`. Listen to `Checked`/`Unchecked` for anything that must follow the tick.

## The Recycle Bin can turn a delete into a permanent one (0.5)
A file larger than the bin, a bin that is full or switched off makes Windows delete for good. Cetox checks the room
first (the bin's size from its settings, else a cautious 5 % of the drive) and always passes `FOF_WANTNUKEWARNING`, so
Windows asks before any permanent delete instead of doing it silently.

## Compiling in the cloud session (0.5)
The cloud session cannot reach NuGet or dot.net, but Ubuntu's own archive offers `dotnet-sdk-10.0`. Cetox.Core has no
packages, so it builds there, and its tests run against a small local stand-in for xUnit kept outside the repository.
WPF and the Windows probes (NuGet packages) still build only on the Windows runner. The stand-in does not run the
xUnit analyzers: CI still catches rules like "use Assert.Single".


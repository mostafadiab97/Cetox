# Pitfalls

Every mistake that cost time, by area, with the fix. Read the area's entries before changing it. Lessons from the
owner's earlier project: `docs/process/lessons-adopted.md`.

## Build

- **NETSDK1135 "SupportedOSPlatformVersion … cannot be higher than TargetPlatformVersion 7.0"** (0.0.1): with
  `net10.0-windows` the target platform version defaults to 7.0, so a `SupportedOSPlatformVersion` of Windows 10 fails.
  Fix: put the Windows version in the target framework, `net10.0-windows10.0.17763.0`.
- **The cloud container cannot reach NuGet**: WPF and test projects build only on the Windows runner. Check core logic
  locally with `dotnet build src/Cetox.Core`, and a throwaway console project if needed.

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

# Cold code review — Cetox 0.2 (branch v0.2, c85bbdc)

Base: the tag `v0.1.0` does not exist in this clone, so the diff is from commit e8fa189 ("Version 0.1.0") to c85bbdc
(src, tests, .github). `.github/workflows/ci.yml` has no changes in that range. `dotnet build src/Cetox.Core`: 0 errors.
WPF, Windows probes and tests were not run (they need the Windows runner).

## Findings, worst first

1. **Medium-high: "Last update installed" is almost always today, so the 45-day check never fires.**
   `src/Cetox.Windows/StatusProbe.cs:125-133` takes the newest *successful install* in the Windows Update history.
   Microsoft Defender security-intelligence updates (KB2267602) install through Windows Update several times a day and
   count as installs. A PC whose cumulative updates have failed for months still shows "today". Only 50 entries are
   read, and that is about two weeks of definition updates, so even an older OS update would be missed.
   Fix: skip titles with `KB2267602` / "Security Intelligence" / "Definition" (or skip by category) and read more
   history (e.g. 500). Or use the newest `Win32_QuickFixEngineering` date only.

2. **Medium: error codes never reach the copied report, though the advice says "copy the report to IT; the error code helps them".**
   `RecordedProblems.ToCheck` (`src/Cetox.Core/Status/RecordedProblems.cs:180-182`) puts the code in `Detail`
   (`Texts.cs:477`). `HealthReport.Build` writes only `Title: Summary` (`src/Cetox.Core/Reports/HealthReport.cs:42,70`).
   Fix: add the error code (and the last date) to the report line for Problems checks, e.g. a `ReportExtra` field on
   `StatusCheck`. Then test that `0x80090027` appears in the report.

3. **Medium: failed-update error codes are thrown away.** `StatusProbe.cs:293-294` returns only the property that
   holds "KB". Event 20's first property is the error code (e.g. `0x800f0922`), so `ErrorCode(Detail)` is always null for
   UpdateFailed. Driver updates have no "KB" in their title, so they become `Detail = null` (one unnamed group).
   Fix: carry the code separately (`RecordedEvent.ErrorCode`, taken from the properties) and keep the title as subject.

4. **Medium (privacy P-002): a company proxy host name can reach the report.** `NetworkProbe.cs:63` stores
   `HttpRequestException.Message`. With a proxy, .NET appends the host, e.g. "No such host is known.
   (proxy.corp.example.com:8080)". `InternetFailed(reason)` (`StatusChecks.cs:244`) is a non-private Problem line, so
   it goes into the summary and the status section (`HealthReport.cs:42,70`). The `_ => n.Name` adapter fallback
   (`NetworkProbe.cs:35`) is a name the user can change, and it is also not private.
   Fix: map exceptions to fixed texts (`HttpRequestError` / `SocketError` → Texts key) and never use `ex.Message`. For
   any other adapter type use a generic word.

5. **Medium: no overall time limit, so one hanging source stalls the whole status read.** `ReadAllAsync`
   (`StatusProbe.cs:17-21`) runs every reader in sequence. WU COM `GetTotalHistoryCount` (`:122`) and the Shell COM call
   (`:62`) have no timeout. The 15 s WMI `EnumerationOptions.Timeout` (`:325`) does not cover connecting to a broken
   WMI repository. While this runs, Overview's "Look again" stays disabled (`OverviewPage.xaml.cs:149,161`) and the
   status page stays on "Reading…" with Refresh disabled (`StatusPage.xaml.cs:56`). The UI thread is not blocked.
   Fix: run each reader with its own limit (`Task.WhenAny(task, Task.Delay(20s))`, null on timeout) and run them
   in parallel.

6. **Medium: Windows 10 LTSC / IoT LTSC are reported as "support ended" (Problem, red Overview card).**
   `WindowsSupport.EndOfUpdates` (`StatusChecks.cs:171`) returns 2025-10-14 for every build < 22000. LTSC 2019/2021
   (EditionId `EnterpriseS`, `IoTEnterpriseS`) are supported until 2029 to 2032. Windows 11 LTSC 2024 gets the 24H2
   Enterprise date (2027) instead of 2029/2034.
   Fix: if EditionId ends in `S` (LTSC), return null (unknown) or add an LTSC table; add tests.

7. **Low-medium: event sources that are noisy on healthy PCs.** Every AAD Operational error counts
   (`RecordedProblems.cs:138,148`). Healthy Entra-joined PCs log 1098/1097 token-broker errors all the time, so the line
   is always "Attention", which goes against the class comment at `:116-117`. Disk 51/153 (`:130`) also fire when a USB
   stick is pulled out or an I/O is retried, and they become **Problem** (`:168`).
   Fix: keep only specific AAD IDs/codes (or a count threshold). Treat 153 and 51 as Attention, or count only
   `\Device\Harddisk0`.

8. **Low: antivirus heuristics (L-01).** `SELECT … FROM AntiVirusProduct` in `root\SecurityCenter2` (`StatusProbe.cs:81`),
   together with reading the domain/tenant join (`:211`), the proxy config and the adapter list, matches the
   "security software discovery / host recon" pattern that EDR rules flag in unsigned programs. It is not wrong, but
   it is a risk while the program is not signed.
   Fix: keep it, but list it in the AV-submission notes and put code signing on the roadmap. Optionally read Defender
   state through documented `Get-MpComputerStatus`-equivalent WMI only on the status page.

9. **Low: whichever read finishes last overwrites `App.State.Status`.** Overview "Look again" (`OverviewPage.xaml.cs:150`)
   and status Refresh (`StatusPage.xaml.cs:62`) replace the list and drop the network lines added at `:116`. The page
   still shows those lines, but the report no longer has them. Opening the status page while the Overview read is
   running starts a second full read (`:47-48`). `OverviewPage.StatusRead` (`:18,152`) has no subscriber (dead code),
   so the status page never shows the Overview's newer result.
   Fix: one shared `Task<StatusFacts>` in AppState that both pages await; keep the network lines when replacing.

10. **Low: error-code regex has no right boundary.** `RecordedProblems.cs:177` `0x[0-9A-Fa-f]{8}` takes the first 8
    digits of a 64-bit value (e.g. `0xfffff803…`).
    Fix: `0x[0-9A-Fa-f]{8}(?![0-9A-Fa-f])`.

11. **Low: the wrong antivirus is named as out of date.** `StatusChecks.cs:73` names `active[0]`, not the product with
    `UpToDate == false`.
    Fix: `active.First(a => a.UpToDate == false).Name`.

12. **Low: Windows Firewall turned off by a third-party firewall gives "Attention".** `StatusProbe.cs:91-104` reads
    only the registry.
    Fix: also query `FirewallProduct` in SecurityCenter2 and treat an enabled product as Fine.

13. **Low: high-contrast gaps.** `HighContrast.xaml:15` sets `Hover` to the same colour as the window, so there is no
    hover feedback. Disabled controls only fade (`Styles.xaml:195-196,222`) instead of using `GrayTextColor`.
    `{x:Static SystemColors.*Color}` copies the colours once, so a change of the high-contrast theme while the program
    runs is not followed.
    Fix: add a `Disabled` key (GrayText) and use `HotTrack`/`Highlight` for hover. Optionally reload the theme on
    `SystemParameters.StaticPropertyChanged`.

14. **Low: texts rule and UI thread.** `NetworkProbe.cs:58,63` has English sentences in code (they should be Texts
    keys). `CheckAsync` reads the adapters (`:24-30`) on the UI thread before its first await.
    Fix: move the strings to Texts; wrap the body in `Task.Run`.

15. **Low: wrong free function.** `NetworkProbe.cs:84-86` frees the WinHTTP strings with `Marshal.FreeHGlobal`
    (LocalFree). The documentation asks for `GlobalFree`. It works on current Windows, but it is not the documented
    pairing.
    Fix: P/Invoke `GlobalFree` from kernel32.

16. **Low (privacy): an in-house program name can reach the report.** App-crash/hang group titles include the exe name
    (`Texts.cs:453-454`, `RecordedProblems.cs:159`), and that can name the employer. The 0.1 startup list already
    lists program names, so this is consistent with it, but worth a decision.

## Missing or weak tests
- Report contains the error code of a Problems line (finding 2). WU event 20 code extraction (3). LTSC editions (6).
- Network failure text never contains a host name (4).
- `ErrorCode` boundary (10). The crash-count threshold (`Count < 3` → Fine, 3 → Attention) is not tested.
- `Detail()` / `LastUpdateInstalled()` logic has only a "never throws" Windows test (`ProbeTests.cs`). Pull the
  history filter and the event-property mapping into Core as pure functions and unit-test them.

## Checked and found fine
- P/Invoke: `TPM_DEVICE_INFO` (4×uint, TBS_E_TPM_NOT_FOUND 0x8028400F). `DSREG_JOIN_INFO` tenant display name at
  `6*IntPtr.Size` is correct for 32 and 64 bit. Join types 1/2 and NetSetupDomainName = 3 are correct. Every buffer is
  freed with its own free function (AAD, NetApi). The x64-only publish makes `Registry64` safe.
- Nothing writes to the PC. Every read works without admin rights (BitLocker through the shell property, not WMI).
  No cmd/powershell. The network check is opt-in and only fetches msftconnecttest over HTTP.
- Domain/tenant and VPN lines are `Private`, and the report keeps only their state (tested). Raw event messages are
  used only to find the error code and are never shown. Device names (they can be Bluetooth names with a person's
  name) stay in `Detail`, which is not in the report.
- Windows 11 support dates (21H2–25H2, Home/Pro and Enterprise) and the Windows 10 end date match Microsoft's dates.
  Windows Server is excluded.
- Every resource key looked up in StatusPage/OverviewPage exists. Styles.xaml merges Tokens.xaml. Every async void
  handler catches its errors (or the dispatcher safety net catches them).

## Outcome (Project Lead, 2026-12-10)
Fixed in 0.2.0: 1 (definition updates skipped, 400 history entries), 2 (report lines carry when and the error code),
3 (failed-update code read from the entry's data; driver titles kept), 4 (fixed failure reasons, generic adapter
kinds), 5 (each reader limited to 20 s, readers in parallel), 6 (LTSC editions: not known), 7 (sign-in errors only
for key/TPM codes; disk 51/153 worth a look), 9 (one shared reading, network lines kept apart, both pages update),
10, 11, 12 (another firewall product counts), 14, 15. Tests added for each.
Open: 8 (antivirus-query heuristics: keep; code signing on the roadmap), 13 (high-contrast hover: later polish),
16 (program names in crash lines: same as the startup list since 0.1; owner may decide).

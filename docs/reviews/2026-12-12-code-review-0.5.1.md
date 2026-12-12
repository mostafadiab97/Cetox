# Short review: Cetox 0.5.1 (origin/main..10a42c7)

This is a fix release after the owner's 0.5.0 test (inbox 19–23). It was reviewed by one cold reviewer, read-only.
Fixes are in `3030c07`. CI is green at `bb42549` (run 48994202156).

**Crash cause** (reproduced first: in run 48988435286 the window vanished after the holding area's Restore): the
holding area's Restore and Remove made their `Progress<int>` inside the lambda passed to `Locked`. That lambda runs on
a thread-pool thread, so the handler set `TextBlock.Text` from the pool and the process ended. It can strike right
after the first file. No file is lost, because each file is copy → check → delete and the next start reconciles, but
the work stops half-way. `Locked` now creates the reporter on the window's thread. The reviewer checked every other
`Progress`, every `Task.Run` body, every event raised to the pages and every `ConfigureAwait`, and found no other case.

| # | Severity | Finding | Done |
| --- | --- | --- | --- |
| 1 | Should-fix | "Windows refused" reasons did not group, because .NET's messages name the file. | Quoted parts are dropped before grouping; "no reason given" moved to `Texts.cs`. Test with real messages that name files. |
| 2 | Should-fix | The crash record could hold the user folder, user name and PC name, which "Copy details" would pass on. The notice said files "have been checked again", even before recovery ran. | Placeholders replace them before anything is written (test). The notice now points to Clean up. |
| 3 | Should-fix | The crash record could throw in rare cases, wrote the marker after the record, and shortened the file while Cetox was failing. | It catches everything, writes the marker first, appends with sharing allowed, and shortens the file at the next start. |
| 4 | Nit | The UI test's wait caught only COM errors. | It catches every error, so "Cetox closed by itself" is reported in plain words. |
| 5 | Nit | The pointer test's grid could miss small controls. | It also hovers the centre of every button, tick box, choice, tab and list box on three pages. |
| 6 | Nit | An outdated XAML comment; the tab order changed. | Comment fixed; the checklist mentions the order. |
| 7 | Nit | "Copy details" appended its note again on every click. | The text is set once. |
| 8 | Nit | After an error, the holding list stayed disabled. | It is re-enabled in `finally`. |

Also found in CI:
- The new pointer test moved the mouse with FlaUI's `MoveTo`, which glides and took minutes per page. It now jumps
  the mouse (`Mouse.Position`), and the screen-test step got a 20-minute limit.
- The older warning-level check missed the About tab once with a bare lookup, and that hid the real result. It now
  waits for each tab like every other step.

# Cold code review — Cetox 0.4.0 (origin/main..50fbea5, src + tests)

Helper review on the frozen commit, by a reviewer that had not seen the work (L-15). Scope: the 0.3.1 fixes and the
0.4.0 glass look. Read only; the reviewer could not build (CI builds on Windows). No High findings. The interop
(DWM attribute numbers, value sizes, MARGINS and SYSTEM_POWER_STATUS layouts, caption colour packing) was checked and
found correct.

| # | Severity | Finding | Done |
| --- | --- | --- | --- |
| 1 | Medium | High contrast switched on while Cetox is open was ignored by the glass rule (`Glass.cs`) | Fixed: `Apply` reads `SystemParameters.HighContrast` every time |
| 2 | Medium | The window turned see-through without checking that Windows accepted the frame and backdrop calls | Fixed: see-through only when both calls succeed, else solid (and the frame request is undone); remote desktop sessions stay solid (`GlassRule`, tested). Not taken: "solid with software rendering", because CI showed glass drawing correctly on the runner VM |
| 3 | Medium | The UI test printed the look of the glass run but never asserted it | Fixed: CI sets `CETOX_EXPECT_GLASS=1`; the glass runs must report "glass" |
| 4 | Medium | Two 0.3.1 fixes (Overview follows the warning level at once; "today" line of space history) have no regression test | Open: next version; the "today" text moves into Core with a unit test, plus a UI check of the warning level |
| 5 | Low | The report said nothing when a look was stopped before the first place | Fixed, with a test |
| 6 | Low | Battery saver turned on from quick settings may not reach Cetox until another settings message (no `RegisterPowerSettingNotification`) | No longer applies: Cetox's own background replaced Mica (owner, answer A), battery saver plays no part |
| 7 | Low | About's level-1 heading became the product name, so screen readers did not hear the page name | Fixed: the heading's name is "About Cetox PC" |
| 8 | Low | Non-text contrast: Light secondary-button border 1.3 : 1, light end of the Light bar gradient 1.7 : 1 on its track | Passed to Brand & Marketing (their values); buttons carry text labels and bars carry figures, so nothing depends on these lines alone |
| 9 | Low | Contrast test skipped `Label` on `Card` and the banner glow | `Label` on `Card` added (passes); glow left out: the pill sits outside its strongest part |
| 10 | Low | Tile shadow colour written in `Styles.xaml` and drawn in high contrast | Fixed with the coconut banner: `BannerLogoShadow` per mode file, none in Dark and high contrast |
| 11 | Low | The "no colours in pages" test missed `#AARRGGBB` | Fixed: the pattern also matches 8 digits |
| 12 | Low | A new warning level re-reads all quick facts on the UI thread | Open: next version, with #4 |

**After the review (owner, 2026-12-10, answer A):** Windows' Mica was replaced by Cetox's own background inside the
window. Findings 2 and 6 then no longer apply (no DWM backdrop, no transparent window, no battery-saver rule); finding
1 stays fixed (high contrast re-checked on every settings change).

# UI, visual design and accessibility review: Cetox PC 0.11.0 (prefix U-)

## 1. What I looked at, and how

- **Screenshots (F):** all 45 `SHOT` pictures decoded from `/tmp/review/ci-log.txt` into `/tmp/review/shots/`
  (37 app pictures at 1024 x 720, Light / Dark / solid; 8 website pictures at 1280 x 800 with the Example PC). Viewed
  as Light-next-to-Dark pairs in `/tmp/review/sheets/`, with enlarged crops where a detail mattered.
- **XAML (F):** `src/Cetox.App/Theme/{Tokens,Light,Dark,HighContrast,Styles}.xaml`, `MainWindow.xaml`,
  `ThemeSwitch.xaml`, `Pages/{Overview,Space,Cleanup,Status,Report}Page.xaml` in full; Startup/Running/About/Windows
  pages by grep (columns, widths, scroll viewers). Code-behind only where a screenshot showed a defect
  (`CleanupPage.xaml.cs` 405-430, 555-615, 791; `MainWindow.xaml.cs` 22-26).
- **Measurements (F):** WCAG contrast ratios computed from the colour files with the same formula the project's
  contrast test uses (composited where a colour has alpha).
- **CI log (F):** UI test step (lines 1271-1400): 4 Axe.Windows runs (light/dark x glass/solid) pass with no errors;
  pointer check "measured 8818, wrong 0".
- **Not checked:** the running app (no Windows here), so nothing about animation, real Narrator speech, real
  high-contrast rendering, 150 % scaling or a window below 1024 x 720. Findings on those are marked **I** and come
  from the XAML only. No high-contrast, small-window or scaled screenshot exists in the CI output (see U-09).

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| U-01 | Admin review shows a radio button with no text, and a stale text on another | Medium | S | F |
| U-02 | Space page: the results get about 3 rows; the page cannot scroll | Medium | M | F |
| U-03 | Startup and Running tables: columns cut off, unreachable, no ellipsis or tooltip | Medium | M | F |
| U-04 | Review list hides the file names behind identical long paths | Medium | M | F |
| U-05 | Clean up bottom bar is see-through: list text shows through it (owner's 0.11.0 note) | Medium | S | F |
| U-06 | Keyboard focus is invisible on a ticked tick box (Light) and weak on radios and in Dark | Medium | S | F |
| U-07 | High contrast: selected rows, drop-down highlight, bar tracks and disabled state disappear | Medium | M | I |
| U-08 | Result screen: the eye lands on the one failure, the summary sits under a large empty box | Medium | S | F |
| U-09 | No picture or test of a small window, 150 % scaling or high contrast | Medium | M | F |
| U-10 | White square in the corner of scrolling boxes in Dark | Low | S | F |
| U-11 | "Save list as text..." stretches to the height of the text beside it | Low | S | F |
| U-12 | Pages use three different width rules; content jumps sideways on a wide window | Low | S | F (XAML), I (effect) |
| U-13 | Review list has square corners; every other block is a rounded card | Low | S | F |
| U-14 | The neutral "check for updates?" question and the update notice use the warning colour | Low | S | F |
| U-15 | Disabled primary button still looks like a live button | Low | S | F |
| U-16 | Drop-down outline is 1.3 : 1 while buttons beside it were raised to 3 : 1; hover and selection fills are near-invisible | Low | S | F |
| U-17 | Overview tiles cut their main value ("Host Process for...") with no tooltip | Low | S | F |
| U-18 | "What grew" text is clipped at the card edge | Low | S | F |
| U-19 | No keyboard shortcuts at all (no access keys, F5, Esc, Enter default) | Low | S | F |
| U-20 | Scroll bars: thumb only, 6 px wide, clicking beside it does nothing, 2.2 : 1 | Low | S | F |
| U-21 | Small inconsistencies: focus ring shape, off-token sizes, stale comment, long title, repeated "No window" | Low | S | F |

No High finding in this area: nothing here loses data or makes a false promise by itself. U-01 and U-04 sit on the
safety-critical review screen, so they come first.

## 3. Findings in detail

### U-01 Admin review shows a radio button with no text (Medium, S, F)
- **Evidence:** `light-14-AdminReview.png`: under "How to remove them" the second choice is an empty circle with no
  words. `CleanupPage.xaml.cs:570` sets `WayRecycle.IsEnabled = _adminLeftovers && binFits;` but only line 412 (the
  normal review) ever sets `WayRecycleText.Text`. Same for the first choice: `WayHoldingText` is set only at line 791,
  so the admin review shows whatever the last normal review left ("Holding area: no other fixed drive has room for
  this batch." in the picture, which is not the real reason here). The old-drivers review (lines 610-613) has the same gap.
- **When:** every review of Windows' own files, program leftovers or old drivers, opened before a normal review in the
  same session (empty text) or after one (stale text).
- **Effect:** on the one screen where the user chooses how files are deleted, a choice has no label, and another gives
  a wrong reason. A screen reader announces an unnamed radio button. (Axe did not catch it; U-09.)
- **Recommendation (R):** in the admin and driver paths, hide the choices that do not apply
  (`Visibility.Collapsed`) instead of disabling them; the line above ("Windows' own files are only deleted for
  good...") already says why. Add an assertion in the admin UI test that every visible radio has a name.

### U-02 Space page: the results get about 3 rows and the page cannot scroll (Medium, M, F)
- **Evidence:** `light-2-TabSpace.png` / `dark-2-TabSpace.png`: after a scan the folder tree shows 3 rows and half of a
  4th; "Biggest files" shows 1.5 files above its button. `SpacePage.xaml:6` is a `DockPanel` with no `ScrollViewer`;
  title, intro, command bar, four tiles, two status lines and the two history cards (lines 7-80) are docked on top and
  take about 450 px; the lists get what is left.
- **When:** any window about 720 px high or less. That is the picture size, a 1366 x 768 laptop, and a 1920 x 1080
  laptop at Windows' default 150 % (the window is clamped to the work area, about 1180 x 672, `MainWindow.xaml.cs:25-26`).
  At the minimum height of 560 (`MainWindow.xaml:5`) the lists have no room at all (I).
- **Effect:** the page's whole purpose, "where did the space go", is squeezed into a slot smaller than the summary
  above it; the first thing the eye meets is four tiles ("Took 1 s", "Not readable 0 folders") of little value.
- **Recommendation (R), smallest first:** (1) give the list row `MinHeight` about 320 and wrap the page in a vertical
  `ScrollViewer` like Overview; (2) fold the four tiles into the one status line that already says the same
  ("Done: 77,920 files in 11,302 folders, 0.7 seconds"), keeping only "Not readable" when it is not 0; (3) move the two
  history cards under the lists or behind a "History" expander.

### U-03 Startup and Running tables: columns cut off and unreachable (Medium, M, F)
- **Evidence:** `light-4-TabStartup.png`: the Program column shows "C:\Winc" / "C:\Prog" and ends at the card edge;
  names end mid-letter ("SecurityHealth (Windows Secur", "Service Fabric Local Cluster Mar"). `StartupPage.xaml:25-41`
  fixes the widths at 64+210+70+180+100+330 = 954; `Styles.xaml:513` turns the horizontal scroll bar off for every
  ListView; cells use `DisplayMemberBinding` (no trimming, no tooltip); the header template (`Styles.xaml:519-527`)
  has no resize grip. `light-5-TabRunning.png`: names cut the same way, and the fifth column (width 90,
  `RunningPage.xaml`) is not on screen at all.
- **When:** Startup: at the default window width of 1180 the card is about 836 wide, so 118 px of the Program column
  are already lost; all columns fit only from about 1300. Running: below about 1130.
- **Effect:** "which program is this, where does it live" is exactly what the user needs before switching a startup
  entry off, and it cannot be read by any means (no scroll, no resize, no tooltip, no copy).
- **Recommendation (R):** make Name and Program star-sized (share what is left; set in `SizeChanged`), add
  `TextTrimming="CharacterEllipsis"` plus a tooltip with the full text through a cell template, and drop Program to a
  second small line under the name (as "Biggest files" already does) when the window is narrow.

### U-04 Review list hides the file names behind identical long paths (Medium, M, F)
- **Evidence:** `light-11-Review.png`: 14 visible rows all read
  `C:\Users\...\AppData\Local\Temp\cetox-sandbox-...\AppData\Local\Temp` and are cut before the file name; only a thin
  horizontal scroll bar reaches it. `light-13-YourFiles.png`: the same for the user's own files, where each row has a
  tick box. `Styles.xaml:811-822`: mono font, size 12, horizontal scroll Auto, no trimming.
- **When:** any path longer than about 75 characters at 1024 wide; ordinary for `AppData\Local\...` (about 45
  characters before the place's own folder starts).
- **Effect:** the product's central promise is "nothing deleted that the user cannot see listed". The files are
  listed, but what tells one from another is off-screen, so in practice the user approves a column of identical
  prefixes. For the user's own files (tick each one) this is a real usability problem.
- **Recommendation (R):** the group header already names the place; show each row relative to it (size, then
  `...\sub\file.tmp`), or put the file name first and the folder after it in the muted colour. Keep the full path in a
  tooltip and in "Save list as text...". Cross-area note for the safety reviewer: no data risk, the list is complete.

### U-05 Clean up bottom bar is see-through (Medium, S, F; already reported by the owner)
- **Evidence:** `website-cleanup-light.png` and `light-9-Cleanup-after-look.png`: "Nothing selected yet: tick the
  places to clean." is printed over the row "Windows internet cache ... If removed: ...", both readable at once.
  `CleanupPage.xaml:167` gives the bar `CardStyle`, whose fill is `CardFace` = `CardGlass` (`#B3FFFFFF`, 70 %) when
  glass is on (`Light.xaml:13`). The page comment in `Styles.xaml:123-124` already states the rule it breaks: things
  that float "must stay crisp" and keep the solid `Card` colour.
- **Effect:** two texts on top of each other; the contrast test does not cover text over text.
- **Recommendation (R):** `Background="{DynamicResource Card}"` on `SelectionBar` (one attribute). Also align its
  side margins (24) with the cards (page padding 40): today the bar is 16 px wider than the cards on each side
  (`light-15-SelectionBar.png`: bar 244-991, cards 260-967), which looks accidental.

### U-06 Keyboard focus is invisible on a ticked tick box (Medium, S, F)
- **Evidence:** `Light.xaml:53` and `:39`: `Focus` = `Accent` = `#1A6BC9` (ratio 1.0). `Styles.xaml:725-732`: a ticked
  box has accent fill and accent border; focus only changes the border to `Focus` and 2.5 px, which is the same
  colour on the same fill. `FocusVisualStyle` is `{x:Null}` (line 706), so there is no ring either. Dark: `#81EAFF` on
  `#4CCBEA` = 1.37 : 1. A selected radio (lines 763-770) differs only by 1 px of ring thickness.
- **When:** tabbing through Clean up (one tick box per place), the review of your own files, Startup, About.
- **Effect:** a keyboard user cannot see where they are once a box is ticked, on the pages where ticking decides what
  is removed. WCAG 2.4.7 (focus visible) and 1.4.11 (3 : 1). Axe.Windows does not test this.
- **Recommendation (R):** give CheckBox and RadioButton `FocusVisualStyle="{StaticResource FocusRing}"` like the
  buttons (the ring sits outside the control, 4.97 : 1 on Light paper, 8.3 : 1 on Dark), and drop the border trick.
  Draw the ring around the whole control (box + label) so it reads as one target.

### U-07 High contrast: several states disappear (Medium, M, I)
- **Evidence (XAML only, never rendered in CI):** `HighContrast.xaml` maps `Hover`, `BarBack` and all `...Soft` keys to
  the window colour and `Ink`, `Line` to the window text colour. Consequences in `Styles.xaml`:
  - selected table row = `Hover` fill + `Ink` bottom line (537-540): both identical to an unselected row;
  - highlighted drop-down item = `Hover` (689-691): no visible highlight while arrowing through a list;
  - bar track = window colour (329): a drive bar is a floating stub, the "of how much" is lost;
  - disabled = `Opacity 0.45` (208, 232): high-contrast users expect the system's grey text colour;
  - selected review row = `NavSelected` (Highlight) with `Ink` text (833): window-text on highlight, not
    highlight-text, can be unreadable.
- **Effect:** the mode exists for people who cannot see low-contrast states, and it removes several.
- **Recommendation (R):** in `HighContrast.xaml` set `Hover` to a visible state (highlight colour, with highlight
  text on it), give `BarBack` a 1 px outline through a style trigger, use `SystemColors.GrayTextColor` for disabled,
  and add one CI screenshot run under a high-contrast theme (U-09).

### U-08 Result screen: the eye lands on the failure (Medium, S, F)
- **Evidence:** `light-12-Result.png`: heading "Done", then a 350 px box holding one line ("In use by another
  program, left alone  C:\Users\..."), then, small and at the bottom, "Moved 199 files (563.0 KB) to the holding
  area on drive D:." The "Save list as text..." button hangs alone under the title with a gap above the box.
- **Effect:** the good news and the measured gain ("C: has 600.0 KB more free space now") are the last thing read;
  the screen looks like an error report. On a full success the box is simply empty (I, from the layout).
- **Recommendation (R):** on the result state put the summary directly under "Done" (a card with the green tick
  chip, like Overview's "Nothing to look at right now"), then "Left alone: 1" with the list in a box that is only as
  tall as its rows (`MaxHeight`), collapsed when there is nothing to list.

### U-09 No picture or test of a small window, scaling or high contrast (Medium, M, F)
- **Evidence:** every app picture is 1024 x 720 at 100 %; `tests/Cetox.UiTests/PagesTests.cs` has no resize, no
  `MinWidth`/`MinHeight` run and no high-contrast run (grep: only `Thread.Sleep` matches "150"; "HighContrast"
  appears only in the two Core test files that compare keys). U-01, U-02, U-03, U-05 and U-11 are all visible in
  pictures CI already makes, and all passed.
- **Effect:** layout defects reach the owner's checklist instead of being caught; Axe proves names and roles, not
  that things fit or can be read.
- **Recommendation (R):** three cheap automatic checks using UI Automation rectangles: (1) no element's bounding box
  crosses its card's box (catches cut columns and clipped text); (2) every visible radio/tick box/button has a
  non-empty name (catches U-01); (3) one run at 820 x 560 and one with a high-contrast theme, pictures included.

### U-10 White square in the corner of scrolling boxes in Dark (Low, S, F)
- **Evidence:** `dark-8-TabReport.png`, bottom-right of the report box: a pure white 8 x 8 square (enlarged crop
  `sheets/c1.png`). `Styles.xaml:469` restyles `ScrollBar` only; the `ScrollViewer` keeps the system template, whose
  corner rectangle uses the system control colour. Appears wherever both scroll bars show (report, review list, log).
- **Recommendation (R):** an implicit `ScrollViewer` style whose template has no corner rectangle (or a transparent one).

### U-11 "Save list as text..." stretches (Low, S, F)
- **Evidence:** `light-13-YourFiles.png`: the button is 56 px high beside a three-line summary; elsewhere 36.
  `CleanupPage.xaml:209`: no `VerticalAlignment` inside a `DockPanel`.
- **Recommendation (R):** `VerticalAlignment="Top"` on `SaveListButton` and `CopyReportButton`.

### U-12 Three width rules (Low, S, F for the XAML, I for the effect)
- **Evidence:** Overview, Clean up, Status: `MaxWidth="980" HorizontalAlignment="Stretch"` (WPF centres such a panel
  once the space is wider); About, Windows settings: `MaxWidth="860"`, `Left`; Space, Startup, Running, Report: no
  limit. In the pictures the right edge is already 975 on Overview, 967 on Status, 957 on Windows settings.
- **Effect:** on a maximised window the title and cards start at a different x on each page.
- **Recommendation (R):** one `PageMaxWidth` token and `HorizontalAlignment="Left"` everywhere; tables may stay full width.

### U-13 Review list has square corners (Low, S, F)
- `Styles.xaml:811-816` (`ReadList`): 1 px border, no radius; `light-11-Review.png` shows a sharp rectangle between
  rounded elements. R: template with `CornerRadius="{StaticResource CardRadius}"`, as `ReportBox` already has.

### U-14 Neutral messages in the warning colour (Low, S, F)
- **Evidence:** `MainWindow.xaml:33` and `:20`: the update banner and the crash banner both use `AttentionSoft`
  (peach in Light, `light-1-TabOverview.png`). The first thing a new user sees is a peach band asking a neutral
  question; a real problem later looks the same.
- **Recommendation (R):** `NeutralSoft` (or `PillBack`) for the consent question and "update available"; keep
  `AttentionSoft` for the crash notice only. In Dark the band is a flat grey (`#4E566C`) next to blue glass; the same
  change fixes that.

### U-15 Disabled primary button looks live (Low, S, F)
- **Evidence:** `light-4-TabStartup.png`: "Turn off at startup" with nothing ticked is a solid light-blue button
  (`#92B9E6` computed), white text at 2.0 : 1; `Styles.xaml:231-233` uses `Opacity 0.45`. Same for "Review..." in the
  bottom bar.
- **Recommendation (R):** disabled primary = the secondary look (outline) at reduced opacity, so only an enabled main
  action is ever filled.

### U-16 Faint outlines and fills (Low, S, F)
- Drop-down border `CardLine` on card: 1.29 : 1 Light, 1.28 : 1 Dark (`Styles.xaml:651`), right beside a button whose
  border was raised to 3 : 1 (`Light.xaml:44`); visible in `light-2-TabSpace.png`.
- `Hover` on a card: 1.07 : 1 Light, 1.25 : 1 Dark; it is the only mark of a selected table row and of the
  highlighted drop-down item.
- R: `Button2Line` for the drop-down border; a second, stronger key (`Selected`, about 12-15 % accent) for selection.

### U-17 Overview tiles cut their value (Low, S, F)
- `light-1-TabOverview.png`: "Host Process for...", "Windows Server...", and "Measuring for o..." while loading
  (`banner-light.png`). `OverviewPage.xaml:57,73`: `FigureStyle` trims; no tooltip (grep: one `ToolTip` in the app).
- R: allow two lines (`TextWrapping="Wrap"`, `MaxHeight` for two lines) and set the tooltip to the full text; shorten
  the loading text to "Measuring...".

### U-18 "What grew" is clipped (Low, S, F)
- `light-2-TabSpace.png`: "First scan of this folder. Scan it again another day" runs into the card edge.
  `SpacePage.xaml:74`: `TextWrapping="NoWrap"` on a selectable text box. R: remove `NoWrap` (multi-line results can
  keep their line breaks with wrapping on).

### U-19 No keyboard shortcuts (Low, S, F)
- grep for `IsDefault`, `IsCancel`, `KeyBinding`, `InputBindings`, `Key.F5`, `Key.Escape`, access keys in
  `src/Cetox.App`: no match (templates do set `RecognizesAccessKey`, but no text carries an underscore).
- R: F5 = Look again / Refresh / Scan on the current page, Esc = Back on the review, Ctrl+C on the report page;
  list them in About. Do not make the delete button the Enter default.

### U-20 Scroll bars (Low, S, F)
- `Styles.xaml:469-500`: the track holds a thumb only (no page-up/down areas), 8 px wide with 1 px margin; thumb is
  `Muted` at 50 % = 2.2 : 1 (Light), 2.7 : 1 (Dark). Clicking beside the thumb does nothing; the target is small for a
  touch pad. R: add transparent `DecreaseRepeatButton`/`IncreaseRepeatButton` to the track; widen to 12 px on hover
  (Windows 11 behaviour); raise the thumb to 3 : 1.

### U-21 Small inconsistencies (Low, S, F)
- Focus ring uses `PillRadius` 20 for every control (`Styles.xaml:17`): a pill around rectangular buttons and tiles
  (`light-10-LookSwitch.png`). R: radius = control radius + 3.
- Sizes outside `Tokens.xaml`: font 13, 15, 17, 19, 46, 12.5; radius 18, 10, 6; chip 32 on two pages, 40 on Overview.
  The rule "pages never write a size themselves" is tested for colours only.
- `Styles.xaml:174` comment says "Height 40", the token is 36.
- Running page title is two lines at 1024 ("Programs using the most memory and processor now"); every other title is
  one. R: "Running apps" as title, the sentence as intro.
- Running: column "Action" shows "No window" on all 11 visible rows; reads as noise. R: show nothing unless there is
  an action, explain once in the intro.
- Startup: publisher "unknown" in lower case beside capitalised values.
- The colour mode switch sits in the menu but is last in Tab order (after the whole page), `MainWindow.xaml:91`.
  Acceptable, noted for the keyboard walk-through.
- Opening "What's new" makes the menu scroll and hides Report/About (`banner-light-notes.png`); fine for a temporary state.

## 4. What works well: keep it

- **One theme, three modes, tested:** every colour is a key, every mode file has every key, text contrast is checked
  by a test over the glass composite. Light and Dark are true twins in every pair of pictures; no page has a
  mode-only defect apart from U-10.
- **Status never by colour alone:** icon chip + word ("Worth a look", "Fine", "Not known") on Windows status and
  Clean up; the selected menu item has a bar as well as a fill.
- **Clear hierarchy on Overview and Windows status:** one title, one factual line ("Looked at 09:14 · Cetox changed
  nothing"), then cards in priority order. This is the standard the other pages should reach.
- **Plain, honest wording on every action:** "If removed: ...", "Move 567.0 KB to the holding area on D:",
  "Delete 6.1 KB for good (Windows will ask)". The button says what will happen; rare and valuable.
- **Accessibility groundwork:** real TabControl for the menu, heading levels, live regions on status lines, spoken
  names on rows and bars, Axe.Windows failing the build in four configurations, pointer rule measured (8818 points, 0 wrong).
- **Update banner:** one line, normal-size buttons, notes in a small box with its own scroll bar; Light and Dark both clean.
- **Glass with its own background:** readable everywhere in the pictures, the same on every PC, with a solid fallback
  and high-contrast opt-out.

## 5. Product questions for the owner

1. **Space page (U-02):** (a, recommended) lists first and tall, the four tiles folded into the one status line,
   history under the lists; (b) keep everything and make the page scroll; (c) leave as is.
2. **Review list (U-04):** (a, recommended) file name first, folder after it in grey, full path in the tooltip and
   the saved list; (b) path relative to the place named in the group header; (c) keep full paths with sideways scroll.
3. **Admin review (U-01):** (a, recommended) hide the ways that do not apply and keep the one-line reason;
   (b) keep all three visible, greyed, each with its own reason.
4. **Banner colour (U-14):** (a, recommended) neutral blue for the question and "update available", peach only for
   the crash notice; (b) keep peach for all.
5. **Keyboard shortcuts (U-19):** (a, recommended) F5 and Esc only; (b) also access keys (Alt+letter) on the main
   buttons; (c) none before 1.0.

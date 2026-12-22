Model: Fable 5.2 (claude-fable-5-2)

# UI, visual design and accessibility review of Cetox PC 0.11.0 (prefix U-)

## 1. What I looked at, and how

- **Screenshots:** all 45 `SHOT` pictures from `/tmp/review/ci-log.txt`, decoded into `/tmp/review-fable/shots/`
  (37 app pictures at 1024 x 720, 8 website pictures at 1280 x 800). I read the 37 app pictures as contact sheets
  (`/tmp/review-fable/sheets/`) and enlarged four regions (`sheets/crops1.png`). The website pictures were only
  extracted, not judged.
- **Markup:** `src/Cetox.App/MainWindow.xaml`, `ThemeSwitch.xaml`, all nine `Pages/*.xaml`, `Theme/Tokens.xaml`,
  `Light.xaml`, `Dark.xaml` (colour keys), `HighContrast.xaml`, and the focus, list, tick-box, radio, button and
  read-list parts of `Theme/Styles.xaml`; the review part of `Pages/CleanupPage.xaml.cs` (lines 400-430, 555-616, 713-760).
- **Log:** the UI test step (lines 1271-1420): 23 UI tests passed; the Axe.Windows scan passed on every page in
  light/dark and glass/solid; pointer test "measured 8818, wrong 0"; the contrast test rows.
- **Measurements:** my own contrast calculations (`/tmp/review-fable/tools/c.py`, WCAG formula, see-through colours
  composited the same way the project's test does) and pixel positions read from the screenshots.
- **Not checked:** I could not run the app. Nothing here was tried with a real keyboard, Narrator, a real
  high-contrast theme, 150 % scaling or a resized window; statements about those are inferences from the markup and
  are marked **I**. All screenshots are one size (1024 x 720) at 100 %.

## 2. Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| U-01 | The floating Clean up bar is see-through: list text shows through its own text | Medium | S | F |
| U-02 | Administrator review shows a radio button with no text, and a wrong reason on the holding-area choice | Medium | S | F |
| U-03 | Review screen has no scrolling: on a short window the action buttons fall off the bottom | Medium | M | F (cause) / I (when) |
| U-04 | Space page: the folder list is squeezed to about three rows; it disappears on a short window | Medium | M | F / I |
| U-05 | Tables cut text with no ellipsis, no tooltip, no scrolling, no resizing; one column vanishes | Medium | M | F |
| U-06 | Review list shows the same path start on every row; the file name is off-screen | Medium | M | F |
| U-07 | A ticked tick box or chosen radio shows almost no keyboard focus | Medium | S | F (colours) / I (on screen) |
| U-08 | Three different page widths and alignments; content jumps between pages on a wide window | Low | S | F |
| U-09 | "What grew" text is cut in the middle of the sentence | Low | S | F |
| U-10 | Result ("Done") screen: a large empty box on top, the actual result small underneath | Low | S | F |
| U-11 | The first-run question and the update message use the warning colour | Low | S | F |
| U-12 | No keyboard shortcuts at all: no Alt letters, no F5, no Enter/Esc on the review | Low | S | F |
| U-13 | Accessibility checks do not cover high contrast, small windows, scaling or focus visibility | Medium | M | F |
| U-14 | Focus ring is pill-shaped on square-cornered buttons; table rows show focus only as a 1 px thicker line | Low | S | F |
| U-15 | Small polish: "Worth a look · 0", two-line page title, greyed choices that look active | Low | S | F |

## 3. The findings in detail

### U-01 The floating Clean up bar is see-through (Medium, S)
- **Evidence (F):** `Pages/CleanupPage.xaml:167` gives the bar `Style="{StaticResource CardStyle}"`; `CardStyle` uses
  `CardFace` (`Theme/Styles.xaml:131`), which glass mode swaps for `CardGlass` = 70 % white (`Theme/Light.xaml:16`,
  `Glass.cs:29`). Screenshot `light-9-Cleanup-after-look.png`: "Nothing selected yet: tick the places to clean." is
  printed straight across the row lines "If removed: Nothing: programs make new ones..." and the path line; both are
  readable at once (`sheets/crops1.png`, top).
- **Measured (F):** bar text (Muted) over the ghost of a dark text line: 3.5 : 1 in light, 2.7 : 1 in dark; the
  project's own limit is 4.5 : 1. The contrast test only stacks glass over the plain background, never over text.
- **The project's own rule (F):** `Theme/Styles.xaml:128-129`: things that "float over other things ... must stay crisp"
  and keep the solid `Card` colour. The bar floats but uses the glass colour.
- **When:** glass look (the default when Windows transparency is on), any time list rows are under the bar, which is
  whenever the list is longer than the window.
- **Effect:** the status line and the buttons of the one bar that starts a deletion are hard to read.
- **Recommendation (R):** give the bar `Background="{DynamicResource Card}"` (solid) and keep the shadow. One line.
  Add the stack "text over the bar over text" to the contrast test, or a UI test that the bar's background is opaque.

### U-02 Empty radio button and wrong reason in the administrator review (Medium, S)
- **Evidence (F):** screenshot `light-14-AdminReview.png`: between "Holding area: no other fixed drive has room for
  this batch." and "Delete permanently..." sits a radio ring with no text. `Pages/CleanupPage.xaml.cs:565-576` (the
  administrator path) sets `WayRecycle.IsEnabled`/`IsChecked` but never `WayRecycleText.Text`; that text is only set
  at line 412 (the normal path). If a normal review ran earlier in the same session, the old sentence stays instead.
- **Second point (F):** the holding-area line says "no other fixed drive has room for this batch". The real reason
  is printed just above it ("Windows' own files are only deleted for good..."). The line is the generic
  `WayHoldingNone` text from line 791, so the screen gives a false cause on the screen where the user approves a
  permanent deletion. The test PC in the picture has a D: drive with 146 GB free.
- **Effect:** an unlabelled choice on the approval screen (a screen reader reads a radio button with no name;
  Axe did not flag it), and one sentence that is not true.
- **Recommendation (R):** in the administrator and driver reviews hide the ways that cannot apply
  (`Visibility.Collapsed`), or set both texts to a "not for Windows' own files" sentence. Add a UI assertion that no
  visible radio button on the review has an empty name.

### U-03 Review screen cannot scroll; the action buttons can fall off the bottom (Medium, M)
- **Evidence (F):** `Pages/CleanupPage.xaml:198-204`: `ReviewView` is a `Grid` with rows Auto, Auto, `*` (MinHeight 120),
  Auto, and no `ScrollViewer`. The last row holds the way choices and the Act / Back buttons (lines 235-282).
- **Measured (F):** in `light-13-YourFiles.png` (720 high, one-line banner) the list is 212 px high. So the fixed
  parts need 720 - 212 = 508 px, and with the 120 px minimum the screen needs about 628 px of window height, or 576
  without the banner. The window's minimum is 560 (`MainWindow.xaml:5`).
- **When (I):** window shorter than about 630 px with a banner showing: a 1366 x 768 laptop at 125 % scaling
  (about 566 usable pixels), or any PC with "What's new" open in the update message (that adds about 195 px, so even
  the default 800 px window is too short in that state). More text (leftovers note, open-apps warning, the drive
  drop-down) makes it worse.
- **Effect:** "Move ... to the holding area" and "Back" are cut off with no scroll bar; the user is stuck on the
  review unless they know to enlarge the window or press Tab blind.
- **Recommendation (R):** wrap the bottom row in the page's scrolling, or better keep Act / Back in a fixed bottom row
  and let list plus choices share one `ScrollViewer`. Add a UI test at the minimum window size that the Act button's
  rectangle is inside the window.

### U-04 Space page: the folder list gets what is left, which is very little (Medium, M)
- **Evidence (F):** `Pages/SpacePage.xaml:6-81`: a `DockPanel` whose top part (title, command bar, four tiles, status,
  note, history row) is fixed, and the folder tree and biggest files get the rest; no page scrolling. Screenshot
  `light-2-TabSpace.png`: the tree shows three rows ("dotnet", "packs", "sdk") and half of a fourth, in a 12.6 GB
  scan with 11,302 folders; "Biggest files" shows two files.
- **When (I):** always at 1024 x 720; below about 640 px high the list has no room at all. At the default 1180 x 800
  it shows roughly five rows.
- **Effect:** the page's main answer ("where did the space go") is the smallest thing on it; the user scrolls a
  100 px window.
- **Recommendation (R):** after a scan, fold the four tiles into the one status line (it already repeats them:
  "Done: 77,920 files in 11,302 folders"), and put the two history cards behind a "History" toggle or below the
  lists. Give the tree a `MinHeight` of about 280 and let the page scroll.

### U-05 Tables cut text silently (Medium, M)
- **Evidence (F):** `Pages/StartupPage.xaml:37-41`: fixed column widths 64+210+70+180+100+330 = 954 px; the list has
  horizontal scrolling disabled (`Theme/Styles.xaml:520`), the header template has no resize grip (lines 526-530), and
  cells have no ellipsis and no tooltip (the only `ToolTip` in the app is on the history bars). Screenshots:
  "SecurityHealth (Windows Secur", "Service Fabric Local Cluster Mar", Program column "C:\Winc" on every row
  (`light-4-TabStartup.png`). Even at the default 1180 px window the usable width is about 830 px, so the Program
  column is always cut.
- **Running apps (F):** widths 290+110+190+100+90 = 780 px (`Pages/RunningPage.xaml:26-51`); at 1024 px the fifth
  column (number of processes) is not visible at all in `light-5-TabRunning.png`, and names are cut mid-word:
  "Host Process for Windows Services (svchost".
- **Effect:** the user decides to turn off a startup program without being able to read which file it starts; a
  cut-off bracket looks like a bug.
- **Recommendation (R):** give the name column `*` width behaviour (a small size-changed handler, or replace GridView
  with a Grid row template as the Space tree already does), add `TextTrimming="CharacterEllipsis"` plus a tooltip
  with the full text, and show the program path as a second small line under the name instead of a 330 px column.

### U-06 Review list: every row looks the same (Medium, M)
- **Evidence (F):** `light-11-Review.png`: 15 visible rows all read
  `2.1 KB  C:\Users\...\AppData\Local\Temp\cetox-sandbox-...\AppData\Local\Temp'`; the file names are beyond the right
  edge and need the horizontal scroll bar. The template is one unwrapped monospace line (`Pages/CleanupPage.xaml:229`,
  `Theme/Styles.xaml:815-819`).
- **When:** any file deeper than about 70 characters, which is normal for temp and cache files under a user folder.
- **Effect:** the safety promise is "nothing deleted that the user cannot see listed". The list is there, but what
  the eye sees is 200 identical lines; the part that tells files apart is hidden.
- **Recommendation (R):** group rows under one folder heading line and show only the file name per row, or put the
  name first and the folder after it. Cheapest: trim the path in the middle ("C:\Users\...\Temp\name.tmp") with the
  full path in a tooltip and in "Save list as text...".

### U-07 Keyboard focus is nearly invisible on ticked boxes and chosen radios (Medium, S)
- **Evidence (F):** the tick box turns off the standard focus frame (`Theme/Styles.xaml:740`) and instead recolours
  its border to `Focus` and thickens it from 1.5 to 2.5 px (lines 761-764). A ticked box is filled with `Accent`.
  In light mode `Focus` and `Accent` are the same colour, `#1A6BC9` (`Theme/Light.xaml:39,63`); in dark they differ
  by 1.37 : 1 (`#81EAFF` on `#4CCBEA`, my calculation; 3 : 1 is the usual minimum). The radio button does the same
  (lines 776, 795-798).
- **When (I):** tabbing onto a tick box that is already ticked (Clean up rows, "Remember my choice", review rows,
  Report's "Hide file names") or a chosen radio button.
- **Effect:** a keyboard user cannot see where they are on exactly the controls that decide what gets deleted.
- **Recommendation (R):** use the shared `FocusRing` style on both (as buttons do), or draw a 2 px ring with a 2 px
  gap around the box. Removes the special case and matches the rest of the app.

### U-08 Three page layouts (Low, S)
- **Evidence (F):** Overview, Clean up and Windows status: `MaxWidth="980"` with Stretch, so centred on a wide
  window (`OverviewPage.xaml:6`, `CleanupPage.xaml:15`, `StatusPage.xaml:25`). Windows settings and About:
  `MaxWidth="860"`, left-aligned (`WindowsPage.xaml:6`, `AboutPage.xaml:5`). Space, Startup, Running, Report: no limit.
  Visible even at 1024 px: the Windows settings cards end about 20 px short of every other page's right edge
  (`light-6-TabWindows.png`).
- **Effect (I):** on a maximised window the title jumps sideways when switching pages.
- **Recommendation (R):** one token (`PageMaxWidth`) and one alignment (left) for all pages.

### U-09 "What grew" sentence is cut (Low, S)
- **Evidence (F):** `Pages/SpacePage.xaml:76`: `TextWrapping="NoWrap"` in a half-width card. Screenshots: "First scan
  of this folder. Scan it again another day" (cut mid-word) and "No folder grew by 100 MB or more since the last".
- **Recommendation (R):** remove `TextWrapping="NoWrap"`; the style's default wraps.

### U-10 Result screen hierarchy (Low, S)
- **Evidence (F):** `light-12-Result.png`: title "Done", then a 350 px white box holding one line, then the actual
  result ("Moved 199 files ... to the holding area", "C: has 600.0 KB more free space now") in small grey text at the
  bottom, under a section label that is empty.
- **Recommendation (R):** put the result sentences directly under the title in normal text; size the list to its
  content (or hide it behind "Show which") when it has few rows.

### U-11 Banner colour (Low, S)
- **Evidence (F):** `MainWindow.xaml:23,36`: the crash message, the update message and the first-run question
  ("Should Cetox check for new versions...") all use `AttentionSoft`, the warning colour (orange in light). The
  question is in every light screenshot.
- **Effect:** a neutral question looks like a warning, against the "no scare messages" principle in spirit; dark
  mode shows it grey, so the two modes disagree.
- **Recommendation (R):** use `NeutralSoft` for the question and the update message; keep `AttentionSoft` for the
  crash message only.
- **Works well (F):** the update message is one line, buttons keep their size, the notes box scrolls on its own and
  the menu scrolls instead of sliding under the colour switch (`banner-light-notes.png`).

### U-12 No keyboard shortcuts (Low, S)
- **Evidence (F):** no `_` access keys in any text shown, no `IsDefault` / `IsCancel`, no key bindings in the app
  (grep over `src/Cetox.App`); the only key handling is the colour switch's arrows and one test key.
- **Recommendation (R):** `IsCancel="True"` on Back, F5 for "Look again" / "Refresh", Alt letters on the main buttons.
  Do not make the delete button the Enter default.

### U-13 What the automatic accessibility checks miss (Medium, M)
- **Evidence (F):** Axe.Windows ran on normal pages in light/dark and glass/solid, all with 0 errors (log lines
  1328-1345). `tests/Cetox.UiTests/PagesTests.cs` has no high-contrast run, no run at the minimum window size, no
  scaling run and no check that focus is visible. The contrast test (`tests/Cetox.Core.Tests/LookTests.cs:37-56`) has
  no pair for `Fine` or `Problem` text directly on the page, nor for anything on the floating bar; by my
  calculation dark `Problem` on the page over the centre of the third background cloud is 4.37 : 1.
- **High contrast (I):** `HighContrast.xaml:26,29` set `Hover` and `BarBack` to the window colour, so hover and
  bar tracks vanish; status words lose colour but keep icon and word, which is right. Nobody has looked at it.
- **Effect:** U-01, U-02, U-03 and U-07 all passed a green build.
- **Recommendation (R):** four cheap additions: (1) one screenshot run at 820 x 560; (2) an assertion that every
  visible radio button and tick box has a name; (3) contrast pairs for the bar and for status colours on the page;
  (4) one manual high-contrast look by the owner before 1.0, since CI cannot switch it.

### U-14 Focus shapes (Low, S)
- **Evidence (F):** `FocusRing` uses the pill radius 20 (`Theme/Styles.xaml:17`) on buttons with radius 8, so the ring
  and the button have different corners (`light-10-LookSwitch.png` shows the ring; it is clearly visible, which is
  good). Table and tree rows show focus as a bottom line growing from 1 to 2 px (lines 554-557, 658-661).
- **Recommendation (R):** ring radius = control radius + 3; for rows, add the `Hover` fill plus a 2 px accent bar at
  the left, as the menu does for the selected item.

### U-15 Small polish (Low, S)
- **F:** "Worth a look · 0" above "Nothing to look at right now" (`banner-light.png`): drop the count at zero.
- **F:** the Running apps title wraps to two 30 px lines at 1024 px (`light-5-TabRunning.png`); shorten it ("What is
  heavy right now") and keep the long sentence as the intro.
- **F:** greyed radio buttons are at 75 % strength (`Theme/Styles.xaml:800`) and read as active in
  `light-14-AdminReview.png`; a disabled primary button at 45 % (line 227) is still the brightest thing in its row
  (`light-13-Startup-turned-off.png`, next to the enabled "Undo").
- **F:** overview tiles cut "Host Process for..." with no tooltip (`OverviewPage.xaml:60`).
- **F:** settings (update check, space warnings, holding days) live on the About page; see question 1.

## 4. What works well: keep it
- **One visual system.** Colours, sizes and radii come from tokens; light, dark and solid look like the same app in
  all 37 pictures. Spacing and type scale are consistent.
- **Glass with measured contrast.** The background is the app's own, text over page and cards is tested at 4.5 : 1 in
  both modes, and glass switches off for high contrast or when Windows transparency is off. U-01 is the one leak.
- **Status never by colour alone.** Icon, word and colour together on Windows status and Clean up rows.
- **Honest wording on screen.** "Cetox changed nothing", "If removed: ...", the button that names the action and the
  amount ("Move 113.0 MB to the holding area on D:"), "Delete ... for good (Windows will ask)".
- **Screen-reader groundwork.** Names on rows, live regions on status lines, heading levels on titles, the colour
  switch as one named group with arrow keys; Axe.Windows 0 errors on every page.
- **Pointer rule holds.** 8,818 measured points, 0 wrong, with a self-test that the measurement can fail.
- **Empty and waiting states exist.** "Nothing is in the holding area", "Nothing to look at right now", "Measuring
  for o..." with the button disabled, "First scan of this folder".
- **The update message** is compact and does not block work.

## 5. Questions for the owner
1. **Where should the settings live?** (a) (recommended) a "Settings" menu entry holding update check, space warnings
   and holding days, with About kept for version and diagnostics; cost: one small page move. (b) Keep them on About;
   cost: none, but users look for "Settings" first.
2. **Review list layout (U-06):** (a) (recommended) file name first, grouped under a folder line; cost: medium, changes
   the review's look. (b) Keep one line per file, trim the path in the middle; cost: small.
3. **Space page (U-04):** (a) (recommended) history cards behind a toggle so the folder list gets the room; cost:
   small to medium. (b) Let the whole page scroll and keep everything visible; cost: small, but two nested scroll
   areas.

## Cross-area notes (one line each)
- **Tests reviewer:** the first `dotnet test` step runs the UI tests without `CETOX_EXE`, so all 23 "pass" in under
  a second (log lines 175-193) before the real run at line 1271; the first set of green ticks proves nothing.
- **Code reviewer:** `CleanupPage.xaml.cs:565-576` and 610-613 leave radio texts from an earlier review in place (U-02).
- **Docs reviewer:** CLAUDE.md says "RTL-ready"; there is no `FlowDirection` anywhere in `src/Cetox.App` and 14
  hard left/right alignments in the page markup.

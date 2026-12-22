Model: Opus 5.6 (claude-opus-5-6)

# UI, visual design and accessibility: Cetox PC 0.11.0 (commit d44ab63)

**What I looked at.** All 45 CI screenshots (1024 x 720 window; 8 website pictures at 1280 x 800), as contact sheets, with crops where needed; every XAML file in `src/Cetox.App` and the code-behind that drives states, focus and texts; the contrast, pointer and Axe tests with their results in the CI log (log: pointer check "measured 8818, wrong 0"; all UI tests passed, and they fail on any Axe error). I calculated extra contrast ratios from the theme files, measured the drive bars in pixels, and checked three WPF behaviours in Microsoft's public WPF source. **Not checked:** the running app, Narrator, a real high-contrast theme, real 125/150 % scaling (I calculate in device-independent pixels, "px" below), Windows 10, right-to-left. Statements about these are marked I.

Tags: **F** fact, **I** inference, **R** recommendation. Files are under `src/Cetox.App/` unless a full path is given.

## Findings

| ID | Title | Severity | Effort | F/I |
| --- | --- | --- | --- | --- |
| U-01 | Overview shows a green tick "Nothing to look at right now" before, or without, reading the Windows status | High | S | F |
| U-02 | Floating Clean up bar is see-through: two texts lie on top of each other | Medium | S | F |
| U-03 | Admin review shows an empty choice and a wrong reason | Medium | S | F |
| U-04 | Turning off a startup app for everyone says "then deleting" | Medium | S | F |
| U-05 | Review page does not scroll: the action button can fall outside a low window | Medium | M | I |
| U-06 | Space page leaves almost no room for its folder list in a low window | Medium | M | F/I |
| U-07 | Screen readers are probably not told about results: live regions never raise their event | Medium | S | F/I |
| U-08 | Keyboard focus is not placed when Review, Result or Back swaps the page | Medium | S | F/I |
| U-09 | Overview tiles are announced without their value | Medium | S | F |
| U-10 | High contrast: highlight and selection have no visible difference; never tested | Medium | M | F/I |
| U-11 | Startup and Running tables cut text, and nothing reveals the rest | Medium | M | F |
| U-12 | Update download has no progress; its failure uses the wrong words | Medium | S | F |
| U-13 | Website pictures show wrong drive bars (95 % full drawn as 54 %) | Medium | S | F |
| U-14 | Sign-in note stands under the wrong setting | Medium | S | F |
| U-15 | Progress bar is full while waiting for the administrator prompt | Low | S | F |
| U-16 | Scroll bars: faint, 8 px, thumb shrinks to a dot, track not clickable | Medium | S | F |
| U-17 | Review list: Space on a row does not tick it | Low | S | F/I |
| U-18 | Sentences and paths cut without "…" on Space and Clean up | Low | S | F |
| U-19 | Weak outline on drop-downs; keyboard highlight almost invisible | Low | S | F |
| U-20 | Uneven gaps and alignment (tiles, buttons, headings, page widths) | Low | S | F |
| U-21 | "Open folder" is active with nothing selected and then does nothing | Low | S | F |
| U-22 | Automatic checks miss exactly these cases | Medium | M | F |

## Details

### U-01 Green tick before the facts are in (High)
- **F** `Pages/OverviewPage.xaml.cs:132` shows the green card whenever there are 0 findings. A status that has not been read adds none (`Findings.Build`: `if (status is not null)`). Screenshots `banner-light`, `banner-dark`: "Look again" is greyed, the heaviest app says "Measuring for o…", yet the card already says "Nothing to look at right now." On the same PC, `light-1` then shows "4 things worth a look".
- **F** If the status reading fails, `OverviewPage.xaml.cs:184` catches it without a word ("the Overview stays as it is"), so the green card stays.
- **Effect:** every start gives a few seconds of false all-clear, and a failed reading gives a lasting one. For an honest health tool this is the worst place for it.
- **R** Three states for the card: neutral chip "Still looking at Windows status…"; green only after a successful reading; "Could not read Windows status" with a button to that page. Also drop the "· 0" from the label while looking.

### U-02 See-through floating bar (Medium)
- **F** `Pages/CleanupPage.xaml:167` uses `CardStyle`, whose `CardFace` is 70 % opaque with glass on (`Theme/Light.xaml` `CardGlass` `#B3FFFFFF`). In `light-9-Cleanup-after-look` "Nothing selected yet: tick the places to clean." is printed across a folder path; `website-cleanup-dark` shows the same over "Files kept by Windows' own web components".
- **F** Where dark row text lies behind, the bar's text has about 3.5 : 1 in Light and 2.7 : 1 in Dark (calculated), below the project's own 4.5 : 1. The contrast test does not include "card over card text".
- **R** `Background="{DynamicResource Card}"`, the solid colour that `Styles.xaml:128-129` already prescribes for things that float. One line; it also removes the grey cast of the shadow showing through in Light.

### U-03 Empty choice and wrong reason in the admin review (Medium)
- **F** `light-14-AdminReview`: the second round choice has no text at all. `WayRecycleText` is only filled in the normal review (`CleanupPage.xaml.cs:412`), not in the administrator or driver reviews (`:565`, `:610`). It is empty if that is the first review of the session; otherwise it keeps the previous review's words.
- **F** The first choice says "Holding area: no other fixed drive has room for this batch" for 6.1 KB, on a PC where other reviews offer D:. The real reason is that this way is not allowed for Windows' own files. The line comes from `WayHoldingNone` whenever no drive is chosen (`:791`).
- **R** In admin and driver reviews hide the ways that can never apply; the explanation above them already gives the reason. This also saves height (U-05).

### U-04 "Then deleting" when turning off a startup app (Medium)
- **F** `Pages/StartupPage.xaml.cs:115` shows `AdminWaiting`: "Waiting for Windows' prompt, **then deleting**. Cetox never sees a password." (`src/Cetox.Core/Texts.cs:1005`). The page's own introduction says "nothing is deleted".
- **When:** any entry with "Everyone", while Windows' prompt is open: exactly when the user decides on Yes or No.
- **R** Own text: "Waiting for Windows' prompt, then changing the startup setting. Nothing is deleted. Cetox never sees a password."

### U-05 Review's action button can fall outside the window (Medium)
- **F** `ReviewView` (`CleanupPage.xaml:198`) is a grid with no scroll viewer; its list has `MinHeight="120"`. In `light-13-YourFiles` everything except the list takes about 350 px.
- **I** 350 + 120 + page padding 64 + title bar about 31 = about 565 px, already above the allowed minimum window height of 560 (`MainWindow.xaml:5`). With the one-line banner about 617; with the drive choice and "app is open" line about 690. A 1920 x 1080 laptop at 150 % offers about 672 px above the taskbar; 1366 x 768 at 125 % about 574. With "What's new" open (+194 px) it fails on most laptops.
- **Effect:** "Move…/Delete…" and "Back" are cut off at the moment of decision.
- **R** Keep the button row in its own bottom row, always visible; put the list and the choices above it in a scroll viewer (list with a fixed sensible height so it still virtualises). Fold the update notes when Review opens. Add a screen test at 820 x 560 that both buttons are fully inside the window.

### U-06 Space page: the main content gets the leftovers (Medium)
- **F** `Pages/SpacePage.xaml:6` stacks heading, commands, tiles, status, note and history above the list, without page scrolling. In `light-2-TabSpace` (720 px high) the folder tree shows 3 rows and "Biggest files" one and a half.
- **I** At 672 px (150 % laptop) about 1 to 2 rows remain; at 560 px none.
- **R** Let the page scroll as Overview does and give the two lists a minimum height of about 280 px, or move the history cards below the lists. The tiles "Files" and "Took" repeat the status line directly below: drop that line's repetition.

### U-07 Results are probably not spoken (Medium)
- **F** 21 elements carry `AutomationProperties.LiveSetting="Polite"`, but no code in `src/Cetox.App` raises `LiveRegionChanged` (0 matches for `LiveRegion` or `RaiseAutomation`). Microsoft's [accessibility team article on LiveSetting](https://learn.microsoft.com/de-de/archive/blogs/winuiautomation/let-your-customers-know-whats-going-on-by-leveraging-the-xaml-livesetting-property) says the app always has to raise that event itself.
- **I** Narrator users press "Move…" or "Turn off" and hear nothing: no "Done", no error, no "tick the others separately". Not confirmed with Narrator.
- **R** One helper `Say(element, text)`: set the text, then `UIElementAutomationPeer.CreatePeerForElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged)`. For progress ("Working 512 of 9,000") announce only start and end. Then listen once with Narrator.

### U-08 Focus is not placed when the page swaps (Medium)
- **F** `ShowReview` (`CleanupPage.xaml.cs:825`) and `OnBack` hide the part that holds the focused button and never set focus. The page's only two `Focus()` calls are for "Untick" (`:323-324`).
- **I** WPF then moves focus to a parent, so the next Tab starts far from the review, and a screen reader does not say that a review opened.
- **R** Focus the review list when it is ready, "Show which"/"Back" on the result, and "Review…" (or "Look") after Back. Add Esc = Back while nothing is running.

### U-09 Tiles without values for screen readers (Medium)
- **F** `OverviewPage.xaml.cs:51-54` names each tile button with its label only ("Memory in use"). An explicit name replaces the content, so "3.6 GB of 16.0 GB" is not part of the announcement when the tile gets focus.
- **F** Similar on Clean up: the tick box is called "Clean Temporary files" (`Texts.cs:926`) without size or risk word, the two facts needed to decide.
- **R** Set names after measuring: "Memory in use: 3.6 GB of 16.0 GB. Opens Running apps." and "Clean Temporary files, 327.7 MB, safe".

### U-10 High contrast (Medium)
- **F** In `Theme/HighContrast.xaml` `Hover` equals `WindowColor`. Drop-down items show the highlighted item only through `Hover` (`Styles.xaml:724`), so moving with arrow keys in an open list changes nothing visible. Selected rows in lists and trees rely on `Hover` too; the list's extra line turns `Ink`, the same colour as the normal `Line`.
- **F** The selected review row paints `NavSelected` (= Windows' highlight colour) but keeps `Ink` text (`Styles.xaml:833`), not the matching highlight text colour.
- **F** No UI test or screenshot runs in high contrast; only the key names are compared.
- **R** Add keys `RowSelected` and `OnRowSelected` (Highlight / HighlightText in this mode) and use them for combo items, list, tree and review rows. Add a CI run that forces this palette, at least for screenshots.

### U-11 Tables cut text (Medium)
- **F** Startup columns add up to 954 px (`StartupPage.xaml:25-41`), Running to 780 px (`RunningPage.xaml:26-51`); a 1024 px window leaves about 678. Horizontal scrolling is off for all lists (`Styles.xaml:520`), the header template has no resize grip, and there is no tooltip. In `light-4`, `light-13-Startup-turned-off` and `light-5`: "Service Fabric Local Cluster Mar", "C:\Winc", "Microsoft Windows Azure Monitoring Agen"; Running's last column (number of processes) is not visible at all.
- **I** Even the default 1180 px window leaves about 830 px, less than Startup needs.
- **Effect:** the program path, the best clue to an unknown startup entry, cannot be read.
- **R** Use the two-line row already used for "Biggest files": name on line 1, "publisher · for everyone · path" in small text on line 2, with "…" and a tooltip. For Running: flexible name column, "…", tooltip.

### U-12 Update: silence, then wrong words (Medium)
- **F** `OnBannerYes` (`MainWindow.xaml.cs:232`) hides the banner and then downloads. Nothing on screen says a download is running until Cetox restarts.
- **F** If it fails, the banner says "Could not check for updates: …" (`:242`, `Texts.cs:725`) and the button "Check for updates" starts the download again, not a check.
- **R** Keep the banner: "Downloading Cetox 0.12.0… it restarts by itself", buttons off, percentage if Velopack's progress callback is used. On failure: "The update could not be downloaded: …" with **Try again**.

### U-13 Wrong bars in the website pictures (Medium)
- **F** `website/img/overview-light.webp`: C: "12.0 GB free of 237.0 GB" is 95 % full, but the bar covers 337 of 622 px = 54 %; D: is 57 % full and drawn at about a third. The app itself is right: `light-1` shows 82 % for 27.0 of 149.9 GB. The new `website-overview-*` pictures in the log have the same error.
- **I** Cause: `SaveExampleShot` (`MainWindow.xaml.cs`) lays the page out at 1280 px and draws at once; the bars still have the width calculated for the smaller window.
- **R** Call `root.UpdateLayout()` after `Arrange` and check a bar's pixel ratio in the test, then renew the website pictures. Also move the "Example PC" label: it sits on the edge of the floating bar in `website-cleanup-dark`.

### U-14 Sign-in note under the wrong setting (Medium)
- **F** `Pages/AboutPage.xaml`: `SignInNote` comes after the "Keep files in the holding area for" row. `website-about-light` reads: "Keep files in the holding area for · 7 days · *Cetox then starts briefly at sign-in, … unticking removes it.*"
- **Effect:** the holding-area choice appears to add Cetox to startup. The setting also has nothing to do with "Space warnings", and its label is paler than its neighbour's.
- **R** Move the note directly under "Check free space when I sign in"; give the holding area its own small card.

### U-15 Full bar while waiting (Low)
- **F** `CleanupPage.xaml.cs:981` sets `IsIndeterminate`; the bar template (`Styles.xaml:341`) has no moving state, and WPF then stretches the fill to the whole track. The user sees a finished bar next to "Waiting for Windows' prompt…".
- **R** Hide the bar for this step, or add a moving segment that respects Windows' animation setting.

### U-16 Scroll bars (Medium)
- **F** 8 px wide, thumb at half opacity: about 2.2 : 1 against the Light page (3 : 1 is the usual minimum for controls). The template has a thumb only, so a click in the track does nothing. There is no minimum thumb length: in `light-2-TabSpace` and `website-review-light` it is a dot of about 8 px. Reviews can list 13,000 files.
- **R** Keep the thin look, but: thumb `MinHeight` 32, opacity 0.75, 12 px hit area with the drawn thumb still 6 to 8 px, and transparent page-up/page-down buttons in the track.

### U-17 Ticking files with the keyboard (Low)
- **F** The tick box sits inside a list row. WPF lets the user reach it (arrow to the row, then Tab), so it works, but there is no key handler in the pages, so Space on the row itself does not tick it.
- **I** For 50 old files that means many extra key presses, and few users would discover it.
- **R** Handle Space on `ReviewList` and the Startup list: toggle the focused row's tick.

### U-18 Cut text without a sign (Low)
- **F** "First scan of this folder. Scan it again another day" stops mid-sentence: `GrewText` has `TextWrapping="NoWrap"` (`SpacePage.xaml:76`). Paths on Clean up rows end mid-word (`CleanupPage.xaml:147`). Overview's tiles show "Windows Server…" and "Measuring for o…" without a tooltip.
- **R** Wrap `GrewText`; shorten paths in the middle so the last folder stays visible; tooltip with the full text on tiles.

### U-19 Drop-downs (Low)
- **F** Their outline is `CardLine`: 1.2 to 1.6 : 1, while buttons got the 3 : 1 `Button2Line` in 0.11.0. The highlighted item differs from the list by 1.07 : 1 in Light and 1.25 : 1 in Dark.
- **R** `Button2Line` for the drop-down outline; `NavSelected` plus a 3 px accent mark for the highlighted item.

### U-20 Small alignment faults (Low)
- **F** Tiles: margins 10 / 5+5 / 10 give gaps of 15, 10 and 15 px on Overview, Space and Clean up. Use `0,0,12,0`, `4,0,8,0`, `8,0,4,0`, `12,0,0,0` for equal gaps of 16.
- **F** Buttons: `SecondaryButton` has a built-in right margin of 8, and many add 8 on the left: 16 px in some pairs, 8 in others (`light-12-Result` shows both in one row). Set the built-in margin to 0 and space in the containers.
- **F** "Holding area" and "When something goes wrong" touch their cards because their label margin is overridden to 0.
- **F** "Save list as text…" grows to three lines high beside a long summary (`light-13-YourFiles`): add `VerticalAlignment="Center"`, as was done in the banner.
- **F** Page width: 980 centred (Overview, Clean up, Status), 860 left (Windows settings, About), unlimited (Space, Startup, Running, Report), so headings jump sideways between pages in a wide window. Use one width and left alignment.
- **F** The floating bar's edges (24 px margin) do not line up with the cards (40 px).

### U-21 "Open folder" (Low)
- **F** `SpacePage.xaml.cs:181-185`: with nothing selected it returns without a word. A selected file also always wins over a tree row picked later, so the wrong folder can open.
- **R** Disable it until something is selected; use the most recent selection; place it where it clearly serves both lists.

### U-22 What the checks do not see (Medium)
- **F** Axe passed although U-03 (empty label), U-09 and U-10 exist. The UI tests press only one navigation key (Right, `PagesTests.cs:147`). The contrast test covers text on chosen surfaces, not control outlines on drop-downs, scroll thumbs or floating layers. All app screenshots are 1024 x 720 at 100 %.
- **R** Add four cheap checks: (1) no visible radio button, tick box or button without text; (2) window at 820 x 560, main buttons inside it; (3) a keyboard-only path Look → tick → Review → Back; (4) contrast of thumb, drop-down outline and highlighted item.

## Compared with good Windows 11 apps
**I** Cards, icon menu, status chips and one main button per block are close to Windows Settings and Windows Security. The remaining gaps are fixed table columns, no F5 or Esc, no tooltips on cut text, and no reaction to Windows' "Text size" setting (no code for it), which matters because much explanatory text is 12 px. A warm "attention" banner for the ordinary first-start question is also louder than Windows' own info bars: a neutral colour fits, keeping amber for real warnings.

## What works well: keep it
- One theme file per mode, and text contrast tested over every background colour.
- Status is always icon + word + colour, in calm words.
- Light and Dark are equally finished; the solid look keeps the same layout.
- The one-line update banner with foldable notes is clear and keeps its buttons in place.
- The action button names the result ("Move 567.0 KB to the holding area on D:"), and permanent deletion is not pre-selected when another way exists.
- The pointer rule holds: 8,818 points measured, none wrong, and the check tests itself first.
- Focus behind the floating bar is scrolled into view.
- Most empty states speak ("Nothing is in the holding area", first scan, no chart yet).

## Questions for the owner
1. **Floating bar:** (A, recommended) solid background, still floating, no text shining through. (B) stay glassy but nearly opaque; text behind remains faintly visible.
2. **Startup and Running lists:** (A, recommended) two-line rows that always fit; no separate columns. (B) keep columns and add sideways scrolling; closer to Task Manager, but paths stay hidden at first.

## For other reviewers
- Usability: ticking an administrator place together with a normal one is refused only after "Review…", in plain grey text in the bar (`CleanupPage.xaml.cs:343`).
- Reliability: the Overview's silent catch (U-01) writes nothing to the diagnostic log.

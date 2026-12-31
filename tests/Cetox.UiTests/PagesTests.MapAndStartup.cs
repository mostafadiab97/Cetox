using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using Cetox.Core;
using Cetox.Core.Startup;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Exceptions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Microsoft.Win32;
using Xunit;

namespace Cetox.UiTests;

/// <summary>Screen tests of the 0.17 entries (MAP, APP-03, HWA-02), written from the requirements and the names on the
/// screen, before the code (D-079).</summary>
public sealed partial class PagesTests
{
    private const int TinyFolders = 60;
    private static readonly string[] AreaIds = ["MapFolder", "MapFiles", "MapSmall"];

    private sealed record Area(string Id, string Name, Rectangle At, AutomationElement Element);

    // ---- Helpers: the map ----

    /// <summary>Three folders that can be opened, files beside them, and many folders far too small for an area each.
    /// About 75 MB; all sizes differ, so that the order is certain.</summary>
    private static string MapFolderOnDisk()
    {
        var folder = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        PutSized(folder, @"Videos\Trips\Summer\a.bin", 12 << 20);
        PutSized(folder, @"Videos\Trips\b.bin", 8 << 20);
        PutSized(folder, @"Videos\Family\c.bin", 9 << 20);
        PutSized(folder, @"Videos\d.bin", 7 << 20);
        PutSized(folder, @"Music\Live\e.bin", 11 << 20);
        PutSized(folder, @"Music\f.bin", 7 << 20);
        PutSized(folder, @"old_photos\Garden\g.bin", 6 << 20); // an underscore must not vanish as a shortcut key
        PutSized(folder, @"old_photos\h.bin", 4 << 20);
        PutSized(folder, "i.bin", 8 << 20);
        for (var i = 0; i < TinyFolders; i++) PutSized(folder, $@"tiny{i:00}\t.bin", 60 << 10);
        return folder;
    }

    private static void PutSized(string folder, string relative, int bytes)
    {
        var path = Path.Join(folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var file = File.Create(path);
        file.SetLength(bytes);
    }

    private static bool ScanDone(Window window) =>
        Find(window, "Scan").IsEnabled && TextOf(Find(window, "ScanStatus")).StartsWith("Done", StringComparison.Ordinal);

    private Window ScannedSpace(string theme, string folder)
    {
        var window = StartIn(theme, true, "--scan", folder);
        Find(window, "TabSpace").AsTabItem().Select();
        WaitUntil(() => ScanDone(window), 120);
        return window;
    }

    private static void ShowMap(Window window)
    {
        Find(window, "SpaceViewMap").AsRadioButton().IsChecked = true;
        WaitUntil(() => Areas(window).Count > 0, 10);
    }

    /// <summary>The areas on the map now; none while they are being replaced.</summary>
    private static List<Area> Areas(Window window)
    {
        try
        {
            return (window.FindFirstDescendant(cf => cf.ByAutomationId("SpaceMap"))?.FindAllDescendants() ?? [])
                .Where(e => AreaIds.Contains(e.Properties.AutomationId.ValueOrDefault ?? ""))
                .Select(e => new Area(e.Properties.AutomationId.Value, e.Properties.Name.ValueOrDefault ?? "", e.BoundingRectangle, e)).ToList();
        }
        catch (Exception e) when (e is COMException or FlaUIException) { return []; }
    }

    /// <summary>The area of one folder, as soon as it is there.</summary>
    private static Area AreaOf(Window window, string folder)
    {
        Area? found = null;
        WaitUntil(() => (found = Areas(window).SingleOrDefault(a => a.Id == "MapFolder" && a.Name.StartsWith(folder + ", ", StringComparison.Ordinal))) is not null, 10);
        return found!;
    }

    /// <summary>Waits until the map shows this folder of the scan ("" for the scanned folder itself). Only the end of the
    /// path is compared: Windows may write the temporary folder in its short form.</summary>
    private static void MapShows(Window window, string scanned, string relative, string holds)
    {
        var end = Path.DirectorySeparatorChar + (relative.Length == 0 ? Path.GetFileName(scanned) : Path.Join(Path.GetFileName(scanned), relative));
        WaitUntil(() => TextOf(Find(window, "MapPath")).TrimEnd('\\').EndsWith(end, StringComparison.OrdinalIgnoreCase), 10);
        Assert.True(Path.IsPathFullyQualified(TextOf(Find(window, "MapPath"))), "MapPath is the full path");
        AreaOf(window, holds);
        WaitUntil(() => Find(window, "MapUp").IsEnabled == relative.Length > 0, 5);
    }

    /// <summary>Owner's 0.16.0 test, step 10: an app switched off outside (Task Manager does the same in the registry) shows as off
    /// when the window or the page comes to the front; the tick, the selected row and the keyboard stay.</summary>
    // Requirement: APP-05, NEV-06
    [ScreenFact]
    public void APP_05_the_startup_list_follows_Windows_and_keeps_the_selection()
    {
        const string ticked = "CetoxUiTestFollowA", selected = "CetoxUiTestFollowB";
        using var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        using var approved = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run");
        void Remove(string name) { run.DeleteValue(name, false); approved.DeleteValue(name, false); }
        byte[] Switch(string name, bool on)
        {
            var value = StartupApproval.Set(approved.GetValue(name) as byte[], on, DateTime.UtcNow)!;
            approved.SetValue(name, value, RegistryValueKind.Binary);
            return value;
        }
        try
        {
            foreach (var name in new[] { ticked, selected }) { Remove(name); run.SetValue(name, @"C:\Windows\System32\notepad.exe /cetox-test"); }
            var window = StartIn("light", true);
            Find(window, "TabStartup").AsTabItem().Select();
            AutomationElement? Row(string name)
            {
                try
                {
                    return window.FindFirstDescendant(cf => cf.ByAutomationId("StartupList"))?.FindAllChildren()
                        .FirstOrDefault(r => (r.Name ?? "").StartsWith(name, StringComparison.Ordinal));
                }
                catch (Exception e) when (e is COMException or FlaUIException) { return null; } // the list was made anew at this moment
            }
            bool Is(string name, string state) => (Row(name)?.Name ?? "").Contains($", {state}, ", StringComparison.Ordinal);
            void Kept()
            {
                Assert.True(Find(window, "StartupTick-" + ticked).AsCheckBox().IsChecked, "the tick stays");
                Assert.False(Find(window, "StartupTick-" + selected).AsCheckBox().IsChecked, "no other tick");
                Assert.True(Row(selected)!.Patterns.SelectionItem.Pattern.IsSelected.Value, "the row stays selected");
            }
            void WindowToFront()
            {
                window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Minimized);
                WaitUntil(() => window.Patterns.Window.Pattern.WindowVisualState.Value == WindowVisualState.Minimized, 5);
                window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
                window.SetForeground();
            }
            WaitUntil(() => Is(ticked, "On") && Is(selected, "On"), 30);
            Find(window, "StartupTick-" + ticked).AsCheckBox().Toggle();
            Row(selected)!.Focus();
            Row(selected)!.Patterns.SelectionItem.Pattern.Select();
            Kept();

            // Switched off outside; the window comes to the front, the page stays open.
            var written = Switch(ticked, on: false);
            WindowToFront();
            WaitUntil(() => Is(ticked, "Off"), 15);
            Kept();
            WaitUntil(() => Row(selected)!.Properties.HasKeyboardFocus.ValueOrDefault, 5);
            Assert.False(Find(window, "StartupTurnOff").IsEnabled, "what is ticked is off already");
            Assert.True(Find(window, "StartupTurnOn").IsEnabled);
            Assert.Equal(written, approved.GetValue(ticked) as byte[]); // showing it changed nothing

            // Switched on outside; the page comes to the front.
            Find(window, "TabOverview").AsTabItem().Select();
            Switch(ticked, on: true);
            Find(window, "TabStartup").AsTabItem().Select();
            WaitUntil(() => Is(ticked, "On"), 15);
            Kept();

            // Removed outside: the row goes, the tick of the other stays.
            Remove(selected);
            WindowToFront();
            WaitUntil(() => Row(selected) is null && Row(ticked) is not null, 15);
            Assert.True(Find(window, "StartupTick-" + ticked).AsCheckBox().IsChecked);
            NoProblems(Scan(_app!.ProcessId, "startup apps, changed outside").ToList());
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            foreach (var name in new[] { ticked, selected }) Remove(name);
        }
    }

    /// <summary>A folder's row in the list. The list makes only the rows near the part in sight, so a test opens no more
    /// folders than it needs, and a row read while the list was redrawn is looked for again.</summary>
    private static AutomationElement TreeRow(Window window, string folder, ExpandCollapseState wanted)
    {
        AutomationElement? row = null;
        WaitUntil(() =>
        {
            try
            {
                row = Find(window, "FolderTree").FindAllDescendants(cf => cf.ByControlType(ControlType.TreeItem))
                    .SingleOrDefault(r => (r.Name ?? "").StartsWith(folder + ", ", StringComparison.Ordinal));
                if (row?.Patterns.ExpandCollapse.PatternOrDefault is not { } fold) return false;
                if (fold.ExpandCollapseState.Value == wanted)
                    return wanted == ExpandCollapseState.Collapsed || row.FindFirstChild(cf => cf.ByControlType(ControlType.TreeItem)) is not null;
                if (wanted == ExpandCollapseState.Expanded) fold.Expand(); else fold.Collapse();
                return false;
            }
            catch (Exception e) when (e is COMException or FlaUIException) { return false; }
        }, 30);
        return row!;
    }

    /// <summary>The rows of the scanned folder itself, without the tiny ones (they are below, out of sight); "Videos" is closed.</summary>
    private static List<string> TopRows(Window window, string scanned)
    {
        var root = Path.GetFileName(scanned);
        TreeRow(window, root, ExpandCollapseState.Expanded);
        TreeRow(window, "Videos", ExpandCollapseState.Collapsed);
        return RowsIn(TreeRow(window, root, ExpandCollapseState.Expanded)).Where(r => !r.StartsWith("tiny", StringComparison.Ordinal)).ToList();
    }

    private static List<string> RowsIn(AutomationElement parent) =>
        parent.FindAllChildren(cf => cf.ByControlType(ControlType.TreeItem)).Select(r => r.Name ?? "").Order(StringComparer.Ordinal).ToList();

    /// <summary>The area with the keyboard focus, or null when the focus is elsewhere.</summary>
    private Area? FocusedArea()
    {
        try
        {
            return _automation.FocusedElement() is { } e && AreaIds.Contains(e.Properties.AutomationId.ValueOrDefault ?? "")
                ? new Area(e.Properties.AutomationId.Value, e.Properties.Name.ValueOrDefault ?? "", e.BoundingRectangle, e) : null;
        }
        catch (Exception e) when (e is COMException or FlaUIException) { return null; }
    }

    /// <summary>Goes to an area with the arrow keys alone: towards it as a user sees it, and if that leads nowhere, step by step.</summary>
    private void ArrowTo(Window window, string folder)
    {
        var target = AreaOf(window, folder);
        bool There() => FocusedArea()?.Name == target.Name;
        // True when the focus moved; waits a moment for it.
        bool Press(VirtualKeyShort key)
        {
            var before = FocusedArea()?.Name;
            Keyboard.Type(key);
            var pressed = Stopwatch.StartNew();
            while (pressed.Elapsed < TimeSpan.FromSeconds(1))
            {
                if (FocusedArea() is { } now && now.Name != before) return true;
                Thread.Sleep(50);
            }
            return false;
        }
        for (var i = 0; i < 10 && !There(); i++)
        {
            var from = FocusedArea();
            Assert.True(from is not null, "the arrow keys left the map");
            var dx = target.At.X + target.At.Width / 2 - from!.At.X - from.At.Width / 2;
            var dy = target.At.Y + target.At.Height / 2 - from.At.Y - from.At.Height / 2;
            var across = dx > 0 ? VirtualKeyShort.RIGHT : VirtualKeyShort.LEFT;
            var down = dy > 0 ? VirtualKeyShort.DOWN : VirtualKeyShort.UP;
            var (first, second) = Math.Abs(dx) > Math.Abs(dy) ? (across, down) : (down, across);
            if (!Press(first) && !Press(second)) break;
        }
        foreach (var key in new[] { VirtualKeyShort.RIGHT, VirtualKeyShort.LEFT })
            for (var i = 0; i < 8 && !There(); i++)
                if (!Press(key)) break;
        Assert.True(There(), $"the arrow keys do not reach \"{target.Name}\"; the focus is on \"{FocusedArea()?.Name}\"");
    }

    private void FocusComesTo(string areaName) => WaitUntil(() => FocusedArea()?.Name == areaName, 5);

    // ---- The map ----

    /// <summary>The list is there at first. The map's areas have the names, sizes and shares of the list's rows, a bigger
    /// folder has a bigger area, no area covers another, and the folders too small for an area stand together in one.</summary>
    // Requirement: MAP-01, MAP-02
    [ScreenFact]
    public void MAP_01_the_map_shows_the_same_numbers_as_the_list_and_bigger_folders_bigger()
    {
        var folder = MapFolderOnDisk();
        try
        {
            var window = ScannedSpace("light", folder);
            Assert.True(Find(window, "SpaceViewList").AsRadioButton().IsChecked, "the list is chosen at first");
            Assert.Null(Seen(window, "SpaceMap"));
            var top = TopRows(window, folder);
            Assert.Equal(4, top.Count); // Videos, Music, old_photos and the files directly in the folder
            var inVideos = RowsIn(TreeRow(window, "Videos", ExpandCollapseState.Expanded));
            Assert.Equal(3, inVideos.Count);
            foreach (var r in top.Concat(inVideos)) output.WriteLine("list: " + r);

            ShowMap(window);
            MapShows(window, folder, "", "Videos");
            Assert.Null(Seen(window, "FolderTree")); // instead of the list
            var map = Find(window, "SpaceMap").BoundingRectangle;
            var areas = Areas(window);
            foreach (var a in areas) output.WriteLine($"map {map.Width} x {map.Height}: {a.Id} \"{a.Name}\" {a.At}");

            // The same facts as in the list, word for word.
            Assert.Equal(["Music", "Videos", "old_photos"], areas.Where(a => a.Id == "MapFolder").Select(a => a.Name.Split(", ")[0]).Order(StringComparer.Ordinal));
            Assert.All(areas.Where(a => a.Id != "MapSmall"), a => Assert.Contains(a.Name, top));
            Assert.Single(areas, a => a.Id == "MapFiles");
            Assert.StartsWith(Texts.English.MapSmallFolders(TinyFolders) + ", ", Assert.Single(areas, a => a.Id == "MapSmall").Name, StringComparison.Ordinal);

            // As big as its share: within 4 hundredths of the map, for lines and gaps between the areas.
            const double all = 36 + 18 + 10 + 8 + TinyFolders * 60 / 1024.0;
            double Part(string start) => areas.Single(a => a.Name.StartsWith(start, StringComparison.Ordinal)) is var a
                ? (double)a.At.Width * a.At.Height / ((double)map.Width * map.Height) : 0;
            foreach (var (name, mb) in new[] { ("Videos, ", 36), ("Music, ", 18), ("old_photos, ", 10), (Texts.English.OwnFiles, 8) })
                Assert.InRange(Part(name), mb / all - 0.04, mb / all + 0.04);
            Assert.True(Part("Videos, ") > Part("Music, ") && Part("Music, ") > Part("old_photos, "));
            Assert.All(areas, a => Assert.True(Rectangle.Inflate(map, 1, 1).Contains(a.At), $"{a.Name} at {a.At} is outside the map {map}"));
            for (var i = 0; i < areas.Count; i++)
                for (var j = i + 1; j < areas.Count; j++) Apart(areas[i].Element, areas[j].Element);

            // One folder deeper: exactly its rows.
            AreaOf(window, "Videos").Element.AsButton().Invoke();
            MapShows(window, folder, "Videos", "Trips");
            Assert.Equal(inVideos, Areas(window).Select(a => a.Name).Order(StringComparer.Ordinal));

            // The list stays as the other view.
            Find(window, "SpaceViewList").AsRadioButton().IsChecked = true;
            WaitUntil(() => Seen(window, "FolderTree") is not null && Seen(window, "SpaceMap") is null, 10);
            Assert.Equal(top, TopRows(window, folder));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(folder);
        }
    }

    /// <summary>A click opens a folder and "Up" goes back to it; the path and the button "Open ..." follow. A new scan shows
    /// the scanned folder again, with what is new in it. The button that opens Explorer is not pressed.</summary>
    // Requirement: MAP-02, SPC-01, SPC-07
    [ScreenFact]
    public void MAP_02_a_folder_is_opened_with_a_click_and_a_new_scan_starts_at_the_top()
    {
        var folder = MapFolderOnDisk();
        try
        {
            var window = ScannedSpace("light", folder);
            ShowMap(window);
            MapShows(window, folder, "", "Videos");
            void Click(string name)
            {
                AreaOf(window, name).Element.Focus(); // brings it into sight when the page is longer than the window
                WaitUntil(() => !AreaOf(window, name).Element.IsOffscreen, 5);
                AreaOf(window, name).Element.Click();
            }
            void Button(string relative)
            {
                var path = Path.Join(folder, relative);
                WaitUntil(() => Find(window, "OpenFolder") is { IsEnabled: true } b && b.Name == Texts.English.OpenFolderNamed(path), 10);
                Assert.EndsWith(Path.Join(Path.GetFileName(folder), relative), (Find(window, "OpenFolder").Properties.HelpText.ValueOrDefault ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }

            Click("Music");
            MapShows(window, folder, "Music", "Live");
            Button("Music");
            var music = AreaOf(window, "Live");
            Find(window, "MapUp").AsButton().Invoke();
            MapShows(window, folder, "", "Music");
            FocusComesTo(AreaOf(window, "Music").Name);
            Button("");
            Assert.DoesNotContain(Areas(window), a => a.Name == music.Name);

            Click("Videos");
            MapShows(window, folder, "Videos", "Trips");
            Click("Trips");
            MapShows(window, folder, @"Videos\Trips", "Summer");
            Button(@"Videos\Trips");

            PutSized(folder, @"Newcomer\Inside\n.bin", 30 << 20);
            PutSized(folder, @"Newcomer\o.bin", 1 << 20);
            var before = TextOf(Find(window, "ScanStatus"));
            Find(window, "Scan").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "ScanStatus")) != before && ScanDone(window), 120);
            MapShows(window, folder, "", "Newcomer");
            AreaOf(window, "Videos");
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(folder);
        }
    }

    /// <summary>The keyboard alone: Tab enters the map once, the arrow keys move between the areas, Enter opens, Backspace
    /// and "Up" go back and the focus is on the folder one came from.</summary>
    // Requirement: MAP-02
    [ScreenFact]
    public void MAP_02_a_folder_is_opened_and_left_with_the_keyboard_alone()
    {
        var folder = MapFolderOnDisk();
        try
        {
            var window = ScannedSpace("light", folder);
            ShowMap(window);
            MapShows(window, folder, "", "Videos");
            // Waits a moment for the focus to be in the map or out of it.
            bool InMap(bool wanted)
            {
                var asked = Stopwatch.StartNew();
                while (asked.Elapsed < TimeSpan.FromSeconds(1) && FocusedArea() is not null != wanted) Thread.Sleep(50);
                return FocusedArea() is not null;
            }

            Find(window, "SpaceViewMap").Focus();
            for (var i = 0; i < 10 && FocusedArea() is null; i++)
            {
                Keyboard.Type(VirtualKeyShort.TAB);
                InMap(wanted: true);
            }
            Assert.True(FocusedArea() is not null, "Tab reaches the map");
            Keyboard.Type(VirtualKeyShort.TAB);
            Assert.False(InMap(wanted: false), "the next Tab leaves the map");
            Keyboard.TypeSimultaneously(VirtualKeyShort.SHIFT, VirtualKeyShort.TAB);
            Assert.True(InMap(wanted: true), "Shift+Tab comes back into the map");

            ArrowTo(window, "Music");
            ArrowTo(window, "old_photos");
            ArrowTo(window, "Videos");
            var videos = FocusedArea()!.Name;
            Keyboard.Type(VirtualKeyShort.RETURN);
            MapShows(window, folder, "Videos", "Trips");
            WaitUntil(() => FocusedArea() is not null, 5); // still in the map, or the next key goes nowhere
            ArrowTo(window, "Trips");
            var trips = FocusedArea()!.Name;
            Keyboard.Type(VirtualKeyShort.RETURN);
            MapShows(window, folder, @"Videos\Trips", "Summer");
            WaitUntil(() => FocusedArea() is not null, 5);

            Keyboard.Type(VirtualKeyShort.BACK);
            MapShows(window, folder, "Videos", "Trips");
            FocusComesTo(trips);
            Keyboard.Type(VirtualKeyShort.BACK);
            MapShows(window, folder, "", "Videos");
            FocusComesTo(videos);

            Keyboard.Type(VirtualKeyShort.RETURN);
            MapShows(window, folder, "Videos", "Trips");
            Find(window, "MapUp").Focus();
            Keyboard.Type(VirtualKeyShort.SPACE);
            MapShows(window, folder, "", "Videos");
            FocusComesTo(videos);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(folder);
        }
    }

    /// <summary>The map, at the scanned folder and one folder deeper, has no accessibility errors; a picture of it per colour mode.</summary>
    // Requirement: MAP-02
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void MAP_02_the_map_has_no_accessibility_errors(string theme)
    {
        var folder = MapFolderOnDisk();
        try
        {
            var window = ScannedSpace(theme, folder);
            ShowMap(window);
            MapShows(window, folder, "", "Videos");
            if (!window.BoundingRectangle.Contains(Find(window, "SpaceMap").BoundingRectangle)) AreaOf(window, "Videos").Element.Focus(); // into sight
            Shoot(window, theme + "-50-Space-map");
            NoAccessibilityErrors("space, map " + theme);
            AreaOf(window, "Videos").Element.AsButton().Invoke();
            MapShows(window, folder, "Videos", "Trips");
            NoAccessibilityErrors("space, map, folder opened " + theme);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(folder);
        }
    }

    // ---- Startup apps: scheduled tasks ----

    private const int LogonTrigger = 9, DailyTrigger = 2; // TASK_TRIGGER_TYPE2

    /// <summary>The root folder of Windows' task scheduler, through its documented COM interface.</summary>
    private static dynamic TaskFolder()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!)!;
        service.Connect();
        return service.GetFolder(@"\");
    }

    /// <summary>A harmless task of this user with one trigger. It is never run by the test.</summary>
    private static void MakeTask(string name, int triggerType)
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!)!;
        service.Connect();
        var user = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
        dynamic task = service.NewTask(0);
        task.RegistrationInfo.Description = "Made by a Cetox test; can be deleted.";
        task.Principal.UserId = user;
        task.Principal.LogonType = 3; // TASK_LOGON_INTERACTIVE_TOKEN
        dynamic trigger = task.Triggers.Create(triggerType);
        if (triggerType == LogonTrigger) trigger.UserId = user;
        else
        {
            trigger.StartBoundary = DateTime.Now.AddDays(2).ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            trigger.DaysInterval = 1;
        }
        dynamic action = task.Actions.Create(0); // TASK_ACTION_EXEC
        action.Path = @"C:\Windows\System32\where.exe";
        service.GetFolder(@"\").RegisterTaskDefinition(name, task, 2, null, null, 3); // TASK_CREATE
    }

    private static bool TaskIsOn(string name) => (bool)TaskFolder().GetTask(name).Enabled;

    private static void RemoveTask(string name)
    {
        try { TaskFolder().DeleteTask(name, 0); }
        catch (Exception e) when (e is FileNotFoundException or COMException { HResult: unchecked((int)0x80070002) }) { } // never made
    }

    /// <summary>A task that starts at this user's sign-in is listed and named as one; a task that only runs daily is not.
    /// The way to Windows' own page is always there (not pressed: it opens Windows' settings).</summary>
    // Requirement: APP-03
    [ScreenFact]
    public void APP_03_a_scheduled_task_that_starts_at_sign_in_is_listed_and_a_daily_one_is_not()
    {
        var atSignIn = "CetoxTest-" + Guid.NewGuid().ToString("N");
        var daily = "CetoxTest-" + Guid.NewGuid().ToString("N");
        try
        {
            MakeTask(atSignIn, LogonTrigger);
            MakeTask(daily, DailyTrigger);
            var window = OpenAt("TabStartup");
            Assert.True(Find(window, "StartupOpenWindows").IsEnabled, "Windows' own page can be opened, also while Cetox still reads");
            Assert.Contains(atSignIn, Find(window, @"StartupTick-\" + atSignIn, 60).Name, StringComparison.Ordinal);
            var rows = Find(window, "StartupList").FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem).Or(cf.ByControlType(ControlType.DataItem)))
                .Select(r => string.Join("\n", r.FindAllDescendants().Prepend(r).Select(e => e.Properties.Name.ValueOrDefault ?? ""))).ToList();
            var row = Assert.Single(rows, r => r.Contains(atSignIn, StringComparison.Ordinal));
            output.WriteLine(row);
            Assert.Contains("Scheduled task", row, StringComparison.Ordinal);

            Assert.DoesNotContain(rows, r => r.Contains(daily, StringComparison.Ordinal));
            Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId(@"StartupTick-\" + daily)));

            Assert.Equal(Texts.English.StartupListNote, TextOf(Find(window, "StartupNote")));
            Assert.False(string.IsNullOrWhiteSpace(TextOf(Find(window, "StartupSummary"))));
            Assert.True(Find(window, "StartupOpenWindows").IsEnabled);
            NoAccessibilityErrors("startup apps with a scheduled task");
            Assert.True(TaskIsOn(atSignIn), "looking changes nothing");
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            try { RemoveTask(atSignIn); } finally { RemoveTask(daily); }
        }
    }

    /// <summary>Turned off with Windows' own switch: Windows itself says the task is off, and on again after Undo.</summary>
    // Requirement: APP-03, APP-01
    [ScreenFact]
    public void APP_03_a_scheduled_task_is_turned_off_in_Windows_and_on_again_with_Undo()
    {
        var name = "CetoxTest-" + Guid.NewGuid().ToString("N");
        try
        {
            MakeTask(name, LogonTrigger);
            Assert.True(TaskIsOn(name), "on at first");
            var window = OpenAt("TabStartup");
            Find(window, @"StartupTick-\" + name, 60).AsCheckBox().Toggle();
            WaitUntil(() => Find(window, "StartupTurnOff").IsEnabled, 10);
            Assert.True(TaskIsOn(name), "a tick alone changes nothing");
            string Said() => window.FindFirstDescendant(cf => cf.ByAutomationId("StartupResult")) is { } result ? TextOf(result) : "";

            Find(window, "StartupTurnOff").AsButton().Invoke();
            WaitUntil(() => Said().StartsWith("Turned off at startup: 1", StringComparison.Ordinal), 30);
            Assert.False(TaskIsOn(name), "Windows has the task switched off");
            Find(window, @"StartupTick-\" + name); // still in the list

            WaitUntil(() => Find(window, "StartupUndo").IsEnabled, 10);
            Find(window, "StartupUndo").AsButton().Invoke();
            WaitUntil(() => Said().StartsWith("Turned on at startup: 1", StringComparison.Ordinal), 30);
            Assert.True(TaskIsOn(name), "Windows has the task switched on again");
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveTask(name);
        }
    }

    /// <summary>Review R-10: an error before the window is shown ends Cetox with an error code; no hidden Cetox stays, and
    /// the check at sign-in shows no box of its own.</summary>
    [ScreenFact]
    public void An_error_before_the_window_leaves_no_hidden_Cetox()
    {
        var start = new ProcessStartInfo(Screen.Exe!);
        foreach (var a in new[] { "--watch", "--test-start-error" }) start.ArgumentList.Add(a);
        start.Environment["CETOX_UI_TEST"] = "1";
        using var cetox = Process.Start(start)!;
        try
        {
            Assert.True(cetox.WaitForExit(30_000), "Cetox still runs without a window");
            Assert.Equal(2, cetox.ExitCode);
        }
        finally
        {
            if (!cetox.HasExited) cetox.Kill(); // the one this test started
        }
    }

    // ---- No text cursor where nothing can be typed (WND-10, inbox 145) ----

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThread
    {
        public int Size, Flags;
        public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint thread, ref GuiThread info);

    /// <summary>Whether the program in front has a text cursor now, as Windows tells screen readers and magnifiers.</summary>
    private static bool TextCursor()
    {
        var info = new GuiThread { Size = Marshal.SizeOf<GuiThread>() };
        Assert.True(GetGUIThreadInfo(0, ref info));
        return info.Caret != IntPtr.Zero;
    }

    /// <summary>How many points around the element have the colour of the focus ring (Light theme).</summary>
    private static int RingPoints(AutomationElement element)
    {
        var at = element.BoundingRectangle;
        at.Inflate(6, 6);
        using var picture = Capture.Rectangle(at).Bitmap;
        var ring = ColorTranslator.FromHtml("#1A6BC9");
        var count = 0;
        for (var x = 0; x < picture.Width; x++)
            for (var y = 0; y < picture.Height; y++)
                if (picture.GetPixel(x, y) is var c && Math.Abs(c.R - ring.R) + Math.Abs(c.G - ring.G) + Math.Abs(c.B - ring.B) < 12) count++;
        return count;
    }

    // Requirement: WND-10
    [ScreenFact]
    public void WND_10_text_that_can_only_be_copied_shows_no_text_cursor()
    {
        var window = OpenAt("TabStatus");
        var box = Find(window, "ErrorCodeBox").AsTextBox();
        box.Text = "0x80070005";
        Find(window, "ExplainErrorCode").AsButton().Invoke();
        WaitUntil(() => CodeAnswer(window).Contains("0x80070005", StringComparison.Ordinal), 5);

        // The box to type in has one: this shows that the test can see a text cursor.
        box.Click();
        WaitUntil(TextCursor, 5);

        var answer = Find(window, "ErrorCodeAnswer");
        answer.Click();
        WaitUntil(() => answer.Properties.HasKeyboardFocus.Value, 5);
        Thread.Sleep(300); // a cursor would come within this time
        Assert.False(TextCursor(), "a click puts a text cursor into the answer");
        var before = RingPoints(answer);

        // With the keyboard: a ring, still no cursor.
        Keyboard.TypeSimultaneously(VirtualKeyShort.SHIFT, VirtualKeyShort.TAB);
        WaitUntil(() => !answer.Properties.HasKeyboardFocus.Value, 5);
        Keyboard.Type(VirtualKeyShort.TAB);
        WaitUntil(() => answer.Properties.HasKeyboardFocus.Value, 5);
        Thread.Sleep(300);
        Assert.False(TextCursor(), "Tab puts a text cursor into the answer");
        var ring = RingPoints(answer);
        Assert.True(ring > before + 100, $"no focus ring: {before} points of its colour before, {ring} with the keyboard on it");
        Shoot(window, "light-52-Copy-only-text-focus");

        // It can still be selected and copied, and is read by its text.
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
        WaitUntil(() => answer.Patterns.Text.Pattern.GetSelection().Any(r => r.GetText(-1).Contains("0x80070005", StringComparison.Ordinal)), 5);
        Assert.Contains("0x80070005", answer.Name, StringComparison.Ordinal);

        // The report's box too.
        Find(window, "TabReport").AsTabItem().Select();
        var report = Find(window, "ReportText");
        report.Click();
        WaitUntil(() => report.Properties.HasKeyboardFocus.Value, 5);
        Thread.Sleep(300);
        Assert.False(TextCursor(), "a click puts a text cursor into the report");
    }

    // ---- Nothing goes on after Cetox was closed ----

    /// <summary>Processes of this very program file. One that runs under its name but does not say its file counts too.</summary>
    private static int RunningCetox()
    {
        var count = 0;
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Screen.Exe!)))
            using (p)
                try
                {
                    if (!p.HasExited && string.Equals(p.MainModule?.FileName ?? Screen.Exe, Path.GetFullPath(Screen.Exe!), StringComparison.OrdinalIgnoreCase)) count++;
                }
                catch (InvalidOperationException) { } // ended meanwhile
                catch (System.ComponentModel.Win32Exception) { if (!Ended(p)) count++; }
        return count;

        static bool Ended(Process p)
        {
            try { return p.HasExited; } catch (System.ComponentModel.Win32Exception) { return false; }
        }
    }

    /// <summary>Closed is closed: no process of Cetox stays, nothing more is measured, and no start at sign-in was set up.
    /// Started as a user starts it; the question of the first start stays unanswered and must not keep Cetox running.</summary>
    // Requirement: HWA-02, NFR-09
    [ScreenFact]
    public void HWA_02_nothing_runs_or_is_measured_after_Cetox_was_closed()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var history = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox", "history.json");
        string History() => File.Exists(history) ? File.GetLastWriteTimeUtc(history).ToString("O") + "\n" + File.ReadAllText(history) : "no file";
        static List<string> AtSignIn()
        {
            using var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            return run is null ? [] : run.GetValueNames().Select(n => n + " = " + run.GetValue(n)).Order(StringComparer.Ordinal).ToList();
        }
        WaitUntil(() => RunningCetox() == 0, 20); // one of the test before may still be closing
        var signIn = AtSignIn();

        var window = StartIn("light", false);
        Find(window, "TabStatus").AsTabItem().Select();
        Find(window, "HardwareAdvice", 60); // the part that uses the measurements is at work
        Assert.True(RunningCetox() > 0, "the test sees Cetox while it is open");
        window.Close();
        WaitUntil(() => RunningCetox() == 0, 20);

        var closed = History();
        var watched = Stopwatch.StartNew();
        while (watched.Elapsed < TimeSpan.FromSeconds(8))
        {
            Assert.Equal(closed, History());
            Assert.Equal(0, RunningCetox());
            Thread.Sleep(500);
        }
        Assert.Equal(signIn, AtSignIn());
    }
}

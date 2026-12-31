using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using Cetox.Core;
using Cetox.Core.Cleanup;
using Cetox.Core.Startup;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Microsoft.Win32;
using Xunit;
using Capture = FlaUI.Core.Capturing.Capture;

namespace Cetox.UiTests;

/// <summary>D-084: the new layout of Clean up (category tabs, side panel), the small signs of the review, "Open folder" on
/// Space and the sign-in check on About. Written from the requirements, before the code (D-079).</summary>
public sealed partial class PagesTests
{
    private static readonly string[] CategoryIds = ["CategorySafe", "CategoryCheck", "CategoryYours", "CategoryAdmin"];

    // ---- Helpers of these tests ----

    /// <summary>Old temporary files (Safe) and the same 11 MB file in Documents and Downloads (your files).</summary>
    private static string LayoutSandbox()
    {
        var (sandbox, _) = OldTempFiles(30, 2000);
        OldFile(sandbox, @"Documents\holiday.bin", 11 << 20);
        OldFile(sandbox, @"Downloads\holiday.bin", 11 << 20);
        return sandbox;
    }

    private static string OldFile(string sandbox, string relative, int bytes, byte first = 1)
    {
        var path = Path.Join(sandbox, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var data = new byte[bytes];
        data[0] = first;
        File.WriteAllBytes(path, data);
        var old = DateTime.UtcNow.AddDays(-3);
        File.SetCreationTimeUtc(path, old);
        File.SetLastWriteTimeUtc(path, old);
        Directory.SetCreationTimeUtc(Path.GetDirectoryName(path)!, old);
        Directory.SetLastWriteTimeUtc(Path.GetDirectoryName(path)!, old);
        return path;
    }

    private Window StartIn(string theme, bool uiTest, params string[] more)
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var start = new ProcessStartInfo(Screen.Exe!);
        foreach (var a in new[] { "--theme", theme }.Concat(more)) start.ArgumentList.Add(a);
        if (uiTest) start.Environment["CETOX_UI_TEST"] = "1";
        _app = Application.Launch(start);
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        window.SetForeground();
        return window;
    }

    private Window CleanupIn(string theme, string sandbox)
    {
        var window = StartIn(theme, true, "--sandbox", sandbox);
        Find(window, "TabCleanup").AsTabItem().Select();
        return window;
    }

    /// <summary>The element when a user can see it, else null (not there, hidden, or scrolled away).</summary>
    private static AutomationElement? Seen(Window window, string id) =>
        window.FindFirstDescendant(cf => cf.ByAutomationId(id)) is { IsOffscreen: false } e && e.BoundingRectangle is { Width: > 0, Height: > 0 } ? e : null;

    /// <summary>Waits until a user can see the element whole inside the window.</summary>
    private static AutomationElement SeenWhole(Window window, string id)
    {
        WaitUntil(() => Seen(window, id) is not null, 10);
        var e = Seen(window, id);
        Assert.True(e is not null, $"{id} went away again");
        Assert.True(window.BoundingRectangle.Contains(e!.BoundingRectangle), $"{id} at {e.BoundingRectangle} is not whole in the window {window.BoundingRectangle}");
        return e;
    }

    private static bool Chosen(Window window, string category) => Find(window, category).AsTabItem().IsSelected;

    private static void Choose(Window window, string category)
    {
        Find(window, category).AsTabItem().Select();
        WaitUntil(() => Chosen(window, category), 5);
    }

    private static void Apart(AutomationElement a, AutomationElement b)
    {
        var both = Rectangle.Intersect(a.BoundingRectangle, b.BoundingRectangle);
        Assert.True(both.Width <= 1 || both.Height <= 1, $"{a.AutomationId} at {a.BoundingRectangle} covers {b.AutomationId} at {b.BoundingRectangle}");
    }

    private static void Shoot(Window window, string name)
    {
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? "e2e-out";
        Directory.CreateDirectory(shots);
        Capture.Element(window).ToFile(Path.Join(shots, name + ".png"));
    }

    private void NoProblems(List<string> problems)
    {
        foreach (var p in problems) output.WriteLine(p);
        Assert.True(problems.Count == 0, $"{problems.Count} accessibility error(s):\n" + string.Join("\n", problems));
    }

    /// <summary>LOK-15, as far as it can be seen from outside: a sentence on one line that has less room than its letters
    /// need is cut off. A letter is counted narrow (0.36 of the font size, really about 0.5), so only clear cuts are found;
    /// the screenshots show the rest.</summary>
    private static void NoSentenceIsCut(Window window, params string[] parts)
    {
        var cut = new List<string>();
        foreach (var part in parts)
            foreach (var text in Find(window, part).FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Where(t => !t.IsOffscreen))
            {
                var said = text.Name ?? "";
                var at = text.BoundingRectangle;
                if (said.Count(c => c == ' ') < 4 || said.Contains('\n') || at.Height is 0 or >= 30) continue; // one line only
                if (at.Width < said.Length * 0.36 * (at.Height / 1.33)) cut.Add($"{part}: \"{said}\" has only {at.Width} x {at.Height}");
            }
        Assert.True(cut.Count == 0, "cut off:\n" + string.Join("\n", cut));
    }

    // ---- Clean up ----

    // Requirement: LOK-12, LOK-13, LOK-14, LOK-15, HLD-11
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void LOK_13_Clean_up_shows_one_category_and_the_side_panel(string theme)
    {
        var sandbox = LayoutSandbox();
        try
        {
            var window = CleanupIn(theme, sandbox);
            var problems = new List<string>();
            SeenWhole(window, "HoldingCard"); // HLD-11: before any look
            Look(window);

            // LOK-13: the first category that holds something is open; four cards, each with a size.
            WaitUntil(() => Chosen(window, "CategorySafe"), 10);
            foreach (var id in CategoryIds)
                Assert.Matches(@"\d\s?(bytes|KB|MB|GB|TB)\b", SeenWhole(window, id).Name);

            // LOK-14: its first place is there without scrolling.
            var main = Find(window, "CleanupMain");
            Assert.True(!main.Patterns.Scroll.IsSupported || main.Patterns.Scroll.Pattern.VerticalScrollPercent.Value <= 0, "not scrolled");
            SeenWhole(window, "Tick-user-temp");

            // LOK-12, HLD-11: the panel is there, says that nothing is ticked, and covers nothing.
            var ticked = SeenWhole(window, "TickedCard");
            var holding = SeenWhole(window, "HoldingCard");
            Assert.StartsWith("Nothing selected", TextOf(SeenWhole(window, "TickedText")), StringComparison.Ordinal);
            Assert.False(Find(window, "CleanupReview").IsEnabled);
            Assert.True(Seen(window, "HoldingEmpty") is not null || Seen(window, "HeldNewest") is not null, "the card says what is held, or that nothing is");
            Apart(ticked, holding);
            foreach (var card in new[] { ticked, holding })
                foreach (var id in new[] { "CategorySafe", "CategoryAdmin", "Tick-user-temp", "CleanupLook", "TickAllSafe" })
                    Apart(card, Find(window, id));
            NoSentenceIsCut(window, "CleanupMain", "TickedCard", "HoldingCard");
            Shoot(window, theme + "-30-CleanUp");
            problems.AddRange(Scan(_app!.ProcessId, $"clean up {theme}"));

            // LOK-13: a click shows the other category's places only.
            Assert.Null(Seen(window, "Tick-duplicates"));
            Find(window, "CategoryYours").Click();
            WaitUntil(() => Seen(window, "Tick-duplicates") is not null, 10);
            Assert.True(Chosen(window, "CategoryYours"));
            Assert.Null(Seen(window, "Tick-user-temp"));
            NoSentenceIsCut(window, "CleanupMain");
            problems.AddRange(Scan(_app.ProcessId, $"clean up, your files {theme}"));
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>The two cards under the list are equally high (inbox 150); their height.</summary>
    private static int CardsAreEven(Window window)
    {
        var (ticked, holding) = (Find(window, "TickedCard").BoundingRectangle, Find(window, "HoldingCard").BoundingRectangle);
        Assert.InRange(holding.Top - ticked.Top, -1, 1);
        Assert.InRange(holding.Height - ticked.Height, -1, 1);
        return ticked.Height;
    }

    /// <summary>The smallest window: what is ticked and Review stay in view, also at the end of the list, and everything else
    /// can still be reached.</summary>
    // Requirement: LOK-12, LOK-13, LOK-15
    [ScreenTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void LOK_12_nothing_is_lost_in_a_narrow_window(string theme)
    {
        var sandbox = LayoutSandbox();
        try
        {
            var window = CleanupIn(theme, sandbox);
            window.Patterns.Transform.Pattern.Resize(820, 560);
            WaitUntil(() => window.BoundingRectangle is { Width: <= 830, Height: <= 570 }, 5);
            Look(window);
            Tick(window, "Tick-user-temp");
            WaitUntil(() => TextOf(Find(window, "TickedText")).StartsWith("1 selected", StringComparison.Ordinal), 5);

            void AlwaysThere()
            {
                var said = SeenWhole(window, "TickedText");
                var review = SeenWhole(window, "CleanupReview");
                Assert.StartsWith("1 selected", TextOf(said), StringComparison.Ordinal);
                Assert.True(review.IsEnabled);
                Apart(said, review);
                // A box half scrolled away counts only as far as it is drawn.
                var drawn = Find(window, "CleanupMain").BoundingRectangle;
                foreach (var box in (window.FindFirstDescendant(cf => cf.ByAutomationId("CleanupGroups"))?.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox)) ?? []).Where( // no list in an empty category
                    b => !b.IsOffscreen))
                {
                    var under = Rectangle.Intersect(Rectangle.Intersect(box.BoundingRectangle, drawn), review.BoundingRectangle);
                    Assert.True(under.Width <= 1 || under.Height <= 1, $"Review covers {box.AutomationId}");
                }
            }
            AlwaysThere();
            var high = CardsAreEven(window);
            Assert.True(high <= 110, $"with one place ticked and nothing held the cards are low (inbox 150), not {high}");
            Shoot(window, theme + "-31-CleanUp-narrow");
            NoSentenceIsCut(window, "CleanupMain", "TickedCard");
            var problems = Scan(_app!.ProcessId, $"clean up, narrow {theme}").ToList();

            // Nothing lies outside to the side, and the end of the list leaves the ticked places in view.
            var main = Find(window, "CleanupMain");
            if (main.Patterns.Scroll.PatternOrDefault is { } scroll)
            {
                Assert.False(scroll.HorizontallyScrollable.Value, "no scrolling to the side");
                if (scroll.VerticallyScrollable.Value)
                {
                    scroll.SetScrollPercent(-1, 100);
                    WaitUntil(() => scroll.VerticalScrollPercent.Value > 90, 5);
                    AlwaysThere();
                }
            }

            // Every tab and every button comes into view when the keyboard reaches it.
            foreach (var id in CategoryIds.Concat(["CleanupLook", "TickAllSafe", "ShowLog", "Untick-user-temp"]))
            {
                if (Find(window, id) is { IsEnabled: true } reached) reached.Focus(); // the only Safe place is ticked: its button is off
                WaitUntil(() => Seen(window, id) is { } e && window.BoundingRectangle.Contains(e.BoundingRectangle), 5);
                AlwaysThere();
            }
            Choose(window, "CategoryYours");
            WaitUntil(() => Find(window, "Tick-duplicates") is not null, 5);
            AlwaysThere(); // the tick of the other category
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>The arrow keys change the category; ticks of every category stay, are counted on the cards and are listed in
    /// the panel, where each can be taken back; "Tick all Safe places" ticks only those, whichever category is open.</summary>
    // Requirement: LOK-11, LOK-12, LOK-13, NEV-06
    [ScreenFact]
    public void LOK_13_the_arrow_keys_change_the_category_and_ticks_stay()
    {
        var sandbox = LayoutSandbox();
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            WaitUntil(() => Chosen(window, "CategorySafe"), 10);
            Find(window, "CategorySafe").Focus();
            Keyboard.Type(VirtualKeyShort.RIGHT);
            WaitUntil(() => Chosen(window, "CategoryCheck") && Seen(window, "Tick-user-temp") is null, 5);
            Keyboard.Type(VirtualKeyShort.RIGHT);
            WaitUntil(() => Chosen(window, "CategoryYours") && Seen(window, "Tick-duplicates") is not null && Seen(window, "DuplicateSize") is not null, 5);

            // LOK-11: pressed while "Your files" is open.
            Find(window, "TickAllSafe").AsButton().Invoke();
            string[] Listed() => (window.FindFirstDescendant(cf => cf.ByAutomationId("SelectedList"))?.FindAllDescendants() ?? [])
                .Select(e => e.Properties.AutomationId.ValueOrDefault ?? "").Where(id => id.StartsWith("Untick-", StringComparison.Ordinal))
                .Select(id => id["Untick-".Length..]).Distinct().ToArray();
            WaitUntil(() => Listed().Contains("user-temp"), 10);
            var safe = Listed();
            Assert.All(safe, id => Assert.Equal(CleanupRisk.Safe, CleanupCatalog.All.Single(l => l.Id == id).Risk));
            Assert.True(Find(window, "Tick-duplicates").AsCheckBox().IsChecked != true);

            Tick(window, "Tick-duplicates");
            int Said() => Regex.Match(TextOf(Find(window, "TickedText")), @"^(\d+) selected · [\d.,]+ (B|KB|MB|GB|TB)\b") is { Success: true } m
                ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
            WaitUntil(() => Said() == safe.Length + 1 && Listed().Contains("duplicates"), 5);
            Assert.True(Find(window, "CleanupReview").IsEnabled);

            void Card(string category, int count) =>
                WaitUntil(() => Find(window, category).Name.Contains(Texts.English.CategoryTicked(count, true), StringComparison.OrdinalIgnoreCase), 5);
            Card("CategorySafe", safe.Length);
            Card("CategoryYours", 1);
            Choose(window, "CategorySafe");
            WaitUntil(() => Seen(window, "Tick-user-temp") is not null, 5);
            Assert.True(Find(window, "Tick-user-temp").AsCheckBox().IsChecked == true, "the tick stayed");
            Shoot(window, "light-32-CleanUp-ticked");
            var problems = Scan(_app!.ProcessId, "clean up, ticked").ToList();

            // The cross takes back a tick of a category that is not open.
            Find(window, "Untick-duplicates").AsButton().Invoke();
            WaitUntil(() => Said() == safe.Length && !Listed().Contains("duplicates"), 5);
            Card("CategoryYours", 0);
            Card("CategorySafe", safe.Length);

            // NEV-06: where places hold something and none has a tick box, the card says "look only", never "0 ticked".
            foreach (var id in CategoryIds)
            {
                Choose(window, id);
                var name = Find(window, id).Name;
                output.WriteLine("card: " + name);
                var all = window.FindFirstDescendant(cf => cf.ByAutomationId("CleanupGroups"))?.FindAllDescendants() ?? [];
                var boxes = all.Any(e => (e.Properties.AutomationId.ValueOrDefault ?? "").StartsWith("Tick-", StringComparison.Ordinal));
                var holds = all.Any(e => Regex.IsMatch(e.Properties.Name.ValueOrDefault ?? "", @"^[\d.,]*[1-9][\d.,]* (KB|MB|GB|TB)$"));
                if (boxes) Assert.DoesNotContain("look only", name, StringComparison.OrdinalIgnoreCase);
                else if (holds) { Assert.Contains("look only", name, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("ticked", name, StringComparison.OrdinalIgnoreCase); }
            }
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>Two batches: the card shows the newer one and leads to the other; files, batches and the log open in the main
    /// part, with a way back to the places; Restore on the card puts back the newest batch only.</summary>
    // Requirement: HLD-11, HLD-06, ACT-09, LOK-12
    [ScreenFact]
    public void HLD_11_the_holding_card_shows_the_newest_batch_and_opens_the_rest_beside_it()
    {
        var sandbox = LayoutSandbox();
        var first = Directory.GetFiles(Path.Join(sandbox, "AppData", "Local", "Temp"), "*.tmp", SearchOption.AllDirectories);
        try
        {
            var window = CleanupIn("light", sandbox);
            void Hold(string[] files)
            {
                Tick(window, "Tick-user-temp");
                Find(window, "CleanupReview").AsButton().Invoke();
                WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
                Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true);
                Find(window, "CleanupAct").AsButton().Invoke();
                WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("to the holding area on drive", StringComparison.Ordinal), 300);
                Assert.All(files, f => Assert.False(File.Exists(f), f));
                Find(window, "CleanupBack").AsButton().Invoke();
                Looked(window);
            }
            Look(window);
            Hold(first);
            var second = Enumerable.Range(0, 7).Select(i => OldFile(sandbox, $@"AppData\Local\Temp\later\later{i}.tmp", 3000 + i)).ToArray();
            Look(window);
            Hold(second);

            var card = SeenWhole(window, "HoldingCard");
            Assert.True(TextOf(SeenWhole(window, "HeldNewest")).Length > 0);
            Assert.Null(Seen(window, "HoldingEmpty"));
            Assert.Matches(@"^(1 more batch|([2-9]|[1-9]\d+) more batches)$", TextOf(SeenWhole(window, "HeldMore")));
            var problems = Scan(_app!.ProcessId, "clean up, two batches held").ToList();

            // In a narrow window the cards under the list stay even, and what the card says is not cut off.
            var size = window.BoundingRectangle;
            window.Patterns.Transform.Pattern.Resize(820, 700);
            WaitUntil(() => window.BoundingRectangle.Width <= 830 && Find(window, "TickedCard").BoundingRectangle.Top == Find(window, "HoldingCard").BoundingRectangle.Top, 5);
            CardsAreEven(window);
            SeenWhole(window, "HeldNewest");
            SeenWhole(window, "HeldRestore");
            SeenWhole(window, "ShowLog");
            NoSentenceIsCut(window, "HoldingCard");
            Shoot(window, "light-40-CleanUp-narrow-held");
            problems.AddRange(Scan(_app!.ProcessId, "clean up, narrow, two batches held"));
            window.Patterns.Transform.Pattern.Resize(size.Width, size.Height);
            WaitUntil(() => Math.Abs(window.BoundingRectangle.Width - size.Width) <= 2, 5); // on a small screen this is still the narrow layout

            // In the main part, beside the card; the panel keeps showing what is ticked (LOK-12); PlacesBack returns.
            void Beside(string button, string opens, string name, Action look)
            {
                Find(window, button).AsButton().Invoke();
                WaitUntil(() => Seen(window, opens) is not null, 15);
                Apart(Find(window, "CleanupMain"), SeenWhole(window, "HoldingCard")); // the part that is drawn: a long list goes on below it, scrolled away
                Assert.Null(Seen(window, "CleanupGroups")); // instead of the places
                SeenWhole(window, "TickedText");
                look();
                Shoot(window, name);
                problems.AddRange(Scan(_app!.ProcessId, name));
                SeenWhole(window, "PlacesBack").AsButton().Invoke();
                WaitUntil(() => Seen(window, opens) is null && Seen(window, "CategorySafe") is not null && Seen(window, "CleanupGroups") is not null, 10);
            }
            Beside("HeldFiles", "HeldFileList", "light-33-Held-files", () =>
                WaitUntil(() => Find(window, "HeldFileList").FindAllDescendants().Any(e => (e.Properties.Name.ValueOrDefault ?? "").Contains("later", StringComparison.Ordinal)), 10));
            Beside("HeldMore", "HeldList", "light-34-Held-batches", () =>
                WaitUntil(() => Find(window, "HeldList").FindAllDescendants(cf => cf.ByAutomationId("BatchRestore")).Length >= 2, 10));
            Beside("ShowLog", "LogText", "light-35-Log", () =>
            {
                LogShown(window);
                Assert.Contains("Holding area", TextOf(Find(window, "LogText")), StringComparison.Ordinal);
                Assert.True(SeenWhole(window, "CopyLog").IsEnabled);
            });

            Find(window, "HeldRestore").AsButton().Invoke();
            WaitUntil(() => TextOf(Find(window, "HoldingResult")).Contains("Restored:", StringComparison.Ordinal), 120);
            Assert.All(second, f => Assert.True(File.Exists(f), f));
            Assert.All(first, f => Assert.False(File.Exists(f), f)); // the older batch stays held
            WaitUntil(() => Seen(window, "HeldNewest") is not null, 10); // and is the newest now
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    // ---- Review ----

    /// <summary>A small triangle opens and closes a folder, a small pin with "Keep" keeps a copy: big enough to hit, with a
    /// word or a hint, and heard with the path they belong to.</summary>
    // Requirement: REV-08, REV-05
    [ScreenFact]
    public void REV_08_the_signs_in_the_review_rows_are_big_enough_and_have_names()
    {
        var (sandbox, _) = OldTempFiles(1, 100);
        foreach (var place in new[] { "Downloads", "Documents" })
        {
            OldFile(sandbox, place + @"\Project\one.bin", 11 << 20, 1);
            OldFile(sandbox, place + @"\Project\two.bin", 11 << 20, 2);
            OldFile(sandbox, place + @"\Project\three.bin", 11 << 20, 3);
            OldFile(sandbox, place + @"\single.bin", 11 << 20, 4);
        }
        try
        {
            var window = CleanupIn("light", sandbox);
            Look(window);
            Choose(window, "CategoryYours");
            Tick(window, "Tick-duplicates");
            Find(window, "CleanupReview").AsButton().Invoke();
            var list = Find(window, "ReviewList");
            AutomationElement[] Signs(string id) => list.FindAllDescendants(cf => cf.ByAutomationId(id)).Where(e => !e.IsOffscreen).ToArray();
            WaitUntil(() => Signs("RowFold").Length >= 2 && Signs("RowKeep").Length >= 1, 120);

            void GoodSign(AutomationElement sign)
            {
                var at = sign.BoundingRectangle;
                Assert.True(at.Width >= 24 && at.Height >= 24, $"\"{sign.Name}\" is only {at.Width} x {at.Height}");
                Assert.False(string.IsNullOrWhiteSpace(sign.Name), "a sign without a name for screen readers");
                var words = sign.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Select(t => t.Name ?? "")
                    .Append(sign.Properties.HelpText.ValueOrDefault ?? "");
                Assert.True(words.Any(w => Regex.IsMatch(w, @"\p{L}{2,}")), $"\"{sign.Name}\" has neither a word nor a hint");
            }
            Assert.All(Signs("RowFold"), s => { GoodSign(s); Assert.EndsWith(", now closed", s.Name, StringComparison.Ordinal); });
            Assert.All(Signs("RowKeep"), s =>
            {
                GoodSign(s);
                Assert.Contains(sandbox, s.Name, StringComparison.OrdinalIgnoreCase); // which copy
                Assert.Contains(s.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)), t => (t.Name ?? "").Trim() == "Keep");
            });
            Shoot(window, "light-36-Review-signs");
            var problems = Scan(_app!.ProcessId, "review signs").ToList();

            // The triangle opens and closes, and says so.
            bool FileRow() => list.FindAllChildren().Any(i => (i.Name ?? "").Contains(@"\Project\one.bin", StringComparison.OrdinalIgnoreCase));
            Assert.False(FileRow(), "closed at first");
            Signs("RowFold")[0].AsButton().Invoke();
            WaitUntil(() => FileRow() && Signs("RowFold").Any(s => s.Name.EndsWith(", now open", StringComparison.Ordinal)), 10);
            Assert.All(Signs("RowFold"), GoodSign);
            problems.AddRange(Scan(_app.ProcessId, "review signs, open"));
            Signs("RowFold").First(s => s.Name.EndsWith(", now open", StringComparison.Ordinal)).AsButton().Invoke();
            WaitUntil(() => !FileRow() && Signs("RowFold").All(s => s.Name.EndsWith(", now closed", StringComparison.Ordinal)), 10);
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    // ---- Space and About ----

    /// <summary>D-084 round: "Open folder" belongs to the card of the folder tree, not to the biggest files.</summary>
    [ScreenFact]
    public void Open_folder_stands_with_the_folder_tree_on_Space()
    {
        var (folder, made) = OldTempFiles(12, 5000);
        using (var big = File.OpenWrite(made[0])) big.SetLength(120L << 20); // sure to be among the biggest files
        try
        {
            var window = StartIn("light", true, "--scan", folder);
            Find(window, "TabSpace").AsTabItem().Select();
            WaitUntil(() => Find(window, "Scan").IsEnabled && TextOf(Find(window, "ScanStatus")).StartsWith("Done", StringComparison.Ordinal), 120);
            var open = Find(window, "OpenFolder").BoundingRectangle;
            // The distance between two parts of the page; 0 when they touch.
            double To(string id)
            {
                var other = Find(window, id).BoundingRectangle;
                Assert.True(other is { Width: > 0, Height: > 0 }, id + " is not shown");
                double across = Math.Max(0, Math.Max(other.Left - open.Right, open.Left - other.Right));
                double down = Math.Max(0, Math.Max(other.Top - open.Bottom, open.Top - other.Bottom));
                return Math.Sqrt(across * across + down * down);
            }
            Assert.True(open is { Width: > 0, Height: > 0 }, "Open folder is not shown");
            var tree = To("FolderTree");
            var files = To("BiggestFiles");
            output.WriteLine($"Open folder: {tree:0} from the tree, {files:0} from the biggest files");
            Shoot(window, "light-37-Space");
            Assert.True(tree < files, $"nearer to the biggest files ({files:0}) than to the tree ({tree:0})");
            NoProblems(Scan(_app!.ProcessId, "space, open folder").ToList());
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(folder);
        }
    }

    /// <summary>The button beside the folder list names the folder it opens, with the full path as its hint. A selected file
    /// counts with its folder, and the last selection wins, also when the same row is chosen again. Off, and called
    /// "Open folder", while nothing is selected. The button is not pressed: it would open Explorer.</summary>
    // Requirement: SPC-07
    [ScreenFact]
    public void SPC_07_the_open_button_names_the_folder_selected_last()
    {
        var folder = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        const string films = "Alpha films", music = "my_music"; // an underscore must not vanish as a shortcut key
        var longName = "Pictures of the long journey " + new string('z', 50);
        var size = 40;
        foreach (var (place, file) in new[] { (films, "film.bin"), (music, "song.bin"), (longName, "photo.bin") })
        {
            Directory.CreateDirectory(Path.Join(folder, place));
            using var big = File.Create(Path.Join(folder, place, file));
            big.SetLength((long)size++ << 20);
        }
        try
        {
            // Before any scan nothing is selected.
            var window = StartIn("light", true);
            Find(window, "TabSpace").AsTabItem().Select();
            var button = SeenWhole(window, "OpenFolder");
            Assert.False(button.IsEnabled, "off without a selection");
            Assert.Equal("Open folder", button.Name);
            var problems = Scan(_app!.ProcessId, "space, nothing selected").ToList();
            CloseAndWait(window);

            window = StartIn("light", true, "--scan", folder);
            Find(window, "TabSpace").AsTabItem().Select();
            WaitUntil(() => Find(window, "Scan").IsEnabled && TextOf(Find(window, "ScanStatus")).StartsWith("Done", StringComparison.Ordinal), 120);
            button = Find(window, "OpenFolder");
            Assert.Equal(button.IsEnabled, button.Name != "Open folder"); // selected by itself or not: name and state agree

            // The innermost row that shows the text; closed folders are opened to find it.
            AutomationElement? Row(string list, string text)
            {
                var rows = Find(window, list).FindAllDescendants().Where(e => e.Patterns.SelectionItem.IsSupported).ToList();
                bool Shows(AutomationElement e) => (e.Properties.Name.ValueOrDefault ?? "").Contains(text, StringComparison.Ordinal);
                var found = rows.LastOrDefault(r => Shows(r) || r.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Any(Shows));
                if (found is null)
                    foreach (var r in rows)
                        if (r.Patterns.ExpandCollapse.PatternOrDefault is { } fold && fold.ExpandCollapseState.ValueOrDefault == ExpandCollapseState.Collapsed) fold.Expand();
                return found;
            }
            void Pick(string list, string text)
            {
                AutomationElement? row = null;
                WaitUntil(() => (row = Row(list, text)) is not null, 15);
                row!.Patterns.ScrollItem.PatternOrDefault?.ScrollIntoView();
                WaitUntil(() => !row.IsOffscreen, 5);
                row.Click(); // as a user does: a row that is still marked can be chosen again
            }
            void Names(string place, string text)
            {
                WaitUntil(() => Find(window, "OpenFolder") is { IsEnabled: true } b && b.Name == text, 10);
                var hint = Find(window, "OpenFolder").Properties.HelpText.ValueOrDefault ?? "";
                Assert.True(Path.IsPathFullyQualified(hint), $"the hint is the full path, not \"{hint}\"");
                Assert.EndsWith(Path.Join(Path.GetFileName(folder), place), hint, StringComparison.OrdinalIgnoreCase);
            }

            Pick("FolderTree", films);
            Names(films, "Open " + films);
            Pick("BiggestFiles", "song.bin");
            Names(music, "Open " + music);
            Shoot(window, "light-39-Space-open-named");
            problems.AddRange(Scan(_app!.ProcessId, "space, folder named"));
            Pick("FolderTree", films); // the same row as before
            Names(films, "Open " + films);
            Pick("BiggestFiles", "song.bin"); // and the same file
            Names(music, "Open " + music);

            Pick("FolderTree", longName[..20]);
            var said = Texts.English.OpenFolderNamed(Path.Join(folder, longName));
            Assert.Contains("…", said, StringComparison.Ordinal);
            Names(longName, said);
            SeenWhole(window, "OpenFolder");
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(folder);
        }
    }

    /// <summary>The box on About shows what Windows has: also after the entry is switched off, switched on or removed from
    /// outside (Task Manager does the same in the registry) while Cetox is open. The name is "Cetox PC" on Cetox's Startup
    /// page and in Task Manager, which shows the program's file description. The runner's own entry is put back.</summary>
    // Requirement: SPC-06, NEV-06
    [ScreenFact]
    public void SPC_06_the_sign_in_check_follows_Windows_and_has_one_name()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        Assert.Equal("Cetox PC", FileVersionInfo.GetVersionInfo(Screen.Exe!).FileDescription);

        const string runPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string approvedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        using var run = Registry.CurrentUser.CreateSubKey(runPath);
        using var approved = Registry.CurrentUser.CreateSubKey(approvedPath);
        string[] Entries() => run.GetValueNames().Where(n => (run.GetValue(n) as string ?? "").Contains(Path.GetFileName(Screen.Exe!), StringComparison.OrdinalIgnoreCase)).ToArray();
        void RemoveEntries()
        {
            foreach (var n in Entries()) { run.DeleteValue(n, false); approved.DeleteValue(n, false); }
        }
        var before = Entries().Select(n => (Name: n, Command: run.GetValue(n)!, State: approved.GetValue(n))).ToList();
        try
        {
            RemoveEntries();
            var window = StartIn("light", false);
            Find(window, "TabAbout").AsTabItem().Select();
            bool On() => Find(window, "CheckAtSignIn").AsCheckBox().IsChecked == true;
            Assert.False(On(), "no entry in Windows: off");
            Find(window, "CheckAtSignIn").AsCheckBox().Toggle();
            WaitUntil(() => Entries().Length == 1 && On(), 10);
            var entry = Entries()[0];
            void Switch(bool on)
            {
                var value = StartupApproval.Set(approved.GetValue(entry) as byte[], on, DateTime.UtcNow);
                Assert.NotNull(value);
                approved.SetValue(entry, value!, RegistryValueKind.Binary);
            }

            // Switched off outside; the page comes to the front again.
            Switch(on: false);
            Find(window, "TabOverview").AsTabItem().Select();
            Find(window, "TabAbout").AsTabItem().Select();
            WaitUntil(() => !On(), 10);
            Shoot(window, "light-38-About-sign-in-off");
            var problems = Scan(_app!.ProcessId, "about, switched off outside").ToList();

            // Switched on outside; the window comes to the front again, About stays open.
            void WindowToFront()
            {
                window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Minimized);
                WaitUntil(() => window.Patterns.Window.Pattern.WindowVisualState.Value == WindowVisualState.Minimized, 5);
                window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
                window.SetForeground();
            }
            Switch(on: true);
            WindowToFront();
            WaitUntil(On, 10);

            // Removed outside.
            RemoveEntries();
            WindowToFront();
            WaitUntil(() => !On(), 10);
            Assert.Empty(Entries()); // showing it changed nothing

            // The name on the Startup page, after a new start with the check on.
            Find(window, "CheckAtSignIn").AsCheckBox().Toggle();
            WaitUntil(() => Entries().Length == 1, 10);
            CloseAndWait(window);
            window = StartIn("light", false);
            Find(window, "TabStartup").AsTabItem().Select();
            WaitUntil(() => window.FindAllDescendants(cf => cf.ByControlType(ControlType.CheckBox)).Any(b =>
                (b.Properties.AutomationId.ValueOrDefault ?? "").StartsWith("StartupTick-", StringComparison.Ordinal)
                && (b.Properties.Name.ValueOrDefault ?? "").Contains("Cetox PC", StringComparison.Ordinal)), 30);
            NoProblems(problems);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveEntries();
            foreach (var (name, command, state) in before)
            {
                run.SetValue(name, command);
                if (state is byte[] bytes) approved.SetValue(name, bytes, RegistryValueKind.Binary);
            }
        }
    }
}

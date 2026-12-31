using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;

namespace Cetox.UiTests;

/// <summary>Screen tests of the 0.16 entries (DUP-10, COD, HWA, UPD-07), written from the requirements and the names on the
/// screen, before the code (D-079).</summary>
public sealed partial class PagesTests
{
    private Window OpenAt(string tab)
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var start = new ProcessStartInfo(Screen.Exe!);
        foreach (var a in new[] { "--theme", "light" }) start.ArgumentList.Add(a);
        start.Environment["CETOX_UI_TEST"] = "1";
        _app = Application.Launch(start);
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        window.SetForeground();
        Find(window, tab).AsTabItem().Select();
        return window;
    }

    /// <summary>The answer on the screen now; "" while there is none.</summary>
    private static string CodeAnswer(Window window) =>
        window.FindFirstDescendant(cf => cf.ByAutomationId("ErrorCodeAnswer")) is { } answer ? TextOf(answer) : "";

    private void NoAccessibilityErrors(string page)
    {
        var problems = Scan(_app!.ProcessId, page).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>COD-01, COD-03: a typed and a pasted code are explained with the button and with Enter; an unknown code is
    /// called unknown; the answer always belongs to what was asked last.</summary>
    [ScreenFact]
    public void COD_01_an_error_code_is_explained_on_the_page()
    {
        const string denied = "(?i)access|permission|allow|denied|administrator|rights";
        var window = OpenAt("TabStatus");
        var box = Find(window, "ErrorCodeBox").AsTextBox(); // there at once, also while the page still reads Windows
        var explain = Find(window, "ExplainErrorCode").AsButton();

        box.Text = "Something went wrong (error 0x80070005). Try again later.";
        explain.Invoke();
        WaitUntil(() => CodeAnswer(window).Contains("0x80070005", StringComparison.Ordinal), 5);
        var first = CodeAnswer(window);
        output.WriteLine(first);
        Assert.Matches(denied, first);
        NoAccessibilityErrors("error code explained");

        // Typed on the keyboard, with Enter.
        box.Text = "";
        box.Focus();
        Keyboard.Type("80070070");
        Keyboard.Type(VirtualKeyShort.RETURN);
        WaitUntil(() => CodeAnswer(window).Contains("0x80070070", StringComparison.Ordinal), 5);
        Assert.Matches("(?i)full|space|room", CodeAnswer(window));
        Assert.DoesNotContain("0x80070005", CodeAnswer(window), StringComparison.Ordinal);

        // COD-03: says plainly that it does not know, and gives no meaning.
        box.Text = "0x8ABC1234";
        explain.Invoke();
        WaitUntil(() => CodeAnswer(window).Contains("0x8ABC1234", StringComparison.OrdinalIgnoreCase), 5);
        output.WriteLine(CodeAnswer(window));
        Assert.Matches("(?i)not know|n't know|unknown", CodeAnswer(window));

        // No code in it: says so, and the last answer does not stay as if it belonged to this.
        box.Text = "my PC is slow";
        explain.Invoke();
        WaitUntil(() => !CodeAnswer(window).Contains("0x8ABC1234", StringComparison.OrdinalIgnoreCase), 5);
        output.WriteLine(CodeAnswer(window));
        Assert.False(string.IsNullOrWhiteSpace(CodeAnswer(window)), "says that there is no code in it");

        // COD-02, STA-06: no network look was started by it.
        Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("NetworkResults")));
    }

    /// <summary>COD-01 (review of 0.16.0, 2): Ctrl+C on a Windows message box gives several lines, the first of them only dashes.</summary>
    [ScreenFact]
    public void COD_01_a_pasted_message_of_several_lines_keeps_its_code()
    {
        var window = OpenAt("TabStatus");
        var box = Find(window, "ErrorCodeBox").AsTextBox();
        PutInClipboard("---------------------------\r\nWindows Update\r\n---------------------------\r\nThere was a problem (0x80070070).\r\n");
        box.Focus();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_V);
        WaitUntil(() => box.Text.Length > 0, 5);
        Keyboard.Type(VirtualKeyShort.RETURN);
        WaitUntil(() => CodeAnswer(window).Length > 0, 5);
        Assert.Contains("0x80070070", CodeAnswer(window), StringComparison.Ordinal);
    }

    private static void PutInClipboard(string text)
    {
        var thread = new Thread(() => System.Windows.Forms.Clipboard.SetDataObject(text, copy: true, retryTimes: 20, retryDelay: 100));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)));
    }

    /// <summary>Forgets the choice, so that the test starts as a new user does and leaves nothing behind.</summary>
    private static void ForgetDuplicateSize()
    {
        var file = SettingsFile();
        if (!File.Exists(file)) return;
        var json = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        if (json.Remove("DuplicatesFromMb")) File.WriteAllText(file, json.ToJsonString());
    }

    private static bool SaysMb(string? text, int mb) => Regex.IsMatch(text ?? "", $@"(?<![\d.,]){mb}\s?MB\b");

    /// <summary>What the drop-down shows as chosen. Reading Items first makes Windows build the closed list.</summary>
    private static string ChosenSize(Window window)
    {
        var sizes = Find(window, "DuplicateSize").AsComboBox();
        _ = sizes.Items;
        return sizes.SelectedItem?.Name ?? "";
    }

    private static bool PageSays(Window window, int mb)
    {
        var about = Cetox.Core.Texts.English.DuplicatesAbout(mb);
        return window.FindAllDescendants().Any(e => (e.Properties.Name.ValueOrDefault ?? "").Contains(about, StringComparison.Ordinal));
    }

    /// <summary>DUP-10: 10 MB at first; another size is chosen, the page says it, the review lists by it, and it is still
    /// chosen after Cetox was closed and started again.</summary>
    [ScreenFact]
    public void DUP_10_the_size_is_chosen_said_used_and_remembered()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Join(sandbox, "AppData", "Local", "Temp"));
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        string Put(string relative, long size, byte first)
        {
            var path = Path.Join(sandbox, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var f = File.Create(path))
            {
                f.WriteByte(first);
                f.SetLength(size);
            }
            File.SetCreationTimeUtc(path, DateTime.UtcNow.AddDays(-20));
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-20));
            return path;
        }
        Put(@"Documents\clip.mp4", 2L << 20, 1);
        var small = Put(@"Downloads\clip.mp4", 2L << 20, 1);
        Put(@"Documents\film.mp4", 12L << 20, 2);
        var big = Put(@"Downloads\film.mp4", 12L << 20, 2);
        bool Listed(Window w, string path) => Find(w, "ReviewList").FindAllDescendants()
            .Any(e => (e.Properties.Name.ValueOrDefault ?? "").Contains(path, StringComparison.OrdinalIgnoreCase));
        ForgetDuplicateSize();
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            Find(window, "CategoryYours").AsTabItem().Select(); // the choice stands with the places it is for (LOK-13)
            var names = Find(window, "DuplicateSize").AsComboBox().Items.Select(i => i.Name).ToList();
            output.WriteLine("sizes: " + string.Join(" | ", names));
            Assert.Equal(4, names.Count);
            foreach (var (mb, i) in new[] { 1, 5, 10, 50 }.Select((mb, i) => (mb, i))) Assert.True(SaysMb(names[i], mb), names[i]);
            Assert.True(SaysMb(ChosenSize(window), 10), "10 MB at first, not " + ChosenSize(window));
            Assert.True(PageSays(window, 10), "the page says 10 MB");

            // 50 and then 1, one after the other: the page follows, and the last choice counts.
            Find(window, "DuplicateSize").AsComboBox().Select(3);
            WaitUntil(() => PageSays(window, 50) && !PageSays(window, 10), 10);
            Find(window, "DuplicateSize").AsComboBox().Select(0);
            WaitUntil(() => PageSays(window, 1) && !PageSays(window, 50), 10);
            NoAccessibilityErrors("size of duplicates");

            // The page now says 1 MB, so what it lists must be from 1 MB (NEV-06). Look is pressed again only when Cetox
            // offers nothing to tick any more; if the old result can still be ticked, it has to be a right one.
            WaitUntil(() => Find(window, "CleanupLook").IsEnabled, 300);
            if (window.FindFirstDescendant(cf => cf.ByAutomationId("Tick-duplicates")) is not { IsEnabled: true }) Look(window);
            Tick(window, "Tick-duplicates");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Listed(window, big), 120);
            Assert.True(Listed(window, small), "a duplicate of 2 MB is listed from 1 MB on");
            CloseAndWait(window);

            window = OpenCleanup(sandbox);
            Find(window, "CategoryYours").AsTabItem().Select();
            Assert.True(SaysMb(ChosenSize(window), 1), "remembered: 1 MB, not " + ChosenSize(window));
            Look(window);
            Find(window, "CategoryYours").AsTabItem().Select();
            Assert.True(PageSays(window, 1), "the page says the remembered size");
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            try { if (_app is not null) WaitUntil(() => _app.HasExited, 30); } // it may save its settings while closing
            finally
            {
                ForgetDuplicateSize();
                RemoveSandbox(sandbox);
            }
        }
    }

    /// <summary>HWA-01 to HWA-04: the advice is on the page: one piece about memory, at least one about a drive, each with
    /// words a screen reader can read, and no maker or shop.</summary>
    [ScreenFact]
    public void HWA_01_the_hardware_advice_is_on_the_page()
    {
        var window = OpenAt("TabStatus");
        List<string> Items() => window.FindFirstDescendant(cf => cf.ByAutomationId("HardwareAdvice")) is { } list
            ? list.FindAllChildren(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.ListItem))
                .Select(i => string.Join("\n", i.FindAllDescendants().Prepend(i).Select(e => e.Properties.Name.ValueOrDefault ?? ""))).ToList()
            : [];
        WaitUntil(() => Items().Count >= 2, 60); // Windows is asked about its drives first
        var items = Items();
        foreach (var i in items) output.WriteLine(i + "\n");
        Assert.All(items, i => Assert.False(string.IsNullOrWhiteSpace(i)));
        Assert.Single(items, i => Regex.IsMatch(i, @"\bmemory\b", RegexOptions.IgnoreCase));
        Assert.Contains(items, i => Regex.IsMatch(i, @"\b[A-Z]:"));
        Assert.All(items, i => Assert.DoesNotMatch(@"(?i)\b(Samsung|Crucial|Kingston|Western Digital|Seagate|SanDisk|Toshiba|Intel|Amazon|eBay)\b|https?:", i));
        NoAccessibilityErrors("hardware advice");
    }

    /// <summary>UPD-07: from the click on the page shows that it is checking, and within 20 seconds it has an answer or says
    /// that it could not check.</summary>
    [ScreenFact]
    public void UPD_07_a_check_shows_at_once_that_it_runs_and_ends_within_20_seconds()
    {
        var window = OpenAt("TabAbout");
        string Said() => window.FindFirstDescendant(cf => cf.ByAutomationId("UpdateResult")) is { } result ? TextOf(result) : "";
        static bool Checking(string said) => said.Contains("checking", StringComparison.OrdinalIgnoreCase);
        var before = Said();
        Find(window, "CheckUpdates").AsButton().Invoke();
        var clicked = Stopwatch.StartNew();
        var sign = before;
        while (clicked.Elapsed < TimeSpan.FromSeconds(1) && (sign == before || sign.Length == 0)) sign = Said();
        output.WriteLine($"after {clicked.ElapsedMilliseconds} ms: \"{sign}\"");
        Assert.True(sign != before && sign.Length > 0, "a sign within a second"); // "Checking", or already the answer
        while (clicked.Elapsed < TimeSpan.FromSeconds(22) && Checking(sign)) sign = Said(); // 20 s, and 2 for reading the screen
        output.WriteLine($"after {clicked.ElapsedMilliseconds} ms: \"{sign}\"");
        Assert.False(Checking(sign) || string.IsNullOrWhiteSpace(sign), "an answer, or that it could not check, within 20 seconds");
    }
}

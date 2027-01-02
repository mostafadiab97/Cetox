using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;

namespace Cetox.UiTests;

/// <summary>0.14: cleaning by keyboard, and a Cetox that is ended hard in the middle of a batch.</summary>
public sealed partial class PagesTests
{
    /// <summary>A sandbox with old temporary files, all dated back three days.</summary>
    private static (string Sandbox, List<string> Files) OldTempFiles(int count, int bytes)
    {
        var sandbox = Path.Join(Path.GetTempPath(), "cetox-sandbox-" + Guid.NewGuid().ToString("N")[..8]);
        var temp = Path.Join(sandbox, "AppData", "Local", "Temp");
        var old = DateTime.UtcNow.AddDays(-3);
        var files = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var f = Path.Join(temp, $"t{i % 6}", $"old{i}.tmp");
            Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            File.WriteAllBytes(f, new byte[bytes + i]);
            File.SetCreationTimeUtc(f, old);
            File.SetLastWriteTimeUtc(f, old);
            files.Add(f);
        }
        foreach (var folder in files.Select(f => Path.GetDirectoryName(f)!).Distinct())
        {
            Directory.SetCreationTimeUtc(folder, old);
            Directory.SetLastWriteTimeUtc(folder, old);
        }
        File.WriteAllText(Path.Join(sandbox, ".cetox-sandbox"), "UI test");
        return (sandbox, files);
    }

    private Window OpenCleanup(string sandbox)
    {
        var start = new ProcessStartInfo(Screen.Exe!);
        foreach (var a in new[] { "--theme", "light", "--sandbox", sandbox }) start.ArgumentList.Add(a);
        start.Environment["CETOX_UI_TEST"] = "1";
        _app = Application.Launch(start);
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        window.SetForeground();
        Find(window, "TabCleanup").AsTabItem().Select();
        return window;
    }

    /// <summary>Second review U-08, F-13, U-09, F-04: the focus follows the page (review, back, result), Esc is Back,
    /// "Tick all Safe places" ticks only those, tick boxes say size and risk, and after the Recycle Bin its button is there.</summary>
    // Requirement: WND-07
    [ScreenFact]
    public void Cleaning_works_from_the_keyboard()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var (sandbox, files) = OldTempFiles(30, 2000);
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            var all = Find(window, "TickAllSafe").AsButton();
            all.Focus();
            Keyboard.Type(VirtualKeyShort.SPACE);
            var box = Find(window, "Tick-user-temp").AsCheckBox();
            WaitUntil(() => box.IsChecked == true, 10);
            Assert.Matches(@"^Clean .+, .+ KB, Safe", box.Name);

            Find(window, "CleanupReview").Focus();
            Keyboard.Type(VirtualKeyShort.RETURN);
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            string Focused() => _automation.FocusedElement() is { } f ? f.Properties.AutomationId.ValueOrDefault ?? "" : "";
            bool InList() { var list = Find(window, "ReviewList").BoundingRectangle; return Focused() == "ReviewList" || _automation.FocusedElement() is { } f && list.Contains(f.BoundingRectangle); }
            WaitUntil(InList, 10);
            Keyboard.Type(VirtualKeyShort.ESCAPE);
            WaitUntil(() => Focused() == "CleanupReview", 10);
            Assert.True(Find(window, "Tick-user-temp").AsCheckBox().IsChecked == true, "Esc is Back: the ticks stay");

            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Find(window, "WayRecycle").AsRadioButton().IsChecked = true;
            var contents = files.ToDictionary(f => f, File.ReadAllBytes);
            Find(window, "CleanupAct").Focus();
            Keyboard.Type(VirtualKeyShort.SPACE);
            WaitUntil(() => TextOf(Find(window, "ResultText")).Contains("In the Recycle Bin:", StringComparison.Ordinal), 300);
            Assert.Contains("comes free when the Recycle Bin is emptied", TextOf(Find(window, "ResultText")), StringComparison.Ordinal);
            WaitUntil(() => Focused() == "ShowWhich", 10);
            Assert.True(Find(window, "OpenRecycleBin").IsEnabled);
            Assert.All(contents, c => Cetox.Tests.Shared.RealBin.Holds(c.Key, c.Value)); // NEV-05
            var problems = Scan(_app!.ProcessId, "result after the Recycle Bin").ToList();
            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>Review R-12: Windows shuts down while Cetox moves files. The test asks every window of Cetox, as Windows does. Cetox
    /// agrees, ends by itself within Windows' five seconds and without a box; the batch has its result, so the next start
    /// finds nothing unfinished, and every file is in its place or held.</summary>
    // Requirement: ACT-11, NEV-09
    [ScreenFact]
    public void A_shutdown_in_the_middle_of_a_batch_stops_it_cleanly()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var (sandbox, files) = OldTempFiles(4000, 3000);
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true);
            using var cetox = Process.GetProcessById(_app!.ProcessId);
            var windows = SessionEnd.WindowsOf(cetox.Id);
            Find(window, "CleanupAct").AsButton().Invoke();
            var until = DateTime.UtcNow.AddSeconds(60);
            while (files.Count(File.Exists) > files.Count - 400 && DateTime.UtcNow < until) { } // well under way
            var asked = Stopwatch.StartNew();
            var answers = windows.Select(SessionEnd.Ask).ToList();
            foreach (var a in answers) output.WriteLine($"{a.Answer} after {asked.ElapsedMilliseconds} ms: {a.Window}");
            Assert.True(cetox.WaitForExit(5000), "Cetox did not end by itself"); // a window that gave no answer must be gone by now
            // Only Cetox's own windows count: Windows' text input windows (IME, MSCTFIME UI) say no while they are being closed.
            var own = answers.Where(a => a.Window.StartsWith("HwndWrapper[Cetox", StringComparison.Ordinal)).ToList();
            Assert.DoesNotContain(own, a => a.Answer == "no");
            Assert.Contains(own, a => a.Answer == "yes");
            output.WriteLine($"ended after {asked.ElapsedMilliseconds} ms");
            Assert.True(asked.Elapsed < TimeSpan.FromSeconds(5), "Windows calls a program stuck after five seconds");
            _app.Dispose();
            _app = null;
            var stayed = files.Count(File.Exists);
            output.WriteLine($"{files.Count - stayed:N0} of {files.Count:N0} files were moved");
            Assert.InRange(stayed, 1, files.Count - 200); // really in the middle

            window = OpenCleanup(sandbox);
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRestore")) is { IsEnabled: true }, 60);
            Thread.Sleep(2000); // the look for unfinished batches at start would have spoken by now
            Assert.Null(Seen(window, "ReconciledNote"));
            Find(window, "HeldRestore").AsButton().Invoke();
            WaitUntil(() => files.All(File.Exists), 300);
            for (var i = 0; i < files.Count; i += 97) Assert.Equal(3000 + i, new FileInfo(files[i]).Length);
            WaitUntil(() => TextOf(Find(window, "HoldingResult")).Contains("Restored:", StringComparison.Ordinal), 300);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }

    /// <summary>The question Windows asks every top window before it ends the session (WM_QUERYENDSESSION).</summary>
    private static class SessionEnd
    {
        private delegate bool Each(IntPtr window, IntPtr data);

        public static List<IntPtr> WindowsOf(int process)
        {
            var found = new List<IntPtr>();
            EnumWindows((w, _) =>
            {
                if (GetWindowThreadProcessId(w, out var id) == 0) return true;
                if (id == process) found.Add(w);
                return true;
            }, IntPtr.Zero);
            return found;
        }

        /// <summary>"yes", "no", or that no answer came (a window that is closed while it is asked gives none), and the window's class.</summary>
        public static (string Answer, string Window) Ask(IntPtr window)
        {
            var name = new char[200];
            var title = new string(name, 0, GetClassName(window, name, name.Length));
            var came = SendMessageTimeout(window, 0x0011, IntPtr.Zero, IntPtr.Zero, 0, 10_000, out var answer) != IntPtr.Zero;
            var error = System.Runtime.InteropServices.Marshal.GetLastPInvokeError();
            return (!came ? $"no answer (error {error})" : answer != IntPtr.Zero ? "yes" : "no", title.Length > 0 ? title : "a window that is gone");
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window, [System.Runtime.InteropServices.Out] char[] name, int length);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        private static extern bool EnumWindows(Each each, IntPtr data);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out int process);

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr w, IntPtr l, uint flags, uint milliseconds, out IntPtr answer);
    }

    /// <summary>Close-out plan, "power loss": Cetox is ended hard while it moves files to the holding area. Every file is
    /// then either in its place or held, the next start says what happened, and Restore brings all of them back.</summary>
    // Requirement: NEV-09
    [ScreenFact]
    public void A_hard_stop_in_the_middle_of_a_batch_loses_nothing()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var (sandbox, files) = OldTempFiles(4000, 3000);
        try
        {
            var window = OpenCleanup(sandbox);
            Look(window);
            Tick(window, "Tick-user-temp");
            Find(window, "CleanupReview").AsButton().Invoke();
            WaitUntil(() => Find(window, "CleanupAct").IsEnabled, 60);
            Assert.True(Find(window, "WayHolding").AsRadioButton().IsChecked == true);
            Find(window, "CleanupAct").AsButton().Invoke();
            var until = DateTime.UtcNow.AddSeconds(60);
            while (files.Count(File.Exists) > files.Count - 400 && DateTime.UtcNow < until) { } // well under way
            _app!.Kill();
            _app.Dispose();
            _app = null;
            Thread.Sleep(1000);
            var stayed = files.Count(File.Exists);
            output.WriteLine($"ended hard: {files.Count - stayed:N0} of {files.Count:N0} files were moved");
            Assert.InRange(stayed, 1, files.Count - 200); // really in the middle

            window = OpenCleanup(sandbox);
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRestore")) is not null, 60);
            WaitUntil(() => TextOf(Find(window, "ReconciledNote")).Contains("left alone", StringComparison.Ordinal), 30);
            output.WriteLine(TextOf(Find(window, "ReconciledNote")));
            // Inbox 102: Stop answers at once (the button is off, the line says so) and the restore ends soon after.
            Find(window, "HeldRestore").AsButton().Invoke();
            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HoldStop")) is { IsOffscreen: false, IsEnabled: true }, 30);
            var stop = Find(window, "HoldStop").AsButton();
            var line = Find(window, "HoldingResult");
            stop.Invoke();
            var clicked = Stopwatch.StartNew();
            var said = "";
            while (clicked.Elapsed < TimeSpan.FromSeconds(1) && said.Length == 0)
                if (TextOf(line) is { } now && (now.StartsWith("Stopping", StringComparison.Ordinal) || now.Contains("Restored:", StringComparison.Ordinal))) said = now;
            output.WriteLine($"Stop: after {clicked.ElapsedMilliseconds} ms \"{said}\"");
            Assert.True(said.Length > 0, "Stop gives a sign within a second");
            WaitUntil(() => TextOf(line).Contains("Restored:", StringComparison.Ordinal), 60);
            output.WriteLine($"Stop: ended after {clicked.ElapsedMilliseconds} ms: " + TextOf(line));
            Assert.Contains(files, f => !File.Exists(f)); // really stopped on the way

            WaitUntil(() => window.FindFirstDescendant(cf => cf.ByAutomationId("HeldRestore")) is { IsEnabled: true }, 30);
            Find(window, "HeldRestore").AsButton().Invoke();
            WaitUntil(() => files.All(File.Exists), 300);
            WaitUntil(() => TextOf(Find(window, "HoldingResult")).Contains("Restored:", StringComparison.Ordinal), 300);
            Assert.All(files, f => Assert.True(File.Exists(f), f));
            for (var i = 0; i < files.Count; i += 97) Assert.Equal(3000 + i, new FileInfo(files[i]).Length);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            RemoveSandbox(sandbox);
        }
    }
}

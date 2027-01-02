using System.Diagnostics;
using System.IO;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;

namespace Cetox.UiTests;

public sealed partial class PagesTests
{
    /// <summary>Temporary (inbox 169): what does "End task" on Task Manager's first page do?</summary>
    [ScreenFact]
    public void TRY_end_task_on_the_first_page_of_Task_Manager()
    {
        var shots = Environment.GetEnvironmentVariable("CETOX_SCREENSHOTS") ?? Path.GetTempPath();
        StartIn("light", true);
        using var cetox = Process.GetProcessById(_app!.ProcessId);
        _ = cetox.SafeHandle;
        Process? manager = null;
        try
        {
            Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true });
            Thread.Sleep(8000);
            manager = Process.GetProcessesByName("Taskmgr").FirstOrDefault();
            var window = _automation.GetDesktop().FindAllChildren().FirstOrDefault(w => manager is not null && w.Properties.ProcessId.ValueOrDefault == manager.Id);
            output.WriteLine($"TRY manager {manager?.Id}, window {window?.Name}");
            if (window is null) return;
            foreach (var e in window.FindAllDescendants().Where(e => !string.IsNullOrEmpty(e.Properties.Name.ValueOrDefault)).Take(150))
                output.WriteLine($"TRY {e.Properties.ControlType.ValueOrDefault} '{e.Properties.Name.ValueOrDefault}' {e.Properties.AutomationId.ValueOrDefault}");
            Capture.Screen().ToFile(Path.Join(shots, "try-1.png"));
            var row = window.FindAllDescendants().FirstOrDefault(e => (e.Properties.Name.ValueOrDefault ?? "").StartsWith("Cetox", StringComparison.Ordinal));
            if (row is null) { output.WriteLine("TRY no row"); return; }
            row.Click();
            Thread.Sleep(800);
            var end = window.FindAllDescendants().FirstOrDefault(e => e.Properties.Name.ValueOrDefault == "End task");
            output.WriteLine($"TRY button {end?.Properties.IsEnabled.ValueOrDefault}");
            if (end is not null) end.Click(); else Keyboard.Press(VirtualKeyShort.DELETE);
            output.WriteLine(cetox.WaitForExit(15000) ? $"TRY ended with exit code {cetox.ExitCode}" : "TRY still running");
            Capture.Screen().ToFile(Path.Join(shots, "try-2.png"));
        }
        catch (Exception ex) { output.WriteLine("TRY " + ex); }
        finally
        {
            try { manager?.Kill(); } catch (Exception ex) { output.WriteLine("TRY " + ex.Message); }
            Closed();
        }
    }
}

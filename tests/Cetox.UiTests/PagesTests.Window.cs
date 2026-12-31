using System.Diagnostics;
using System.Text.Json.Nodes;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace Cetox.UiTests;

/// <summary>Q65 A (D-072): Cetox opens where it was last closed. The rules for screens that are gone, other resolutions and
/// other scaling are unit tests (WindowPlaceTests): the runner has one screen.</summary>
public sealed partial class PagesTests
{
    private Window OpenRemembering(params string[] more)
    {
        var start = new ProcessStartInfo(Screen.Exe!);
        foreach (var a in new[] { "--theme", "light" }.Concat(more)) start.ArgumentList.Add(a);
        start.Environment["CETOX_UI_TEST"] = "1";
        start.Environment["CETOX_TEST_PLACE"] = "1";
        _app = Application.Launch(start);
        var window = _app.GetMainWindow(_automation, TimeSpan.FromSeconds(120));
        Assert.NotNull(window);
        Thread.Sleep(500);
        return window;
    }

    private void CloseAndWait(Window window)
    {
        window.Close();
        WaitUntil(() => _app!.HasExited, 30);
        _app!.Dispose();
        _app = null;
    }

    private static void SetPlace(JsonNode? value)
    {
        var file = SettingsFile();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var json = File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file))!.AsObject() : [];
        json.Remove("WindowPlace");
        if (value is not null) json["WindowPlace"] = value;
        File.WriteAllText(file, json.ToJsonString());
    }

    private static string Place() => JsonNode.Parse(File.ReadAllText(SettingsFile()))!["WindowPlace"]?.ToString() ?? "";

    // Requirement: WND-01
    [ScreenFact]
    public void The_window_opens_where_it_was_closed()
    {
        Assert.False(string.IsNullOrEmpty(Screen.Exe), "CETOX_EXE is not set");
        var desktop = _automation.GetDesktop().BoundingRectangle;
        void OnScreen(Window w) => Assert.True(desktop.Contains(w.BoundingRectangle), $"{w.BoundingRectangle} is not inside {desktop}");
        try
        {
            SetPlace(12345); // a damaged value: opens as if for the first time, and nothing else in the file is lost
            var before = JsonNode.Parse(File.ReadAllText(SettingsFile()))!.AsObject().Count;
            var window = OpenRemembering();
            OnScreen(window);
            Assert.InRange(Math.Abs((window.BoundingRectangle.Left + window.BoundingRectangle.Right - desktop.Width) / 2), 0, 4); // in the middle
            window.Patterns.Transform.Pattern.Resize(850, 600);
            window.Patterns.Transform.Pattern.Move(37, 21);
            Thread.Sleep(300);
            var placed = window.BoundingRectangle;
            CloseAndWait(window);
            Assert.True(JsonNode.Parse(File.ReadAllText(SettingsFile()))!.AsObject().Count >= before);
            output.WriteLine("remembered: " + Place());

            window = OpenRemembering();
            Assert.Equal(placed, window.BoundingRectangle);
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Maximized);
            Thread.Sleep(500);
            CloseAndWait(window);

            window = OpenRemembering();
            Assert.Equal(WindowVisualState.Maximized, window.Patterns.Window.Pattern.WindowVisualState.Value);
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Normal);
            Thread.Sleep(500);
            Assert.Equal(placed, window.BoundingRectangle);
            window.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Minimized);
            Thread.Sleep(500);
            CloseAndWait(window); // closed from the taskbar

            window = OpenRemembering();
            Assert.Equal(WindowVisualState.Normal, window.Patterns.Window.Pattern.WindowVisualState.Value);
            Assert.Equal(placed, window.BoundingRectangle);
            CloseAndWait(window);

            var remembered = Place();
            window = OpenRemembering("--test-sign-in"); // the sign-in check: main display, nothing remembered
            Assert.NotEqual(placed, window.BoundingRectangle);
            OnScreen(window);
            CloseAndWait(window);
            Assert.Equal(remembered, Place());

            SetPlace("9000 9000 1200 800 | 8000 8000 1920 1080 | 96 | normal"); // a screen that is not there
            window = OpenRemembering();
            OnScreen(window);
        }
        finally
        {
            try { _app?.Close(); } catch (InvalidOperationException) { }
            Thread.Sleep(1000);
            SetPlace(null);
        }
    }
}

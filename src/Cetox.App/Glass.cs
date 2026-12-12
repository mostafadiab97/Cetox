using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using Cetox.Core.Look;
using Cetox.Windows;

namespace Cetox.App;

/// <summary>
/// The glass look (D-039; owner 2026-12-10: Cetox's own background, not Windows' Mica, and the whole window glassy).
/// Two layers inside the window: at the bottom Cetox's own soft background (the <c>Backdrop</c> grid of MainWindow),
/// on top the see-through menu, page, cards and tiles (the <c>*Glass</c> keys). Nothing is see-through to the desktop:
/// the window stays opaque, the look is the same on every PC, and Windows 10 gets it too. With glass off
/// (<see cref="GlassRule"/>) every surface is solid and the background layer hidden.
/// The window keeps Windows' own title bar; on Windows 11 it takes the mode's solid sidebar colour, with dark title text
/// in Dark (documented DWM attributes). The choice is made again when Windows' settings change (transparency switch,
/// high contrast). UI tests read the result from the window's item status: "glass" or "solid".
/// </summary>
internal sealed class Glass
{
    private const int WmSettingChange = 0x001A;
    private const int DwmwaUseImmersiveDarkMode = 20, DwmwaCaptionColor = 35;
    private const int FirstCaptionColourBuild = 22000; // Windows 11
    private const uint DwmwaColorDefault = 0xFFFFFFFF;

    /// <summary>Surfaces that turn to glass (owner, 2026-12-10: the whole window): menu, page, cards and tiles.</summary>
    private static readonly (string Key, string Glass)[] GlassKeys = [("Sidebar", "SidebarGlass"), ("Paper", "PaperGlass"), ("CardFace", "CardGlass")];

    private readonly MainWindow _window;
    private readonly bool _forcedSolid;
    private bool? _on;

    private Glass(MainWindow window, bool forcedSolid)
    {
        _window = window;
        _forcedSolid = forcedSolid;
    }

    public static void Attach(MainWindow window, bool forcedSolid)
    {
        var glass = new Glass(window, forcedSolid);
        window.SourceInitialized += (_, _) => glass.Start();
        // A new colour file brings new solid and glass brushes: lay the glass again (inbox 9, 11: live mode change).
        App.ThemeChanged += () => glass.Apply(force: true);
    }

    private void Start()
    {
        var hwnd = new WindowInteropHelper(_window).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(Hook);
        Apply();
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Windows' light/dark, high contrast and transparency switches all arrive as a settings change: the colour mode
        // is worked out again first (it raises ThemeChanged when it changed), then the glass.
        if (msg == WmSettingChange)
            _window.Dispatcher.InvokeAsync(() =>
            {
                App.RefreshTheme();
                Apply();
            });
        return IntPtr.Zero;
    }

    private void Apply(bool force = false)
    {
        // High contrast switched on while Cetox is open also means solid (review 0.4, finding 1).
        var highContrast = App.Mode == ThemeRule.HighContrast || SystemParameters.HighContrast;
        var on = GlassRule.Use(highContrast, WindowsProbe.TransparencyEffectsOn(), _forcedSolid);
        if (_on == on && !force) return;
        _on = on;
        var resources = Application.Current.Resources;
        // The mode file's solid sidebar colour (the override below never touches the file itself).
        var solid = resources.MergedDictionaries.FirstOrDefault()?["Sidebar"] as SolidColorBrush;
        foreach (var (key, glass) in GlassKeys)
        {
            // Always from the current colour file, so a mode change never leaves the old mode's glass behind.
            if (on) resources[key] = resources.MergedDictionaries[0][glass];
            else resources.Remove(key);
        }
        _window.Backdrop.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

        var hwnd = new WindowInteropHelper(_window).Handle;
        var windows11 = Environment.OSVersion.Version.Build >= FirstCaptionColourBuild;
        if (highContrast)
        {
            // High contrast: Windows' own title bar colours (they may have been ours before the user switched).
            if (windows11) SetAttribute(hwnd, DwmwaCaptionColor, DwmwaColorDefault);
        }
        else
        {
            SetAttribute(hwnd, DwmwaUseImmersiveDarkMode, App.Mode == ThemeRule.Dark ? 1u : 0u); // title text and buttons
            if (windows11 && solid is { Color: var c })
                SetAttribute(hwnd, DwmwaCaptionColor, (uint)(c.R | c.G << 8 | c.B << 16));
        }
        AutomationProperties.SetItemStatus(_window, on ? "glass" : "solid");
    }

    private static void SetAttribute(IntPtr hwnd, int attribute, uint value) =>
        _ = DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(uint)); // older Windows ignore unknown attributes

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);
}

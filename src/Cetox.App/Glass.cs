using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using Cetox.Core.Look;
using Cetox.Windows;

namespace Cetox.App;

/// <summary>
/// The glass look (D-039; owner 2026-12-10, answer A: Cetox's own background, not Windows' Mica). Two layers inside
/// the window: at the bottom Cetox's own soft background (the <c>Backdrop</c> grid of MainWindow), on top the
/// see-through sidebar brush (<c>SidebarGlass</c>); pages and cards stay solid. Nothing is see-through to the desktop:
/// the window stays opaque, the look is the same on every PC, and Windows 10 gets it too. With glass off
/// (<see cref="GlassRule"/>) the sidebar is solid and the background layer hidden.
/// The window keeps Windows' own title bar; on Windows 11 it takes the mode's solid sidebar colour, with dark title text
/// in Dark (documented DWM attributes). The choice is made again when Windows' settings change (transparency switch,
/// high contrast). UI tests read the result from the window's item status: "glass" or "solid".
/// </summary>
internal sealed class Glass
{
    private const int WmSettingChange = 0x001A;
    private const int DwmwaUseImmersiveDarkMode = 20, DwmwaCaptionColor = 35;
    private const int FirstCaptionColourBuild = 22000; // Windows 11

    private readonly MainWindow _window;
    private readonly bool _dark, _highContrastAtStart, _forcedSolid;
    private bool? _on;

    private Glass(MainWindow window, bool dark, bool highContrast, bool forcedSolid)
    {
        _window = window;
        _dark = dark;
        _highContrastAtStart = highContrast;
        _forcedSolid = forcedSolid;
    }

    public static void Attach(MainWindow window, bool dark, bool highContrast, bool forcedSolid)
    {
        var glass = new Glass(window, dark, highContrast, forcedSolid);
        window.SourceInitialized += (_, _) => glass.Start();
    }

    private void Start()
    {
        var hwnd = new WindowInteropHelper(_window).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(Hook);
        Apply();
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmSettingChange) _window.Dispatcher.InvokeAsync(Apply);
        return IntPtr.Zero;
    }

    private void Apply()
    {
        // High contrast switched on while Cetox is open also means solid (review 0.4, finding 1).
        var highContrast = _highContrastAtStart || SystemParameters.HighContrast;
        var on = GlassRule.Use(highContrast, WindowsProbe.TransparencyEffectsOn(), _forcedSolid);
        if (_on == on) return;
        _on = on;
        var resources = Application.Current.Resources;
        // The mode file's solid sidebar colour, read before the override below hides it.
        var solid = resources.MergedDictionaries.FirstOrDefault()?["Sidebar"] as SolidColorBrush;
        if (on) resources["Sidebar"] = Application.Current.FindResource("SidebarGlass");
        else resources.Remove("Sidebar");
        _window.Backdrop.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

        var hwnd = new WindowInteropHelper(_window).Handle;
        if (!highContrast)
        {
            SetAttribute(hwnd, DwmwaUseImmersiveDarkMode, _dark ? 1u : 0u); // title text and buttons
            if (Environment.OSVersion.Version.Build >= FirstCaptionColourBuild && solid is { Color: var c })
                SetAttribute(hwnd, DwmwaCaptionColor, (uint)(c.R | c.G << 8 | c.B << 16));
        }
        AutomationProperties.SetItemStatus(_window, on ? "glass" : "solid");
    }

    private static void SetAttribute(IntPtr hwnd, int attribute, uint value) =>
        _ = DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(uint)); // older Windows ignore unknown attributes

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);
}

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using Cetox.Core.Look;
using Cetox.Windows;

namespace Cetox.App;

/// <summary>
/// The glass look (D-039). The window keeps Windows' own title bar (caption buttons, keyboard, screen-reader names);
/// with glass on, Windows draws Mica behind it, the frame is extended into the window so Mica also shows through the
/// see-through sidebar, and content and cards stay solid. With glass off (<see cref="GlassRule"/>) every surface is
/// solid and, on Windows 11, the title bar takes the solid sidebar colour. Documented DWM attributes only.
/// The choice is re-made when Windows' settings or power state change (transparency switch, battery saver).
/// UI tests read the result from the window's item status: "glass" or "solid".
/// </summary>
internal sealed class Glass
{
    private const int WmSettingChange = 0x001A, WmPowerBroadcast = 0x0218, WmDwmCompositionChanged = 0x031E;
    private const int DwmwaUseImmersiveDarkMode = 20, DwmwaCaptionColor = 35, DwmwaSystemBackdropType = 38;
    private const int DwmsbtNone = 1, DwmsbtMainWindow = 2;
    private const uint DwmwaColorDefault = 0xFFFFFFFF;

    private readonly Window _window;
    private readonly bool _dark, _highContrast, _forcedSolid;
    private bool? _on;

    private Glass(Window window, bool dark, bool highContrast, bool forcedSolid)
    {
        _window = window;
        _dark = dark;
        _highContrast = highContrast;
        _forcedSolid = forcedSolid;
    }

    public static void Attach(Window window, bool dark, bool highContrast, bool forcedSolid)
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
        if (msg is WmSettingChange or WmPowerBroadcast or WmDwmCompositionChanged)
            _window.Dispatcher.InvokeAsync(Apply);
        return IntPtr.Zero;
    }

    private void Apply()
    {
        var hwnd = new WindowInteropHelper(_window).Handle;
        if (HwndSource.FromHwnd(hwnd) is not { CompositionTarget: { } target }) return;
        var build = Environment.OSVersion.Version.Build;
        // High contrast switched on while Cetox is open also means solid (review 0.4, finding 1).
        var highContrast = _highContrast || SystemParameters.HighContrast;
        var on = GlassRule.Use(build, highContrast, WindowsProbe.TransparencyEffectsOn(), WindowsProbe.BatterySaverOn(), _forcedSolid,
            remoteSession: SystemParameters.IsRemoteSession);
        if (_on == on) return;
        var resources = Application.Current.Resources;
        if (!highContrast) SetAttribute(hwnd, DwmwaUseImmersiveDarkMode, _dark ? 1u : 0u); // title bar text and buttons
        if (on)
        {
            // Ask Windows for Mica first; only when both calls succeed does the window become see-through, so a refused
            // backdrop can never leave a black window (review 0.4, finding 2).
            var all = new Margins(-1);
            var backdrop = (uint)DwmsbtMainWindow;
            if (DwmExtendFrameIntoClientArea(hwnd, ref all) != 0 || DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(uint)) != 0)
            {
                on = false;
                var none = new Margins(0);
                _ = DwmExtendFrameIntoClientArea(hwnd, ref none); // undo the half-done request before staying solid
            }
        }
        if (_on == on) return;
        _on = on;
        if (on)
        {
            resources["Sidebar"] = Application.Current.FindResource("SidebarGlass");
            _window.Background = Brushes.Transparent;
            target.BackgroundColor = Colors.Transparent;
            SetAttribute(hwnd, DwmwaCaptionColor, DwmwaColorDefault);
        }
        else
        {
            resources.Remove("Sidebar"); // back to the mode file's solid colour
            _window.SetResourceReference(Window.BackgroundProperty, "Sidebar");
            var solid = _window.FindResource("Sidebar") is SolidColorBrush b ? b.Color : SystemColors.WindowColor;
            target.BackgroundColor = solid;
            var none = new Margins(0);
            _ = DwmExtendFrameIntoClientArea(hwnd, ref none);
            if (build >= GlassRule.FirstMicaBuild) SetAttribute(hwnd, DwmwaSystemBackdropType, DwmsbtNone);
            // Windows 11 (22000+) lets the title bar take a colour; high contrast keeps Windows' own.
            if (build >= 22000 && !highContrast) SetAttribute(hwnd, DwmwaCaptionColor, (uint)(solid.R | solid.G << 8 | solid.B << 16));
        }
        AutomationProperties.SetItemStatus(_window, on ? "glass" : "solid");
    }

    private static void SetAttribute(IntPtr hwnd, int attribute, uint value) =>
        _ = DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(uint)); // older Windows ignore unknown attributes

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins(int all)
    {
        public int Left = all, Right = all, Top = all, Bottom = all;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref uint value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);
}

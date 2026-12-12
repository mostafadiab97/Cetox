using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Cetox.App;

/// <summary>
/// The title-bar icon follows the in-app coconut rule (owner, inbox 11): blue coconut in Light, glowing coconut in Dark
/// (high contrast: by the user's window colour). Only the window's SMALL icon changes (WM_SETICON, ICON_SMALL), which
/// Windows uses for the title bar; the BIG icon, which the taskbar and Alt+Tab use, stays the exe's light tile, as do
/// Start, shortcuts and the installer. The icon is made at the title bar's real size for the window's DPI from the
/// matching PNG (CreateIconFromResourceEx, documented; PNG data supported since Windows Vista), and made again when
/// the mode or the DPI changes. If Windows refuses, Windows' own icon simply stays (nothing fails).
/// </summary>
internal static class TitleIcon
{
    private const int WmSetIcon = 0x0080, WmDpiChanged = 0x02E0, IconSmall = 0, SmCxSmIcon = 49;
    private static readonly int[] Sizes = [16, 20, 24, 32, 40, 48];
    private static IntPtr _current;

    public static void Attach(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            HwndSource.FromHwnd(new WindowInteropHelper(window).Handle)?.AddHook((IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled) =>
            {
                if (msg == WmDpiChanged) window.Dispatcher.InvokeAsync(() => Apply(window));
                return IntPtr.Zero;
            });
            Apply(window);
        };
        App.ThemeChanged += () => Apply(window);
    }

    private static void Apply(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        var size = GetSystemMetricsForDpi(SmCxSmIcon, GetDpiForWindow(hwnd));
        if (size <= 0) size = 16;
        var px = Sizes.FirstOrDefault(s => s >= size, Sizes[^1]);
        var info = Application.GetResourceStream(new Uri($"pack://application:,,,/Assets/coconut-{App.CoconutName}-{px}.png"));
        if (info is null) return;
        byte[] png;
        using (var memory = new MemoryStream())
        {
            info.Stream.CopyTo(memory);
            info.Stream.Dispose();
            png = memory.ToArray();
        }
        var icon = CreateIconFromResourceEx(png, png.Length, true, 0x00030000, size, size, 0);
        if (icon == IntPtr.Zero) return;
        SendMessage(hwnd, WmSetIcon, new IntPtr(IconSmall), icon);
        if (_current != IntPtr.Zero) DestroyIcon(_current);
        _current = icon;
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconFromResourceEx(byte[] bits, int size, bool icon, int version, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Cetox.Core.Diagnostics;
using Cetox.Core.Watch;
using Cetox.Windows;

namespace Cetox.App;

/// <summary>Puts the window where it was last closed and remembers it at closing (Q65 A, D-072). The rules are in
/// <see cref="WindowPlace"/>; here is only what Windows is asked: screens, their scaling, the window's place.</summary>
internal static class WindowPlacing
{
    /// <summary>Not in the Example PC, and in screen tests only when the test asks: a test that made the window small must
    /// not decide how the next one opens.</summary>
    private static bool Active => !ExamplePc.Active && (Environment.GetEnvironmentVariable("CETOX_TEST_PLACE") == "1"
        || Environment.GetEnvironmentVariable("CETOX_UI_TEST") != "1" && !Environment.GetCommandLineArgs().Contains("--theme"));

    /// <summary>Opened by the sign-in check: always the main display, and the remembered place stays as it is.</summary>
    private static bool BySignIn => App.State.SignInDrive is not null;

    /// <summary>Before the window is first shown.</summary>
    public static void Attach(Window window)
    {
        var (width, height, minWidth, minHeight) = ((int)window.Width, (int)window.Height, (int)window.MinWidth, (int)window.MinHeight);
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.SourceInitialized += (_, _) =>
        {
            try
            {
                var last = Active && !BySignIn ? WindowPlace.Parse(App.State.Settings.Load().LastWindowPlace) : null;
                if (WindowPlace.Choose(last, Screens(), width, height, minWidth, minHeight) is not { } place) return;
                var handle = new WindowInteropHelper(window).Handle;
                // Twice: arriving on a screen with other scaling, Windows changes the size once; the second call sets it.
                for (var i = 0; i < 2; i++)
                    _ = SetWindowPos(handle, IntPtr.Zero, place.Window.X, place.Window.Y, place.Window.Width, place.Window.Height, NoZOrder | NoActivate);
                if (place.Full) window.WindowState = WindowState.Maximized;
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ExternalException)
            {
                Diag.Problem("window", "opened where Windows put it", ex);
            }
        };
        window.Closing += (_, e) => { if (!e.Cancel) Remember(window); };
    }

    /// <summary>Also called before an update restarts Cetox, which closes no window.</summary>
    public static void Remember(Window window)
    {
        if (!Active || BySignIn) return;
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
            if (handle == IntPtr.Zero || !GetWindowPlacement(handle, ref placement)) return;
            var minimised = placement.ShowCommand == ShowMinimized;
            var full = placement.ShowCommand == ShowMaximized || minimised && (placement.Flags & RestoreToMaximized) != 0;
            var normal = placement.Normal;
            if (!minimised && !full && GetWindowRect(handle, out var now)) normal = now; // also right for a window snapped to a side
            var monitor = minimised ? MonitorFromRect(ref normal, NearestMonitor) : MonitorFromWindow(handle, NearestMonitor);
            if (Screen(monitor) is not { } screen) return;
            var text = new WindowPlace(ToPixels(normal), screen.Bounds, screen.Dpi, full).ToString();
            var store = App.State.Settings;
            var settings = store.Load();
            if (settings.LastWindowPlace == text) return;
            settings.LastWindowPlace = text;
            if (!store.Save(settings)) Diag.Problem("window", "its place could not be saved");
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ExternalException)
        {
            Diag.Problem("window", "its place could not be read", ex);
        }
    }

    private static List<ScreenArea> Screens()
    {
        var list = new List<ScreenArea>();
        _ = EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr _, IntPtr _, IntPtr _) =>
        {
            if (Screen(monitor) is { } s) list.Add(s);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    private static ScreenArea? Screen(IntPtr monitor)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfoW(monitor, ref info)) return null;
        var dpi = GetDpiForMonitor(monitor, 0, out var x, out _) == 0 ? (int)x : 96;
        return new ScreenArea(ToPixels(info.Monitor), ToPixels(info.Work), dpi, (info.Flags & 1) != 0);
    }

    private static PixelRect ToPixels(NativeRect r) => new(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

    private const uint NoZOrder = 0x4, NoActivate = 0x10, NearestMonitor = 2;
    private const int ShowMinimized = 2, ShowMaximized = 3, RestoreToMaximized = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Placement { public int Length, Flags, ShowCommand, MinX, MinY, MaxX, MaxY; public NativeRect Normal; }

    private delegate bool MonitorFound(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorFound found, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);

    [DllImport("user32.dll")]
    private static extern bool GetWindowPlacement(IntPtr window, ref Placement placement);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}

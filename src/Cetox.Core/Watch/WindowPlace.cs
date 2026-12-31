using System.Globalization;

namespace Cetox.Core.Watch;

/// <summary>A rectangle in real screen pixels (not scaled).</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public long Shared(PixelRect o)
    {
        long w = Math.Min((long)X + Width, (long)o.X + o.Width) - Math.Max(X, o.X);
        long h = Math.Min((long)Y + Height, (long)o.Y + o.Height) - Math.Max(Y, o.Y);
        return w > 0 && h > 0 ? w * h : 0;
    }

    public long Area => (long)Width * Height;
}

/// <summary>A screen: its whole area, the part the taskbar leaves free, its scaling (96 = 100 %).</summary>
public sealed record ScreenArea(PixelRect Bounds, PixelRect Free, int Dpi, bool Main);

/// <summary>
/// Where the window opens (Q65 A, D-072): where it was last closed, with its size and full-screen state; the first time, or
/// when that screen is gone, in the middle of the main display. Always wholly inside the free part of a screen that is
/// there now. Real pixels throughout, so screens with different scaling do not disturb each other.
/// </summary>
/// <param name="Window">The window's normal place, also when it was closed full-screen or minimised.</param>
/// <param name="Screen">The whole area of the screen it was on.</param>
public sealed record WindowPlace(PixelRect Window, PixelRect Screen, int Dpi, bool Full)
{
    /// <summary>One line for the settings file, for example "100 80 1180 800 | 0 0 1920 1080 | 96 | full".</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture,
        $"{Window.X} {Window.Y} {Window.Width} {Window.Height} | {Screen.X} {Screen.Y} {Screen.Width} {Screen.Height} | {Dpi} | {(Full ? "full" : "normal")}");

    /// <summary>Null for anything damaged: then Cetox opens as if for the first time.</summary>
    public static WindowPlace? Parse(string? text)
    {
        var parts = (text ?? "").Split('|', StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || parts[3] is not ("full" or "normal")) return null;
        if (Rect(parts[0]) is not { } window || Rect(parts[1]) is not { } screen) return null;
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var dpi) || dpi is < 72 or > 960) return null;
        return new WindowPlace(window, screen, dpi, parts[3] == "full");
    }

    private static PixelRect? Rect(string text)
    {
        var n = text.Split(' ');
        if (n.Length != 4) return null;
        var v = new int[4];
        for (var i = 0; i < 4; i++)
            if (!int.TryParse(n[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i]) || Math.Abs((long)v[i]) > 100_000) return null;
        return v[2] > 0 && v[3] > 0 ? new PixelRect(v[0], v[1], v[2], v[3]) : null;
    }

    /// <summary>The place to open at and whether full-screen; null when no screen is known (Windows then decides).</summary>
    /// <param name="width">Normal and smallest size, unscaled (96 dpi).</param>
    public static (PixelRect Window, bool Full)? Choose(WindowPlace? last, IReadOnlyList<ScreenArea> screens, int width, int height, int minWidth, int minHeight)
    {
        if (screens.Count == 0) return null;
        // The same screen: the one that covers most of where it was. At least half of the smaller of the two, so a
        // changed resolution still counts and a neighbour that only touches the old area does not.
        var screen = last is null ? null : screens.Where(s => s.Bounds.Shared(last.Screen) * 2 >= Math.Min(s.Bounds.Area, last.Screen.Area))
            .OrderByDescending(s => s.Bounds.Shared(last.Screen)).FirstOrDefault();
        if (last is null || screen is null)
        {
            var main = screens.FirstOrDefault(s => s.Main) ?? screens[0];
            var (w, h) = (Fit(width, minWidth, main.Dpi, main.Free.Width), Fit(height, minHeight, main.Dpi, main.Free.Height));
            return (new PixelRect(main.Free.X + (main.Free.Width - w) / 2, main.Free.Y + (main.Free.Height - h) / 2, w, h), last?.Full == true);
        }
        var free = screen.Free;
        var wide = Fit(last.Window.Width * 96.0 / last.Dpi, minWidth, screen.Dpi, free.Width);
        var high = Fit(last.Window.Height * 96.0 / last.Dpi, minHeight, screen.Dpi, free.Height);
        return (new PixelRect(Math.Clamp(last.Window.X, free.X, free.X + free.Width - wide), Math.Clamp(last.Window.Y, free.Y, free.Y + free.Height - high), wide, high), last.Full);
    }

    private static int Fit(double unscaled, int least, int dpi, int room) =>
        Math.Min(room, (int)Math.Round(Math.Max(unscaled, least) * dpi / 96.0));
}

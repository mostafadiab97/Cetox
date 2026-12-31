using Cetox.Core.Watch;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Where the window opens (Q65 A, D-072).</summary>
public sealed class WindowPlaceTests
{
    private static readonly ScreenArea Main = new(new(0, 0, 1920, 1080), new(0, 0, 1920, 1032), 96, true);
    private static readonly ScreenArea Second = new(new(1920, 0, 2560, 1440), new(1920, 0, 2560, 1392), 96, false);
    private static readonly WindowPlace OnSecond = new(new(2200, 100, 1300, 900), Second.Bounds, 96, false);

    private static (PixelRect Window, bool Full) Choose(WindowPlace? last, params ScreenArea[] screens) => WindowPlace.Choose(last, screens, 1180, 800, 820, 560)!.Value;

    private static void Inside(PixelRect w, ScreenArea s) =>
        Assert.True(w.X >= s.Free.X && w.Y >= s.Free.Y && w.X + w.Width <= s.Free.X + s.Free.Width && w.Y + w.Height <= s.Free.Y + s.Free.Height, w.ToString());

    [Fact]
    public void The_first_time_in_the_middle_of_the_main_display()
    {
        Assert.Equal((new PixelRect(370, 116, 1180, 800), false), Choose(null, Second, Main));
    }

    // Requirement: WND-01
    [Fact]
    public void Where_it_was_closed_with_size_and_full_screen_state()
    {
        Assert.Equal((OnSecond.Window, false), Choose(OnSecond, Main, Second));
        Assert.Equal((OnSecond.Window, true), Choose(OnSecond with { Full = true }, Main, Second));
    }

    [Fact]
    public void A_screen_that_is_gone_means_the_main_display()
    {
        var (w, _) = Choose(OnSecond, Main);
        Assert.Equal(new PixelRect(370, 116, 1180, 800), w);
        // Also when the main display is now so wide that it reaches into the old area.
        var wide = new ScreenArea(new(0, 0, 2560, 1440), new(0, 0, 2560, 1392), 96, true);
        Assert.Equal(690, Choose(OnSecond, wide).Window.X);
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1024, 768)]
    [InlineData(800, 500)] // smaller than the smallest window: it takes the whole free area
    public void A_smaller_resolution_keeps_the_screen_and_the_window_inside(int width, int height)
    {
        var now = new ScreenArea(new(1920, 0, width, height), new(1920, 0, width, height - 48), 96, false);
        Inside(Choose(OnSecond, Main, now).Window, now);
    }

    [Fact]
    public void Other_scaling_keeps_the_size_the_user_sees()
    {
        var now = Second with { Dpi = 144 };
        var (w, _) = Choose(OnSecond, Main, now);
        Assert.Equal(1950, w.Width); // 1300 at 150 %
        Assert.Equal(1350, w.Height);
        Inside(w, now);
        Assert.Equal((1770, 1032), (Choose(null, Main with { Dpi = 144 }).Window.Width, Choose(null, Main with { Dpi = 144 }).Window.Height));
    }

    [Fact]
    public void A_place_partly_outside_or_a_screen_left_of_the_main_one_is_put_inside()
    {
        var left = new ScreenArea(new(-1920, -200, 1920, 1080), new(-1920, -200, 1920, 1032), 96, false);
        var (w, _) = Choose(new WindowPlace(new(-2500, 700, 1200, 800), left.Bounds, 96, false), Main, left);
        Assert.Equal(new PixelRect(-1920, 32, 1200, 800), w);
    }

    [Fact]
    public void No_screen_known_leaves_it_to_Windows() => Assert.Null(WindowPlace.Choose(OnSecond, [], 1180, 800, 820, 560));

    [Fact]
    public void Written_and_read_again_it_is_the_same()
    {
        var p = new WindowPlace(new(-10, 20, 900, 600), new(-1920, 0, 1920, 1080), 120, true);
        Assert.Equal(p, WindowPlace.Parse(p.ToString()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nonsense")]
    [InlineData("1 2 3 | 0 0 1920 1080 | 96 | full")]
    [InlineData("1 2 0 600 | 0 0 1920 1080 | 96 | full")]
    [InlineData("1 2 900 -600 | 0 0 1920 1080 | 96 | full")]
    [InlineData("1 2 900 600 | 0 0 1920 1080 | 0 | full")]
    [InlineData("1 2 900 600 | 0 0 1920 1080 | 96 | other")]
    [InlineData("99999999999 2 900 600 | 0 0 1920 1080 | 96 | full")]
    [InlineData("2147483647 2 900 600 | 0 0 1920 1080 | 96 | full")]
    public void A_damaged_value_is_no_value(string? text) => Assert.Null(WindowPlace.Parse(text));
}

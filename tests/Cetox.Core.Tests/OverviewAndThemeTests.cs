using System.Text.RegularExpressions;
using Cetox.Core.Overview;
using Cetox.Core.Reports;
using Cetox.Core.Startup;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class FindingsTests
{
    private static readonly TextSet T = Texts.English;
    private const long Gb = 1L << 30;

    private static StartupItem Item(bool on) => new("x", "x.exe", null, StartupScope.ThisUser, StartupSource.RegistryRun, on, null, null, true);

    [Fact]
    public void A_nearly_full_drive_comes_first_with_a_scan_button()
    {
        var drives = new[] { new DriveFacts("D:", 280 * Gb, 200 * Gb), new DriveFacts("C:", 477 * Gb, 32 * Gb) };
        var startup = Enumerable.Range(0, 7).Select(_ => Item(true)).ToList();
        var f = Findings.Build(T, drives, startup);
        Assert.Equal(2, f.Count);
        Assert.Equal(FindingLevel.Attention, f[0].Level);
        Assert.Equal(FindingTarget.Cleanup, f[0].Target); // a full drive leads to cleaning first (review F-05)
        Assert.Equal("See what can be cleaned", f[0].Action);
        Assert.Equal("See what fills C:", f[0].SecondAction);
        Assert.Equal(@"C:\", f[0].Argument);
        Assert.StartsWith("C: has 32.0 GB free of 477.0 GB", f[0].Title, StringComparison.Ordinal);
        Assert.Equal(FindingTarget.Startup, f[1].Target);
    }

    [Fact]
    public void A_few_startup_apps_and_free_drives_give_nothing_to_look_at()
    {
        var drives = new[] { new DriveFacts("C:", 477 * Gb, 200 * Gb) };
        var startup = Enumerable.Range(0, Findings.StartupNoticeFrom - 1).Select(_ => Item(true))
            .Concat(Enumerable.Range(0, 5).Select(_ => Item(false))).ToList();
        Assert.Empty(Findings.Build(T, drives, startup));
    }

    /// <summary>Second review F-25: with more than three cards, a full drive stays, and so does the way to free space.</summary>
    [Fact]
    public void The_card_that_frees_space_is_never_the_one_cut()
    {
        var expired = new[] { new Cetox.Core.Actions.HeldBatch("b", "D:", DateTimeOffset.Now.AddDays(-40), Gb, 5) };
        Cetox.Core.Status.StatusCheck Check(Cetox.Core.Status.CheckState s) => new(default, "Defender", s, "off");
        var full = Enumerable.Range(0, 2).Select(i => new DriveFacts($"{(char)('C' + i)}:", 100 * Gb, 1 * Gb)).ToList();
        var shown = Findings.Build(T, full, null, [Check(Cetox.Core.Status.CheckState.Attention)], expiredHeld: expired);
        Assert.Equal(2, shown.Count(f => f.SecondAction is not null));
    }

    // Requirement: STA-07
    [Fact]
    public void Never_more_than_three_cards()
    {
        var drives = Enumerable.Range(0, 5).Select(i => new DriveFacts($"{(char)('C' + i)}:", 100 * Gb, 1 * Gb)).ToList();
        Assert.Equal(Findings.MostShown, Findings.Build(T, drives, null).Count);
    }
}

public sealed class HiddenFileNameTests
{
    [Theory]
    [InlineData("wedding.MP4", "(.mp4 file)")]
    [InlineData("README", "(file)")]
    [InlineData("archive.tar.gz", "(.gz file)")]
    public void Shows_only_the_kind_of_file(string name, string expected) =>
        Assert.Equal(expected, PathPrivacy.HiddenName(Texts.English, name));
}

/// <summary>The theme rules (D-031, engineering rule "theme in one place"): every colour mode has the same keys, and no
/// page or window writes a colour of its own.</summary>
public sealed class ThemeRulesTests
{
    private static string AppFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Join(dir!.FullName, "src", "Cetox.App");
    }

    private static SortedSet<string> Keys(string file) =>
        new(Regex.Matches(File.ReadAllText(file), "x:Key=\"(\\w+)\"").Select(m => m.Groups[1].Value), StringComparer.Ordinal);

    /// <summary>Inbox 47 (Brand's sheet, owner's yes): the secondary button border and the bar fill reach 3 : 1 against
    /// what is next to them (WCAG 1.4.11): the solid card and the page in Light, the card in Dark.</summary>
    [Fact]
    public void Borders_and_bars_reach_three_to_one()
    {
        var theme = Path.Join(AppFolder(), "Theme");
        string Colour(string file, string key) =>
            Regex.Match(File.ReadAllText(Path.Join(theme, file)), $"x:Key=\"{key}\" Color=\"#([0-9A-Fa-f]{{6,8}})\"").Groups[1].Value;
        var stops = Regex.Matches(File.ReadAllText(Path.Join(theme, "Light.xaml")), "GradientStop Color=\"#([0-9A-Fa-f]{6})\" Offset=\"[01]\"")
            .Select(m => m.Groups[1].Value).ToList();
        foreach (var (file, against) in new[] { ("Light.xaml", "Card"), ("Light.xaml", "Paper"), ("Dark.xaml", "Card") })
        {
            var ratio = Ratio(Over(Colour(file, "Button2Line"), Colour(file, against)), Colour(file, against)); // as seen on it
            Assert.True(ratio >= 3, $"{file} button border against {against}: {ratio:0.00} : 1");
        }
        var track = Over(Colour("Light.xaml", "BarBack"), Colour("Light.xaml", "Card"));
        var barStops = Regex.Matches(File.ReadAllText(Path.Join(theme, "Light.xaml")), "<LinearGradientBrush x:Key=\"BarFill\"[\\s\\S]*?</LinearGradientBrush>")
            .Single().Value;
        foreach (Match m in Regex.Matches(barStops, "Color=\"#([0-9A-Fa-f]{6})\""))
        {
            var ratio = Ratio(m.Groups[1].Value, track);
            Assert.True(ratio >= 3, $"bar #{m.Groups[1].Value} against its track: {ratio:0.00} : 1");
        }
        Assert.NotEmpty(stops);
    }

    /// <summary>"AARRGGBB" over "RRGGBB": the colour seen.</summary>
    private static string Over(string top, string under)
    {
        if (top.Length == 6) return top;
        var a = Convert.ToInt32(top[..2], 16) / 255.0;
        return string.Concat(Enumerable.Range(0, 3).Select(i =>
            ((int)Math.Round(Convert.ToInt32(top.Substring(2 + 2 * i, 2), 16) * a + Convert.ToInt32(under.Substring(2 * i, 2), 16) * (1 - a))).ToString("X2")));
    }

    private static double Ratio(string a, string b)
    {
        static double L(string hex)
        {
            hex = hex.Length == 8 ? hex[2..] : hex; // an opaque colour only
            double C(int i) { var c = Convert.ToInt32(hex.Substring(2 * i, 2), 16) / 255.0; return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4); }
            return 0.2126 * C(0) + 0.7152 * C(1) + 0.0722 * C(2);
        }
        var (x, y) = (L(a), L(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    /// <summary>Inbox 145: text that can only be copied shows no text cursor, and a ring for the keyboard instead.</summary>
    // Requirement: WND-10
    [Fact]
    public void Read_only_text_has_no_text_cursor_and_a_focus_ring()
    {
        foreach (var file in Directory.EnumerateFiles(AppFolder(), "*.xaml", SearchOption.AllDirectories))
            Assert.False(Regex.IsMatch(File.ReadAllText(file), "IsReadOnlyCaretVisible\\W+(Value=\")?True"), Path.GetFileName(file) + " shows a cursor in read-only text");
        var style = Regex.Match(File.ReadAllText(Path.Join(AppFolder(), "Theme", "Styles.xaml")), "<Style x:Key=\"SelectableText\"[\\s\\S]*?</Style>").Value;
        Assert.Matches("Property=\"FocusVisualStyle\" Value=\"\\{StaticResource FocusRingBox\\}\"", style);
    }

    [Fact]
    public void Every_colour_mode_has_the_same_keys()
    {
        var theme = Path.Join(AppFolder(), "Theme");
        var light = Keys(Path.Join(theme, "Light.xaml"));
        Assert.Equal(light, Keys(Path.Join(theme, "Dark.xaml")));
        Assert.Equal(light, Keys(Path.Join(theme, "HighContrast.xaml")));
    }

    [Fact]
    public void Pages_and_window_write_no_colours_of_their_own()
    {
        var app = AppFolder();
        var files = Directory.GetFiles(Path.Join(app, "Pages"), "*.xaml").Append(Path.Join(app, "MainWindow.xaml"));
        foreach (var f in files)
        {
            var text = File.ReadAllText(f);
            Assert.False(Regex.IsMatch(text, "#(?:[0-9A-Fa-f]{8}|[0-9A-Fa-f]{6})\\b"), $"{Path.GetFileName(f)} has a colour code; use a theme key");
            Assert.False(Regex.IsMatch(text, "(Background|Foreground|Stroke|Fill|BorderBrush)=\"(?!\\{)[A-Za-z]+\""), $"{Path.GetFileName(f)} names a colour; use a theme key");
        }
    }
}

/// <summary>Inbox 64 (U-01): no green "nothing to look at" before the Windows status was read, or when it failed.</summary>
public sealed class NothingCardTests
{
    [Theory]
    [InlineData(0, false, false, Cetox.Core.Overview.NothingState.Reading)]
    [InlineData(0, false, true, Cetox.Core.Overview.NothingState.NotRead)]
    [InlineData(0, true, true, Cetox.Core.Overview.NothingState.NotRead)]
    [InlineData(0, true, false, Cetox.Core.Overview.NothingState.Fine)]
    [InlineData(2, false, false, Cetox.Core.Overview.NothingState.Hidden)]
    public void The_green_card_needs_a_status_that_was_read(int findings, bool read, bool failed, Cetox.Core.Overview.NothingState expected) =>
        Assert.Equal(expected, Cetox.Core.Overview.NothingCard.Of(findings, read, failed));

    [Fact]
    public void A_status_with_an_unread_part_is_not_green() =>
        Assert.Equal(Cetox.Core.Overview.NothingState.Partly, Cetox.Core.Overview.NothingCard.Of(0, true, false, someUnknown: true));
}

/// <summary>Q61 A (D-066): the sign-in check opens Cetox only when space is really short, and keeps quiet for 7 days on request.</summary>
public sealed class SignInCheckRuleTests
{
    private const long GB = 1L << 30;
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

    // Requirement: SPC-05
    [Theory]
    [InlineData(2000, 150, 10, false)] // 7.5 % of a large drive: plenty
    [InlineData(2000, 29, 10, true)]
    [InlineData(237, 12, 10, true)]
    [InlineData(237, 30, 25, false)]   // exactly 30 GB is not below it
    [InlineData(100, 20, 10, false)]   // under 30 GB, but above the level
    [InlineData(60, 4, 5, true)]       // under 5 GB counts at any size, although 6.7 % is above the level
    public void Opens_below_the_level_and_30_GB_or_below_5_GB(long total, long free, int percent, bool opens) =>
        Assert.Equal(opens, Cetox.Core.Watch.SpaceWarning.OpensAtSignIn(new DriveFacts("C:", total * GB, free * GB), percent, null, Now));

    // Requirement: SPC-05
    [Theory]
    [InlineData(6, false)]
    [InlineData(-1, true)]
    [InlineData(400, true)] // saved while the PC's clock was wrong: never silent for a year
    public void Remind_me_keeps_quiet_for_at_most_7_days(int days, bool opens) =>
        Assert.Equal(opens, Cetox.Core.Watch.SpaceWarning.OpensAtSignIn(new DriveFacts("C:", 237 * GB, 3 * GB), 10, Now.AddDays(days), Now));
}

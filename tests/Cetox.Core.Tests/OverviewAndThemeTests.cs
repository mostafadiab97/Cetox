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
        Assert.Equal(FindingTarget.Space, f[0].Target);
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

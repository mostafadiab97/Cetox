using System.Globalization;
using System.Xml.Linq;
using Cetox.Core.Look;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class GlassRuleTests
{
    [Fact]
    public void Glass_on_every_Windows_with_transparency_on() => // our own background: Windows 10 too (owner, answer A)
        Assert.True(GlassRule.Use(highContrast: false, transparencyEffects: true, forcedSolid: false));

    [Theory]
    [InlineData(true, true, false)]   // high contrast
    [InlineData(false, false, false)] // transparency effects off
    [InlineData(false, true, true)]   // --solid
    public void Solid_otherwise(bool highContrast, bool transparency, bool forced) =>
        Assert.False(GlassRule.Use(highContrast, transparency, forced));
}

/// <summary>
/// Text contrast of the colour files (owner's rule for 0.4, WCAG AA): every text colour reaches 4.5 : 1 on each
/// background it sits on. A background is a stack, top first ("CardGlass>PaperGlass>Backdrop1"): see-through layers
/// are laid over the ones beneath, gradients are checked at every stop. With glass on, the menu, page and cards are
/// see-through over Cetox's own background, so each glass stack is checked over its base and each colour cloud.
/// </summary>
public sealed class ContrastTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly string[] Under = ["BackdropBase", "Backdrop1", "Backdrop2", "Backdrop3"];

    public static readonly TheoryData<string, string, string> Pairs = Build();

    private static TheoryData<string, string, string> Build()
    {
        (string Text, string Stack)[] solid =
        [
            ("Ink", "Paper"), ("Muted", "Paper"), ("Label", "Paper"), ("Attention", "Paper"),
            ("Ink", "Card"), ("Muted", "Card"), ("Label", "Card"), ("Ink", "Hover>Card"), ("Ink", "NavSelected>Card"),
            ("Ink", "CardFace"), ("Muted", "CardFace"), ("Label", "CardFace"),
            ("Attention", "CardFace"), ("Problem", "CardFace"), ("Fine", "CardFace"),
            ("Ink", "Sidebar"), ("NavInk", "Sidebar"), ("Label", "Sidebar"), ("NavInk", "Hover>Sidebar"), ("OnNavSelected", "NavSelected>Sidebar"),
            ("OnAccent", "Accent"), ("Ink", "Button2>Paper"), ("Ink", "Button2>CardFace"), ("Ink", "AttentionSoft"),
            ("Ink", "NeutralSoft"), ("NavInk", "CardFace"), ("OnNavSelected", "NavSelected>CardFace"), // the map and its two views (MAP-01)
            ("BannerInk", "Banner"), ("BannerText", "Banner"), ("PillInk", "PillBack>Banner"),
        ];
        (string Text, string Stack)[] glass =
        [
            ("Ink", "SidebarGlass"), ("NavInk", "SidebarGlass"), ("Label", "SidebarGlass"), ("NavInk", "Hover>SidebarGlass"),
            ("OnNavSelected", "NavSelected>SidebarGlass"),
            ("Ink", "PaperGlass"), ("Muted", "PaperGlass"), ("Label", "PaperGlass"), ("Attention", "PaperGlass"),
            ("Ink", "Button2>PaperGlass"),
            ("Ink", "CardGlass>PaperGlass"), ("Muted", "CardGlass>PaperGlass"), ("Label", "CardGlass>PaperGlass"),
            ("Attention", "CardGlass>PaperGlass"), ("Problem", "CardGlass>PaperGlass"), ("Fine", "CardGlass>PaperGlass"),
            ("Ink", "Button2>CardGlass>PaperGlass"), ("Ink", "Hover>CardGlass>PaperGlass"),
            ("NavInk", "CardGlass>PaperGlass"), ("OnNavSelected", "NavSelected>CardGlass>PaperGlass"),
        ];
        var data = new TheoryData<string, string, string>();
        foreach (var mode in new[] { "Light", "Dark" })
        {
            foreach (var (text, stack) in solid) data.Add(mode, text, stack);
            foreach (var (text, stack) in glass)
                foreach (var under in Under) data.Add(mode, text, stack + ">" + under);
        }
        return data;
    }

    // Requirement: WND-05
    [Theory]
    [MemberData(nameof(Pairs))]
    public void Text_reaches_4_5_to_1(string mode, string text, string stack)
    {
        var colours = Read(mode);
        foreach (var surface in Surfaces(colours, stack.Split('>')))
            foreach (var t in colours[text])
            {
                var ratio = Ratio(Over(t, surface), surface);
                Assert.True(ratio >= 4.5, $"{mode}: {text} on {stack} is {ratio:0.00} : 1");
            }
    }

    /// <summary>Every colour the stack can show: each combination of gradient stops, laid top over bottom. The last layer
    /// counts as opaque (a cloud's fading edge keeps its own colour, which is the harder case).</summary>
    private static IEnumerable<Opaque> Surfaces(Dictionary<string, List<Opaque>> colours, string[] layers)
    {
        IEnumerable<Opaque> result = colours[layers[^1]].Select(c => c with { A = 1 });
        for (var i = layers.Length - 2; i >= 0; i--)
        {
            var layer = colours[layers[i]];
            result = result.SelectMany(under => layer.Select(top => Over(top, under))).ToList();
        }
        return result;
    }

    private readonly record struct Opaque(double A, double R, double G, double B);

    private static Dictionary<string, List<Opaque>> Read(string mode)
    {
        var file = Path.Join(ThemeFolder(), mode + ".xaml");
        var result = new Dictionary<string, List<Opaque>>(StringComparer.Ordinal);
        foreach (var el in XDocument.Load(file).Root!.Elements())
        {
            var key = (string?)el.Attribute(X + "Key");
            if (key is null) continue;
            if (el.Name.LocalName == "SolidColorBrush") result[key] = [Parse((string)el.Attribute("Color")!)];
            else if (el.Name.LocalName is "LinearGradientBrush" or "RadialGradientBrush")
                result[key] = el.Elements().Select(s => Parse((string)s.Attribute("Color")!)).ToList();
        }
        return result;
    }

    /// <summary>Review S-05: font sizes and spaces have their names in Theme/Tokens.xaml; a page types none.</summary>
    [Fact]
    public void Pages_type_no_font_size_and_no_space()
    {
        var app = Path.GetDirectoryName(ThemeFolder())!;
        var typed = new System.Text.RegularExpressions.Regex("""(FontSize="[0-9]|(Margin|Padding)="(?!0")-?[0-9]|Property="(FontSize|Margin|Padding)" Value="(?!0")-?[0-9]|FontSize = [0-9])""");
        var found = Directory.EnumerateFiles(app, "*.xaml", SearchOption.TopDirectoryOnly).Concat(Directory.EnumerateFiles(Path.Join(app, "Pages")))
            .Concat(Directory.EnumerateFiles(app, "*.cs", SearchOption.TopDirectoryOnly))
            .SelectMany(f => File.ReadLines(f).Where(l => typed.IsMatch(l)).Select(l => Path.GetFileName(f) + ": " + l.Trim())).ToList();
        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    /// <summary>Review U-12: every page has the same width and starts at the same left edge.</summary>
    [Fact]
    public void Pages_share_one_width()
    {
        var pages = Path.Join(Path.GetDirectoryName(ThemeFolder())!, "Pages");
        var own = Directory.EnumerateFiles(pages, "*.xaml").SelectMany(f => File.ReadLines(f)
            .Where(l => l.Contains("PagePadding", StringComparison.Ordinal) && l.Contains("MaxWidth", StringComparison.Ordinal)).Select(l => Path.GetFileName(f) + ": " + l.Trim())).ToList();
        Assert.True(own.Count == 0, string.Join(Environment.NewLine, own));
        foreach (var page in new[] { "OverviewPage", "StatusPage", "WindowsPage", "AboutPage", "CleanupPage" })
            Assert.Contains("MaxWidth=\"{StaticResource PageWidth}\"", File.ReadAllText(Path.Join(pages, page + ".xaml")), StringComparison.Ordinal);
    }

    /// <summary>Review U-20, U-16: the thumb of a scroll bar and the outline of a drop-down reach 3 : 1 on card and page.</summary>
    // Requirement: WND-05
    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Scroll_bars_and_drop_downs_can_be_seen(string mode)
    {
        var styles = File.ReadAllText(Path.Join(ThemeFolder(), "Styles.xaml"));
        var opacity = double.Parse(System.Text.RegularExpressions.Regex.Match(styles, "x:Key=\"ThinThumb\"[\\s\\S]*?Opacity=\"([0-9.]+)\"").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Matches("x:Key=\"ComboToggle\"[\\s\\S]*?x:Name=\"Box\"[^>]*BorderBrush=\"\\{DynamicResource Button2Line\\}\"", styles);
        var file = File.ReadAllText(Path.Join(ThemeFolder(), mode + ".xaml"));
        double[] Colour(string key)
        {
            var hex = System.Text.RegularExpressions.Regex.Match(file, $"x:Key=\"{key}\" Color=\"#([0-9A-Fa-f]{{6}})\"").Groups[1].Value;
            return [.. Enumerable.Range(0, 3).Select(i => Convert.ToInt32(hex.Substring(2 * i, 2), 16) / 255.0)];
        }
        static double Light(double[] c) => c.Zip([0.2126, 0.7152, 0.0722], (v, w) => w * (v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4))).Sum();
        foreach (var under in new[] { "Card", "Paper" })
            foreach (var (key, alpha) in new[] { ("Muted", opacity), ("Button2Line", 1.0) })
            {
                var below = Colour(under);
                var (a, b) = (Light([.. Colour(key).Zip(below, (x, y) => x * alpha + y * (1 - alpha))]), Light(below));
                var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
                Assert.True(ratio >= 3, $"{mode}: {key} on {under} {ratio:0.00} : 1");
            }
    }

    /// <summary>A name a page asks for and the theme does not have would close Cetox when the page opens.</summary>
    [Fact]
    public void Every_name_a_page_asks_for_is_in_the_theme_or_the_page()
    {
        var theme = ThemeFolder();
        var app = Path.GetDirectoryName(theme)!;
        static IEnumerable<string> Keys(string file) => XDocument.Load(file).Descendants().Select(e => (string?)e.Attribute(X + "Key")).OfType<string>();
        var known = new[] { "Tokens", "Styles", "Light" }.SelectMany(n => Keys(Path.Join(theme, n + ".xaml"))).ToHashSet(StringComparer.Ordinal);
        foreach (var f in Directory.EnumerateFiles(app, "*.xaml", SearchOption.TopDirectoryOnly).Concat(Directory.EnumerateFiles(Path.Join(app, "Pages"), "*.xaml")))
        {
            var own = Keys(f).ToHashSet(StringComparer.Ordinal);
            var asked = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "Resource ([A-Za-z0-9_]+)\\}").Select(m => m.Groups[1].Value);
            Assert.Empty(asked.Where(k => !known.Contains(k) && !own.Contains(k)).Select(k => Path.GetFileName(f) + ": " + k));
        }
    }

    private static string ThemeFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Join(dir!.FullName, "src", "Cetox.App", "Theme");
    }

    private static Opaque Parse(string hex)
    {
        var h = hex.TrimStart('#');
        if (h.Length == 6) h = "FF" + h;
        double At(int i) => int.Parse(h.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
        return new Opaque(At(0), At(2), At(4), At(6));
    }

    private static Opaque Over(Opaque top, Opaque under) =>
        top.A >= 1 ? top : new Opaque(1, top.A * top.R + (1 - top.A) * under.R, top.A * top.G + (1 - top.A) * under.G, top.A * top.B + (1 - top.A) * under.B);

    private static double Luminance(Opaque c)
    {
        static double Ch(double v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return 0.2126 * Ch(c.R) + 0.7152 * Ch(c.G) + 0.0722 * Ch(c.B);
    }

    private static double Ratio(Opaque a, Opaque b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
}

public sealed class ThemeRuleTests
{
    [Theory]
    [InlineData(true, "dark", ThemeChoice.Light, false, "HighContrast")] // high contrast beats everything
    [InlineData(false, "dark", ThemeChoice.Light, false, "Dark")]        // --theme beats the user's choice (tests)
    [InlineData(false, "contrast", ThemeChoice.Dark, true, "HighContrast")] // the contrast file for pictures (U-07)
    [InlineData(false, "light", ThemeChoice.Dark, true, "Light")]
    [InlineData(false, null, ThemeChoice.Light, true, "Light")]          // the user's choice beats Windows
    [InlineData(false, null, ThemeChoice.Dark, false, "Dark")]
    [InlineData(false, null, ThemeChoice.System, true, "Dark")]          // System follows Windows
    [InlineData(false, null, ThemeChoice.System, false, "Light")]
    public void Mode_follows_the_order(bool highContrast, string? forced, ThemeChoice choice, bool windowsDark, string expected) =>
        Assert.Equal(expected, ThemeRule.Mode(highContrast, forced, choice, windowsDark));

    [Theory]
    [InlineData(null, ThemeChoice.System)]
    [InlineData("system", ThemeChoice.System)]
    [InlineData("Light", ThemeChoice.Light)]
    [InlineData(" dark ", ThemeChoice.Dark)]
    [InlineData("purple", ThemeChoice.System)] // unknown: follow Windows, never fail
    public void Stored_choice_is_read_safely(string? stored, ThemeChoice expected) => Assert.Equal(expected, ThemeRule.Parse(stored));

    [Fact]
    public void Choice_survives_a_save_and_load()
    {
        foreach (var c in Enum.GetValues<ThemeChoice>()) Assert.Equal(c, ThemeRule.Parse(ThemeRule.Store(c)));
    }
}

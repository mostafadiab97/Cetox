using System.Globalization;
using System.Xml.Linq;
using Cetox.Core.Look;
using Xunit;

namespace Cetox.Core.Tests;

public sealed class GlassRuleTests
{
    [Fact]
    public void Glass_only_on_Windows_11_22H2_with_transparency_on()
    {
        Assert.True(GlassRule.Use(22621, highContrast: false, transparencyEffects: true, batterySaver: false, forcedSolid: false));
        Assert.True(GlassRule.Use(26100, false, true, false, false));
    }

    [Theory]
    [InlineData(19045, false, true, false, false)] // Windows 10
    [InlineData(22000, false, true, false, false)] // Windows 11 21H2: no system backdrop
    [InlineData(22621, true, true, false, false)]  // high contrast
    [InlineData(22621, false, false, false, false)] // transparency effects off
    [InlineData(22621, false, true, true, false)]  // battery saver
    [InlineData(22621, false, true, false, true)]  // --solid
    public void Solid_everywhere_else(int build, bool highContrast, bool transparency, bool batterySaver, bool forced) =>
        Assert.False(GlassRule.Use(build, highContrast, transparency, batterySaver, forced));

    [Fact]
    public void Solid_over_remote_desktop() => // review 0.4, finding 2
        Assert.False(GlassRule.Use(22621, false, true, false, false, remoteSession: true));
}

/// <summary>
/// Text contrast of the colour files (owner's rule for 0.4, WCAG AA): every text colour reaches 4.5 : 1 on each solid
/// background it sits on. See-through colours are laid over the solid colour beneath them; gradients are checked at
/// every stop. The glass sidebar over Mica depends on the wallpaper and is not checked here (Brand measured it).
/// </summary>
public sealed class ContrastTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>(text, background, what the background lies on when it is see-through).</summary>
    public static readonly TheoryData<string, string, string, string?> Pairs = Build();

    private static TheoryData<string, string, string, string?> Build()
    {
        (string Text, string Back, string? Under)[] pairs =
        [
            ("Ink", "Paper", null), ("Muted", "Paper", null), ("Label", "Paper", null), ("Label", "Card", null),
            ("Ink", "Card", null), ("Muted", "Card", null), ("Ink", "Tile", null), ("Muted", "Tile", null),
            ("Ink", "Sidebar", null), ("NavInk", "Sidebar", null), ("NavInk", "Hover", "Sidebar"),
            ("OnNavSelected", "NavSelected", "Sidebar"), ("OnAccent", "Accent", null),
            ("Ink", "Button2", "Paper"), ("Ink", "Button2", "Card"), ("Ink", "Hover", "Card"),
            ("Attention", "Card", null), ("Problem", "Card", null), ("Fine", "Card", null),
            ("Attention", "Paper", null), ("Ink", "AttentionSoft", null),
            ("BannerInk", "Banner", null), ("BannerText", "Banner", null), ("PillInk", "PillBack", "Banner"),
        ];
        var data = new TheoryData<string, string, string, string?>();
        foreach (var mode in new[] { "Light", "Dark" })
            foreach (var (text, back, under) in pairs) data.Add(mode, text, back, under);
        return data;
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Text_reaches_4_5_to_1(string mode, string text, string back, string? under)
    {
        var colours = Read(mode);
        foreach (var t in colours[text])
            foreach (var b in colours[back])
                foreach (var u in under is null ? new List<Opaque> { Opaque.White } : colours[under])
                {
                    var surface = Over(b, u);
                    var ratio = Ratio(Over(t, surface), surface);
                    Assert.True(ratio >= 4.5, $"{mode}: {text} on {back}{(under is null ? "" : " over " + under)} is {ratio:0.00} : 1");
                }
    }

    private readonly record struct Opaque(double A, double R, double G, double B)
    {
        public static Opaque White => new(1, 1, 1, 1);
    }

    private static Dictionary<string, List<Opaque>> Read(string mode)
    {
        var file = Path.Join(ThemeFolder(), mode + ".xaml");
        var result = new Dictionary<string, List<Opaque>>(StringComparer.Ordinal);
        foreach (var el in XDocument.Load(file).Root!.Elements())
        {
            var key = (string?)el.Attribute(X + "Key");
            if (key is null) continue;
            if (el.Name.LocalName == "SolidColorBrush") result[key] = [Parse((string)el.Attribute("Color")!)];
            else if (el.Name.LocalName == "LinearGradientBrush") result[key] = el.Elements().Select(s => Parse((string)s.Attribute("Color")!)).ToList();
        }
        return result;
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

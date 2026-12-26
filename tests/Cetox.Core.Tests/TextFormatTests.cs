using System.Globalization;
using System.Reflection;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Review R-04: numbers and dates in English sentences look the same whatever the PC's region (Hijri, Buddhist
/// and Persian calendars, other separators). Every text of the English set is called with sample values.</summary>
public sealed class TextFormatTests
{
    private static readonly DateTimeOffset When = new(2026, 12, 21, 9, 5, 0, TimeSpan.FromHours(2));

    private static object? Sample(Type t) =>
        t == typeof(int) ? 18600 :
        t == typeof(long) ? 1_234_567_890L :
        t == typeof(double) ? 1234.56 :
        t == typeof(string) ? "x" :
        t == typeof(bool) ? true :
        t == typeof(DateTimeOffset) ? When :
        t == typeof(DateTime) ? When.UtcDateTime :
        t == typeof(TimeSpan) ? TimeSpan.FromSeconds(83.4) :
        t.IsEnum ? Enum.GetValues(t).GetValue(0) :
        t.IsAssignableFrom(typeof(string[])) ? new[] { "a", "b" } :
        null;

    private static IEnumerable<(string Name, Func<string> Call)> Calls()
    {
        foreach (var p in typeof(TextSet).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (p.GetValue(Texts.English) is not Delegate d || d.Method.ReturnType != typeof(string)) continue;
            var types = d.GetType().GetGenericArguments()[..^1];
            var args = types.Select(Sample).ToArray();
            if (args.Any(a => a is null)) continue;
            yield return (p.Name, () => (string)d.DynamicInvoke(args)!);
        }
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("ar-SA")]
    [InlineData("th-TH")]
    [InlineData("fa-IR")]
    public void Every_text_reads_the_same_whatever_the_region(string region)
    {
        var before = CultureInfo.CurrentCulture;
        var checkedTexts = 0;
        try
        {
            foreach (var (name, call) in Calls())
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
                string expected;
                try { expected = call(); }
                catch (TargetInvocationException) { continue; } // a text that needs other sample values
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(region);
                Assert.True(expected == call(), $"{name} under {region}: \"{call()}\" instead of \"{expected}\"");
                checkedTexts++;
            }
        }
        finally { CultureInfo.CurrentCulture = before; }
        Assert.True(checkedTexts > 120, $"only {checkedTexts} texts were checked");
    }

    [Fact]
    public void Numbers_and_dates_use_one_English_format()
    {
        Assert.Equal("18,600", 18600.ToString("N0", Texts.EnglishFormat));
        Assert.Equal("21 Dec 2026", When.ToString("d MMM yyyy", Texts.EnglishFormat));
    }
}

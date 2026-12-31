using System.Reflection;
using System.Text.RegularExpressions;
using Cetox.Core.Actions;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Review S-01: a reason is a key in the code, and its words stand in Texts only.</summary>
public sealed partial class ReasonTests
{
    private static readonly TextSet T = Texts.English;

    private static IEnumerable<string> Keys() => typeof(Reasons).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!);

    [Fact]
    public void Every_reason_is_a_key_of_its_own_with_words_of_its_own()
    {
        var keys = Keys().ToList();
        Assert.True(keys.Count > 50, "the keys are found");
        Assert.Equal(keys.Count, keys.Distinct(StringComparer.Ordinal).Count());
        Assert.All(keys, k => Assert.Matches("^[a-z]+(-[a-z]+)*$", k));
        Assert.All(keys.Where(k => k != Reasons.NoteRestored), k => Assert.NotEqual(k, T.ReasonWords(k)));
        Assert.All(keys, k => Assert.DoesNotContain("|", T.ReasonWords(k + "|x"), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("restored-as|a|b (restored).txt", "restored as a|b (restored).txt")]
    [InlineData("drive-full|D:", "D: is full")]
    [InlineData("Access is denied.", "Access is denied.")] // a message of Windows
    [InlineData("the copy that stays is not there any more", "the copy that stays is not there any more")] // a log of 0.15
    [InlineData("something | with a bar", "something | with a bar")]
    public void A_value_is_put_in_and_what_is_no_key_stays_as_it_is(string reason, string words) => Assert.Equal(words, T.ReasonWords(reason));

    [Fact]
    public void The_log_shows_words_never_a_key()
    {
        ActionLogFormat.ResultLine[] lines = [new(@"C:\a", 1, Outcome.Failed, Reasons.HardLinks, null), new(@"C:\b", 1, Outcome.Failed, Reasons.HardLinks, null)];
        var why = ActionLogFormat.WhyLeft(T, lines);
        Assert.Contains("it has other names on the disk", why, StringComparison.Ordinal);
        Assert.DoesNotContain(Reasons.HardLinks, why, StringComparison.Ordinal);
        Assert.Contains("the plan is empty", T.AdminFailed(Reasons.PlanEmpty), StringComparison.Ordinal);
        Assert.Contains("the plan is empty", T.StartupNotChanged("App", Reasons.PlanEmpty), StringComparison.Ordinal);
    }

    /// <summary>Review R-05, in a log written by 0.15 or older: the sentence still counts as "not where the list says".</summary>
    [Fact]
    public void Elsewhere_is_known_from_an_older_log_too()
    {
        Assert.True(new FileResult(@"C:\a", 1, Outcome.SkippedChanged, Reasons.Elsewhere).Elsewhere);
        Assert.True(new FileResult(@"C:\a", 1, Outcome.SkippedChanged, T.ReasonWords(Reasons.Elsewhere)).Elsewhere);
        Assert.False(new FileResult(@"C:\a", 1, Outcome.SkippedChanged, Reasons.Changed).Elsewhere);
        Assert.False(new FileResult(@"C:\a", 1, Outcome.Failed, T.ReasonWords(Reasons.Elsewhere)).Elsewhere);
    }

    /// <summary>No sentence of several words is handed on as a reason outside Texts (the way this began).</summary>
    [Fact]
    public void No_reason_in_words_stands_in_the_code()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var found = Directory.EnumerateFiles(Path.Join(dir.FullName, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && Path.GetFileName(f) is not ("Texts.cs" or "Diag.cs"))
            .SelectMany(f => File.ReadLines(f).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)
                    && !l.Contains("OldElsewhereReason =", StringComparison.Ordinal) // the sentence of an older log
                    && WordsAsReason().IsMatch(l))
                .Select(l => Path.GetFileName(f) + ": " + l.Trim())).ToList();
        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }

    [GeneratedRegex("""(Outcome\.\w+|ActKind\.\w+|refusal =|problem =|\(null|broken =|Reason =|"refused"),? \$?"[^"]* [^"]* """)]
    private static partial Regex WordsAsReason();
}

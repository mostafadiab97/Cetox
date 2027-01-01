using System.Text.RegularExpressions;
using Cetox.Core.Status;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Diagnostics;
using Cetox.Core.Errors;
using Cetox.Core.Reports;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>The faults the blind test of 0.16.0 found (D-087, inbox 151-160): each test was written from its requirement and
/// seen failing before the fix.</summary>
public sealed class BlindTestFaultTests : IDisposable
{
    private static readonly TextSet T = Texts.English;
    private const string Profile = @"C:\Users\Alex";
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "cetox-blind-" + Guid.NewGuid().ToString("N")[..8]);

    public BlindTestFaultTests() => Directory.CreateDirectory(_temp);

    public void Dispose()
    {
        try { Directory.Delete(Exact(_temp), true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    /// <summary>A path Windows takes letter by letter (it cuts a dot or a space at the end of a name otherwise).</summary>
    private static string Exact(string path) => OperatingSystem.IsWindows() ? @"\\?\" + path : path;

    // ----- 151: free names below a temporary folder and elsewhere -----

    // Requirement: REP-04, NEV-07
    [Theory]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp\Letter to Anna Muster\draft.tmp", @"%USERPROFILE%\AppData\Local\Temp\…\(.tmp file)")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp\Letter to Anna Muster\", @"%USERPROFILE%\AppData\Local\Temp\…\")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp\Letter to Anna Muster\Muster\", @"%USERPROFILE%\AppData\Local\Temp\…\")]
    [InlineData(@"C:\Users\Alex\AppData\LocalLow\Temp\Anna Muster\a.tmp", @"%USERPROFILE%\AppData\LocalLow\Temp\…\(.tmp file)")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp\Anna Muster.tmp", @"%USERPROFILE%\AppData\Local\Temp\(.tmp file)")]
    [InlineData(@"C:\Users\Bob\AppData\Local\Temp\Anna Muster\a.tmp", @"C:\Users\(user)\AppData\Local\Temp\…\(.tmp file)")]
    [InlineData(@"C:\Windows\Temp\Anna Muster\Muster.tmp", @"C:\Windows\Temp\…\(.tmp file)")]
    [InlineData(@"C:\Windows\Temp\Muster.tmp", @"C:\Windows\Temp\(.tmp file)")]
    [InlineData(@"C:\Windows\Temp", @"C:\Windows\Temp")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Temp", @"%USERPROFILE%\AppData\Local\Temp")]
    public void Nothing_below_a_temporary_folder_shows(string path, string expected)
    {
        Assert.Equal("left \"" + expected + "\" alone", DiagnosticMask.Mask(T, "left \"" + path + "\" alone", Profile, "Alex", "PC-ONE"));
        Assert.Equal(expected, PathPrivacy.Shown(T, path, Profile, hideNames: true)); // REP-03: the report by the same rule
    }

    // Requirement: REP-04, REP-03, NEV-07
    [Theory]
    [InlineData(@"C:\ProgramData\Notes\Anna Muster\Muster.txt")]
    [InlineData(@"C:\ProgramData\Notes\Muster.txt")]
    [InlineData(@"C:\Users\Alex\AppData\Roaming\Notes\Anna Muster\a.db")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Notes\Anna Muster\")]
    [InlineData(@"C:\$Recycle.Bin\S-1-5-21-1-2-3-1001\$RAB12CD\Anna Muster\Muster.txt")]
    public void A_free_name_inside_a_programs_folder_does_not_show(string path)
    {
        Assert.DoesNotContain("Muster", DiagnosticMask.Mask(T, "left \"" + path + "\" alone", Profile, "Alex", "PC-ONE"), StringComparison.Ordinal);
        Assert.DoesNotContain("Muster", PathPrivacy.Shown(T, path, Profile, hideNames: true), StringComparison.Ordinal);
    }

    /// <summary>The other half of the same rule: the log stays of use, a program is still named.</summary>
    [Theory]
    [InlineData(@"C:\ProgramData\Microsoft\Windows Defender\Scans\x.bin", @"C:\ProgramData\Microsoft\Windows Defender\…\(.bin file)")]
    [InlineData(@"C:\ProgramData\Notes\a\b.txt", @"C:\ProgramData\Notes\…\(.txt file)")]
    [InlineData(@"C:\Users\Alex\AppData\Local\Packages\Some.App_abc\LocalState\", @"%USERPROFILE%\AppData\Local\Packages\Some.App_abc\…\")]
    public void A_programs_own_folder_is_still_named(string path, string expected) =>
        Assert.Equal(expected, PathPrivacy.Shown(T, path, Profile, hideNames: true));

    // ----- 158: ordinary things are not called a fault of Cetox -----

    // Requirement: DUP-05
    [Theory]
    [InlineData(Reasons.KeeperGone)]
    [InlineData(Reasons.KeeperChanged)]
    [InlineData(Reasons.KeeperUnread)]
    [InlineData(Reasons.KeeperDiffers)]
    public void A_kept_copy_that_is_gone_or_changed_has_words_of_its_own(string reason)
    {
        var result = new BatchResult("b", RemoveWay.RecycleBin,
            [new(@"C:\a", 1, Outcome.SkippedGuard, reason), new(@"C:\b", 1, Outcome.SkippedGuard, Reasons.ProtectedFolder)], Started: true, LogComplete: true);
        var lines = result.LeftLines(T).ToList();
        Assert.Equal(2, lines.Count);
        var kept = Assert.Single(lines, l => l.Contains("copy that stays", StringComparison.Ordinal));
        Assert.DoesNotContain("should not happen", kept, StringComparison.Ordinal);
        Assert.Contains(": 1", kept, StringComparison.Ordinal);
        Assert.Single(lines, l => l.Contains("should not happen", StringComparison.Ordinal)); // a real refusal still says so
        Assert.DoesNotContain("safety check", BatchResult.LeftWord(T, result.Files[0]), StringComparison.Ordinal);
        var log = ActionLogFormat.WhyLeft(T, [new(@"C:\a", 1, Outcome.SkippedGuard, reason, null)]);
        Assert.Contains("copy that stays", log, StringComparison.Ordinal);
        Assert.DoesNotContain("safety check", log, StringComparison.Ordinal);
    }

    // Requirement: ACT-08
    [Theory]
    [InlineData("ends with a dot.")]
    [InlineData("ends with a space ")]
    public void A_name_Windows_cannot_handle_is_left_out_and_counted(string name)
    {
        var old = DateTime.UtcNow.AddDays(-5);
        var good = Path.Combine(_temp, "good.tmp");
        var bad = Exact(Path.Combine(_temp, name));
        foreach (var f in new[] { good, bad }) { File.WriteAllText(f, "x"); File.SetCreationTimeUtc(f, old); File.SetLastWriteTimeUtc(f, old); }
        try
        {
            var place = new CleanupLocation("t", CleanupGroup.Temporary, CleanupRisk.Safe, ["{Temp}"], OlderThan: TimeSpan.FromDays(1));
            var tokens = new Dictionary<string, string> { ["Temp"] = _temp };
            Assert.Equal([good], PlanBuilder.Files([place], tokens, Now).Select(f => f.Path));
            var measured = CleanupMeasurer.Measure(place, tokens, Now);
            Assert.Equal(1, measured.Files); // what the look counts is what the review lists
            Assert.Equal(1, measured.NamesLeftOut);
        }
        finally { File.Delete(bad); }
    }

    // ----- 160: small ones -----

    // Requirement: REV-01
    [Fact]
    public void Every_save_window_starts_in_Documents()
    {
        var found = 0;
        foreach (var file in Directory.GetFiles(Path.Join(SourceFolder(), "src", "Cetox.App"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("obj", StringComparison.Ordinal)))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"new [\w.]*(SaveFileDialog|OpenFileDialog)[^;]*;"))
            {
                found++;
                Assert.Contains("InitialDirectory", m.Value, StringComparison.Ordinal);
            }
        Assert.True(found >= 2, "the save windows are found");
    }

    // Requirement: ACT-09
    [Fact]
    public void The_log_says_who_refused_and_every_reason()
    {
        ActionLogFormat.ResultLine[] lines =
        [
            new(@"C:\a", 1, Outcome.Failed, Reasons.HeldChanged, null), new(@"C:\b", 1, Outcome.Failed, Reasons.NoFingerprint, null),
            new(@"C:\c", 1, Outcome.Failed, Reasons.HeldMissing, null), new(@"C:\d", 1, Outcome.Failed, "Access is denied.", null),
        ];
        var why = ActionLogFormat.WhyLeft(T, lines);
        foreach (var key in new[] { Reasons.HeldChanged, Reasons.NoFingerprint, Reasons.HeldMissing })
            Assert.Contains(T.ReasonWords(key), why, StringComparison.Ordinal);
        Assert.Contains("Windows refused 1 (Access is denied.", why, StringComparison.Ordinal); // only the one Windows refused
        Assert.DoesNotContain("Windows refused 4", why, StringComparison.Ordinal);
        var sheet = new BatchResult("b", RemoveWay.HoldingArea, lines.Select(l => new FileResult(l.Path, 1, l.Outcome, l.Reason)).ToList(), true, true).LeftLines(T).ToList();
        Assert.Contains("Windows refused, left alone: 1", sheet);
    }

    // Requirement: STA-03
    [Fact]
    public void A_device_without_a_name_is_called_that()
    {
        var line = T.DeviceProblemLine("", 28);
        Assert.StartsWith("A device without a name", line, StringComparison.Ordinal);
        Assert.Contains("28", line, StringComparison.Ordinal);
    }

    /// <summary>The same for an antivirus program and a disk Windows gives no name for: words, never a gap or "?".</summary>
    // Requirement: STA-03
    [Fact]
    public void An_antivirus_and_a_disk_without_a_name_are_called_that()
    {
        string On(bool upToDate) => StatusEvaluator.Security(T, new SecurityFacts(true, "2.0", true, OnOff.On, [new AntivirusFacts("", true, upToDate)], true)).Single(c => c.Title == T.CheckAntivirus).Summary;
        Assert.Contains("without a name", On(true), StringComparison.Ordinal);
        Assert.Contains("without a name", On(false), StringComparison.Ordinal);
        Assert.Contains(StatusEvaluator.Hardware(T, new HardwareFacts([new DiskFacts(" ", "SSD", DiskHealth.Healthy)], null, [])),
            c => c.Title.Contains("without a name (SSD)", StringComparison.Ordinal));
    }

    // Requirement: APP-02
    [Fact]
    public void After_start_again_the_document_is_not_said_to_be_back() =>
        Assert.Contains("not opened again", T.AppStarted("Editor", null), StringComparison.Ordinal);

    // Requirement: ACT-03, NEV-06
    [Fact]
    public void The_result_is_not_headed_Done_when_it_was_stopped_or_nothing_was_moved()
    {
        static BatchResult Of(params Outcome[] o) => new("b", RemoveWay.RecycleBin, o.Select((x, i) => new FileResult(@"C:\" + i, 1, x)).ToList(), true, true);
        Assert.Equal("Done", ResultLines.Heading(T, Of(Outcome.Done, Outcome.SkippedInUse), null));
        var stopped = ResultLines.Heading(T, Of(Outcome.Done, Outcome.Stopped), null);
        var nothing = ResultLines.Heading(T, Of(Outcome.SkippedChanged, Outcome.SkippedInUse), null);
        var none = ResultLines.Heading(T, null, "could not start");
        Assert.DoesNotContain("Done", stopped, StringComparison.Ordinal);
        Assert.Contains("topped", stopped, StringComparison.Ordinal);
        Assert.DoesNotContain("Done", nothing, StringComparison.Ordinal);
        Assert.Equal(nothing, none);
    }

    // Requirement: COD-01, COD-03
    [Theory]
    [InlineData("0")]
    [InlineData("99999")]
    [InlineData("65536")]
    [InlineData("error 99999")]
    public void Any_number_is_a_number_Cetox_does_not_know(string typed)
    {
        var answer = ErrorCodes.Explain(T, typed);
        Assert.Equal(ErrorAnswerKind.Unknown, answer.Kind);
        Assert.Equal(typed.Replace("error ", "", StringComparison.Ordinal), answer.Code); // named as it was typed
        Assert.Null(answer.Meaning);
    }

    // Requirement: DUP-10
    [Fact]
    public void One_sentence_names_both_sizes_of_duplicates()
    {
        foreach (var mb in DuplicateSizes.Choices)
            Assert.Contains(T.DuplicatesAbout(mb).Split(". "), s => s.Contains($"{mb} MB or more", StringComparison.Ordinal) && s.Contains("folders of 1 MB or more", StringComparison.Ordinal));
    }

    // Requirement: WND-05
    [Theory]
    [InlineData("Light.xaml")]
    [InlineData("Dark.xaml")]
    public void Words_on_switched_off_buttons_have_a_contrast_of_3_to_1(string file)
    {
        var text = File.ReadAllText(Path.Join(SourceFolder(), "src", "Cetox.App", "Theme", file));
        double[] Colour(string key)
        {
            var hex = Regex.Match(text, $"x:Key=\"{key}\" Color=\"#([0-9A-Fa-f]{{6}})\"").Groups[1].Value;
            Assert.Equal(6, hex.Length);
            return [.. Enumerable.Range(0, 3).Select(i => (double)Convert.ToInt32(hex.Substring(i * 2, 2), 16))];
        }
        double Number(string key) => double.Parse(Regex.Match(text, $"x:Key=\"{key}\">([0-9.]+)<").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        static double[] Over(double[] top, double[] under, double opacity) => [.. top.Select((c, i) => c * opacity + under[i] * (1 - opacity))];
        static double Light(double[] c)
        {
            static double Part(double v) => v / 255 <= 0.04045 ? v / 255 / 12.92 : Math.Pow((v / 255 + 0.055) / 1.055, 2.4);
            return 0.2126 * Part(c[0]) + 0.7152 * Part(c[1]) + 0.0722 * Part(c[2]);
        }
        static double Contrast(double[] a, double[] b) => (Math.Max(Light(a), Light(b)) + 0.05) / (Math.Min(Light(a), Light(b)) + 0.05);

        var faded = Number("DisabledOpacity");
        foreach (var surface in new[] { "Card", "Paper", "Sidebar", "AttentionSoft", "NeutralSoft" }.Select(Colour))
        {
            Assert.True(Contrast(Over(Colour("DisabledInk"), surface, faded), surface) >= 3, $"{file}: a plain button, {Contrast(Over(Colour("DisabledInk"), surface, faded), surface):0.0} : 1");
            Assert.True(Contrast(Over(Colour("DisabledInk"), surface, Number("DisabledSoftOpacity")), surface) >= 3, $"{file}: a choice");
            var filled = Contrast(Over(Colour("DisabledOnFill"), surface, faded), Over(Colour("DisabledFill"), surface, faded));
            Assert.True(filled >= 3, $"{file}: a filled button, {filled:0.0} : 1");
        }
    }

    private static string SourceFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Join(dir.FullName, "Cetox.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("source folder not found");
    }
}

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Globalization;
using System.Text.RegularExpressions;
using Cetox.Core.Errors;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>COD-01 to COD-03: "Explain this error code". Written from the requirement, before the code (D-079). The words
/// are checked for their sense only.</summary>
public sealed class ErrorCodeRequirementTests
{
    private const string Denied = "0x80070005";

    /// <summary>Any of these says "Windows did not allow it".</summary>
    private const string DeniedWords = "access|permission|allow|denied|administrator|rights";

    private static ErrorAnswer Explain(string? typed) => ErrorCodes.Explain(Texts.English, typed);

    private static string Words(ErrorAnswer a) => a.Meaning + " " + a.NextStep;

    private static string Hex(long code) => "0x" + ((uint)code).ToString("X8", CultureInfo.InvariantCulture);

    private static void IsKnown(ErrorAnswer a, string words)
    {
        Assert.Equal(ErrorAnswerKind.Known, a.Kind);
        Assert.False(string.IsNullOrWhiteSpace(a.Meaning), "says what it means");
        Assert.False(string.IsNullOrWhiteSpace(a.NextStep), "says what to do next");
        Assert.NotEqual(a.Meaning, a.NextStep);
        Assert.Matches("(?i)" + words, Words(a));
    }

    private static void HoldsNoExplanation(ErrorAnswer a)
    {
        Assert.NotEqual(ErrorAnswerKind.Known, a.Kind);
        Assert.Null(a.Meaning);
        Assert.Null(a.NextStep);
    }

    /// <summary>COD-01: the four forms of the entry, and what people do to them while typing or copying.</summary>
    [Theory]
    [InlineData("0x80070005")]
    [InlineData("80070005")]
    [InlineData("-2147024891")]
    [InlineData("0X80070005")]
    [InlineData("  0x80070005  ")]
    [InlineData("\t80070005\r\n")]
    [InlineData("\u00A0-2147024891\u00A0")]
    [InlineData("(0x80070005)")]
    [InlineData("[80070005]")]
    [InlineData("\"0x80070005\"")]
    [InlineData("0x80070005.")]
    [InlineData("0x80070005,")]
    [InlineData("(-2147024891)")]
    [InlineData("Error: 0x80070005")]
    [InlineData("ERROR CODE 80070005")]
    [InlineData("HRESULT:0x80070005")]
    [InlineData("hr=0x80070005;")]
    [InlineData("Something went wrong (error -2147024891).")]
    [InlineData("There were some problems installing updates, but we'll try again later. If you keep seeing this, this may help: (0x80070005)")]
    [InlineData("Windows could not finish.\r\nCode: 0x80070005\r\nTry again.")]
    public void COD_01_every_form_of_access_denied_is_understood(string typed)
    {
        var a = Explain(typed);
        IsKnown(a, DeniedWords);
        Assert.Equal(Denied, a.Code);
    }

    /// <summary>COD-01: the short form means the same as the long one.</summary>
    [Theory]
    [InlineData("5")]
    [InlineData(" 5 ")]
    [InlineData("5.")]
    [InlineData("(5)")]
    [InlineData("error 5")]
    [InlineData("Error code: 5")]
    [InlineData("System error 5 has occurred.\r\n\r\nAccess is denied.")]
    [InlineData("2026-12-31 14:07 copy failed, error 5")]
    public void COD_01_the_short_form_means_the_same(string typed)
    {
        var a = Explain(typed);
        IsKnown(a, DeniedWords);
        Assert.Matches("^0x[0-9A-F]{8}$", a.Code!);
        Assert.EndsWith("0005", a.Code, StringComparison.Ordinal);
        Assert.Equal(Explain(Denied).Meaning, a.Meaning);
        Assert.Equal(Explain(Denied).NextStep, a.NextStep);
    }

    /// <summary>COD-01: common codes with well-known meanings; letters in either case.</summary>
    [Theory]
    [InlineData("0x80070002", "0x80070002", "file|find|found|missing")]
    [InlineData("2", "", "file|find|found|missing")]
    [InlineData("-2147024894", "0x80070002", "file|find|found|missing")]
    [InlineData("0x80070070", "0x80070070", "full|space|room")]
    [InlineData("112", "", "full|space|room")]
    [InlineData("-2147024784", "0x80070070", "full|space|room")]
    [InlineData("0x80073CF9", "0x80073CF9", "store|app|install|package")]
    [InlineData("80073cf9", "0x80073CF9", "store|app|install|package")]
    [InlineData("0x80073cF9", "0x80073CF9", "store|app|install|package")]
    public void COD_01_common_codes_are_explained(string typed, string code, string words)
    {
        var a = Explain(typed);
        IsKnown(a, words);
        if (code.Length > 0) Assert.Equal(code, a.Code);
    }

    /// <summary>COD-01: at least one everyday Windows Update code is known, and what is said fits it.</summary>
    [Fact]
    public void COD_01_Windows_Update_codes_are_explained()
    {
        var known = new[] { "0x80240034", "0x8024402C" }.Select(Explain).Where(a => a.Kind == ErrorAnswerKind.Known).ToList();
        Assert.NotEmpty(known);
        Assert.All(known, a => IsKnown(a, "update|download|connect|network|internet|proxy|server"));
    }

    /// <summary>COD-01: a real code wins from the other numbers in a pasted message.</summary>
    [Theory]
    [InlineData("Step 5 of 7 failed: 0x80070070", "0x80070070")]
    [InlineData("2026-12-31 14:05:02 Error 0x80070002", "0x80070002")]
    [InlineData("31.12.2026 14:05 - 5 updates - 80070002", "0x80070002")]
    [InlineData("KB5034441 failed to install - 0x80070070", "0x80070070")]
    [InlineData("Windows 11 build 26100.5: error -2147024784 after 2 tries", "0x80070070")]
    [InlineData("0x80070002 in C:\\Users\\Alex\\file5.txt line 5", "0x80070002")]
    public void COD_01_other_numbers_in_the_message_are_not_mistaken_for_the_code(string typed, string code)
    {
        var a = Explain(typed);
        Assert.Equal(ErrorAnswerKind.Known, a.Kind);
        Assert.Equal(code, a.Code);
    }

    /// <summary>COD-01: with several codes the answer is about one that is really there, and names which.</summary>
    [Theory]
    [InlineData("0x80070005 0x80070002")]
    [InlineData("0x80070002 (0x80070005)")]
    [InlineData("First 0x80070070, then 80070005.")]
    [InlineData("0x80070005/0x80070005")]
    public void COD_01_with_several_codes_the_answer_belongs_to_one_of_them(string typed)
    {
        var a = Explain(typed);
        Assert.Equal(ErrorAnswerKind.Known, a.Kind);
        Assert.Contains(a.Code![2..], typed, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Explain(a.Code), a);
    }

    /// <summary>COD-01: Windows Setup writes two codes, the result first ("0xC1900101 - 0x20017").</summary>
    [Fact]
    public void COD_01_of_the_two_codes_of_Windows_Setup_the_first_one_is_the_result() =>
        Assert.Equal("0xC1900101", Explain("0xC1900101 - 0x20017").Code);

    /// <summary>COD-01, WND-08: the region of the PC changes nothing (its own minus sign, digits, letter rules).</summary>
    [Theory]
    [InlineData("de-DE")]
    [InlineData("ar-SA")]
    [InlineData("th-TH")]
    [InlineData("tr-TR")]
    [InlineData("fa-IR")]
    [InlineData("sv-SE")]
    public void COD_01_works_the_same_in_every_region(string region)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(region);
            foreach (var typed in new[] { "0x80070005", "80070005", "-2147024891" }) Assert.Equal(Denied, Explain(typed).Code);
            Assert.Equal("0x80073CF9", Explain("80073cf9").Code);
            Assert.Equal(ErrorAnswerKind.Known, Explain("5").Kind);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>COD-01: nothing typed is no mistake of the user, only "nothing typed".</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t\u00A0")]
    public void COD_01_nothing_typed_is_empty(string? typed)
    {
        var a = Explain(typed);
        Assert.Equal(ErrorAnswerKind.Empty, a.Kind);
        Assert.Null(a.Code);
        HoldsNoExplanation(a);
    }

    /// <summary>COD-03: words, dates, times, versions and amounts are not error codes; the 5 in them is not "access denied".</summary>
    [Theory]
    [InlineData("hello")]
    [InlineData("my PC is slow")]
    [InlineData("0x")]
    [InlineData("-")]
    [InlineData("0xZZZZ")]
    [InlineData("31.12.2026")]
    [InlineData("2026-12-31")]
    [InlineData("12/5/2026")]
    [InlineData("14:05")]
    [InlineData("Last tried on 2026-12-05 at 14:05")]
    [InlineData("10.0.26100.5")]
    [InlineData("192.168.0.5")]
    [InlineData("KB5034441")]
    [InlineData("I have 5 files and 2 folders")]
    [InlineData("5 GB free")]
    [InlineData("5%")]
    public void COD_03_what_is_not_a_code_is_called_not_a_code(string typed)
    {
        var a = Explain(typed);
        HoldsNoExplanation(a);
        Assert.Equal(ErrorAnswerKind.NotACode, a.Kind);
        Assert.Null(a.Code);
    }

    /// <summary>COD-03: too long, too big, or with a known code only as a part of it: no explanation, and no crash.</summary>
    [Theory]
    [InlineData("0x800700051")]
    [InlineData("0x8007000500000000000")]
    [InlineData("180070005")]
    [InlineData("99999999999999999999999999")]
    [InlineData("-99999999999999999999999999")]
    [InlineData("-9223372036854775808")]
    [InlineData("-2147483649")]
    [InlineData("4294967301")] // 2^32 + 5
    [InlineData("-4294967291")] // 5 - 2^32
    [InlineData("0x100000005")]
    [InlineData("ABC80070005XYZ")]
    [InlineData("20261231")]
    [InlineData("-5")]
    public void COD_03_a_number_that_only_resembles_a_known_code_is_not_explained(string typed) => HoldsNoExplanation(Explain(typed));

    /// <summary>COD-03: codes Cetox cannot know: it says so, repeats the code and explains nothing.</summary>
    [Theory]
    [InlineData("0x8ABC1234", "0x8ABC1234")]
    [InlineData("8abc1234", "0x8ABC1234")]
    [InlineData("0x8007FFFE", "0x8007FFFE")]
    [InlineData("-2146959362", "0x8007FFFE")]
    [InlineData("0xE0001234", "0xE0001234")]
    [InlineData("The app stopped (0x8abc1234). Please try again.", "0x8ABC1234")]
    public void COD_03_an_unknown_code_is_named_and_not_explained(string typed, string code)
    {
        var a = Explain(typed);
        Assert.Equal(ErrorAnswerKind.Unknown, a.Kind);
        Assert.Equal(code, a.Code);
        HoldsNoExplanation(a);
    }

    /// <summary>COD-03: 0xC0000005 is a crashed program (memory), not "access denied", though it ends in 5 as well. The same
    /// for every other family of codes: the last digits alone say nothing.</summary>
    [Theory]
    [InlineData("0xC0000005", "0xC0000005")]
    [InlineData("C0000005", "0xC0000005")]
    [InlineData("-1073741819", "0xC0000005")]
    [InlineData("Exception code: 0xc0000005", "0xC0000005")]
    [InlineData("0x80040005", "0x80040005")]
    [InlineData("0x80240005", "0x80240005")]
    [InlineData("0x81230005", "0x81230005")]
    [InlineData("0x00070005", "0x00070005")]
    public void COD_03_the_same_last_digits_do_not_mean_the_same_error(string typed, string code)
    {
        var a = Explain(typed);
        Assert.Equal(code, a.Code);
        Assert.NotEqual(Explain(Denied).Meaning, a.Meaning);
        if (a.Kind == ErrorAnswerKind.Known) Assert.DoesNotMatch("(?i)denied|permission", Words(a));
        else HoldsNoExplanation(a);
    }

    /// <summary>COD-01, COD-03: a minus sign copied from a web page may look different. Understood or not, never read as
    /// another code.</summary>
    [Theory]
    [InlineData("\u22122147024891")]
    [InlineData("\u20132147024891")]
    public void COD_03_another_minus_sign_never_leads_to_another_code(string typed) =>
        Assert.True(Explain(typed).Code is null or Denied, "read as " + Explain(typed).Code);

    /// <summary>COD-01, COD-03: over all short codes: the three ways to write one code get one answer; a known one has a
    /// meaning and a next step in calm words, an unknown one has neither.</summary>
    [Fact]
    public void COD_03_all_forms_of_one_code_get_the_same_answer()
    {
        var known = 0;
        for (var n = 1; n <= 0xFFFF; n++)
        {
            var hex = Hex(0x80070000L + n);
            var a = Explain(hex);
            Assert.Equal(hex, a.Code);
            Assert.Equal(a, Explain(hex[2..]));
            Assert.Equal(a, Explain(unchecked((int)(0x80070000L + n)).ToString(CultureInfo.InvariantCulture)));
            if (a.Kind != ErrorAnswerKind.Known)
            {
                Assert.Equal(ErrorAnswerKind.Unknown, a.Kind);
                HoldsNoExplanation(a);
                continue;
            }
            known++;
            IsKnown(a, "[a-z]");
            // NFR-09: calm words, no blame.
            Assert.DoesNotMatch(new Regex(@"!|danger|disaster|panic|act now|hurry|your fault|you broke|you did .*wrong", RegexOptions.IgnoreCase), Words(a));
        }
        Assert.InRange(known, 3, 0xFFFF / 2); // a list of codes somebody wrote words for, never "all of them"
    }

    /// <summary>COD-01: a whole log pasted by mistake is answered quickly too.</summary>
    [Fact]
    public void COD_01_a_very_long_text_is_answered_quickly()
    {
        var watch = Stopwatch.StartNew();
        Assert.Equal(Denied, Explain(string.Concat(Enumerable.Repeat("nothing to see here ", 20_000)) + "0x80070005").Code);
        HoldsNoExplanation(Explain(new string('8', 200_000)));
        HoldsNoExplanation(Explain(new string('(', 200_000)));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"took {watch.Elapsed}");
    }

    /// <summary>COD-02, NEV-08: explaining a code opens no connection and looks up no name.</summary>
    [Fact]
    public void COD_02_nothing_goes_online()
    {
        using var ears = new NetworkEars();
        foreach (var typed in new[] { Denied, "5", "0x8ABC1234", "https://example.org/0x80070005", "nonsense" }) Explain(typed);
        Assert.Empty(ears.Heard);
    }

    /// <summary>Hears .NET's own notices about new connections, web requests and name look-ups.</summary>
    private sealed class NetworkEars : EventListener
    {
        public ConcurrentQueue<string> Heard { get; } = new();

        protected override void OnEventSourceCreated(EventSource eventSource)
        {
            if (eventSource.Name is "System.Net.Http" or "System.Net.Sockets" or "System.Net.NameResolution")
                EnableEvents(eventSource, EventLevel.Informational);
        }

        protected override void OnEventWritten(EventWrittenEventArgs eventData)
        {
            if (eventData.EventName is "RequestStart" or "ConnectStart" or "ResolutionStart")
                Heard.Enqueue(eventData.EventSource.Name + " " + eventData.EventName);
        }
    }

    /// <summary>COD-03 (review of 0.16.0, 1): Device Manager's own numbers are never explained as Windows errors.</summary>
    [Theory]
    [InlineData("Windows cannot load the device driver for this hardware. (Code 39)", "39")]
    [InlineData("This device cannot start. (Code 10)", "10")]
    [InlineData("code 5", "5")]
    public void COD_03_a_device_manager_code_is_not_taken_for_a_windows_error(string typed, string code)
    {
        var a = Cetox.Core.Errors.ErrorCodes.Explain(Texts.English, typed);
        Assert.Equal((Cetox.Core.Errors.ErrorAnswerKind.DeviceManager, code, null, null), (a.Kind, a.Code, a.Meaning, a.NextStep));
        Assert.Contains("Device Manager", Texts.English.ErrorCodeSaid(a), StringComparison.Ordinal);
    }
}

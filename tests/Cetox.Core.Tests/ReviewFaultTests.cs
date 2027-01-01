using Cetox.Core.Actions;
using Cetox.Core.Errors;
using Cetox.Core.Reports;
using Cetox.Core.Watch;
using Xunit;

namespace Cetox.Core.Tests;

/// <summary>Helper review of 0.17.0, part 2: what it found in Cetox.Core, each seen failing before the fix.</summary>
public sealed class ReviewFaultTests
{
    private static readonly TextSet T = Texts.English;

    private static BatchResult Result(params FileResult[] files) => new("20270101-120000-abcd", RemoveWay.RecycleBin, files, true, true);

    /// <summary>1: a file that may be gone was not "left alone", and nobody can say that nothing was removed.</summary>
    // Requirement: NEV-05, NEV-06
    [Theory]
    [InlineData(Reasons.BinLost)]
    [InlineData(Reasons.HelperStoppedUnknown)]
    [InlineData(Reasons.NoAnswerFor)]
    [InlineData(Reasons.StoppedNotSeen)]
    public void A_file_that_may_be_gone_is_not_called_left_alone(string reason)
    {
        var result = Result(new FileResult(@"C:\x\a", 10, Outcome.Failed, reason));
        var said = string.Join(" ", result.LeftLines(T)) + BatchResult.LeftWord(T, result.Files[0])
            + ActionLogFormat.WhyLeft(T, [new(@"C:\x\a", 10, Outcome.Failed, reason, null)]);
        Assert.DoesNotContain("left alone", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Windows refused", said, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(T.ReasonWords(reason), said, StringComparison.Ordinal);
        Assert.NotEqual(T.ResultHeadingNothing, ResultLines.Heading(T, result, null));
        Assert.NotEqual(T.ResultHeading, ResultLines.Heading(T, result, null));
    }

    /// <summary>1: the Recycle Bin's own refusal is Windows', not Cetox's.</summary>
    // Requirement: ACT-02, NEV-06
    [Fact]
    public void The_refusal_of_the_Recycle_Bin_is_Windows_own()
    {
        var file = new FileResult(@"C:\x\a", 10, Outcome.Failed, Reasons.With(Reasons.BinCode, "0x80070005"));
        Assert.False(file.ByCetox);
        Assert.Equal(T.ResultHeadingNothing, ResultLines.Heading(T, Result(file), null));
    }

    /// <summary>2: files had been moved when the cleaning broke off: never "Nothing was removed".</summary>
    // Requirement: NEV-06
    [Fact]
    public void A_cleaning_that_broke_off_is_not_headed_Nothing_was_removed()
    {
        Assert.Equal(T.ResultHeadingStopped, ResultLines.Heading(T, null, T.CleaningFailed("x"), brokeOff: true));
        Assert.Equal(T.ResultHeadingNothing, ResultLines.Heading(T, null, T.NotStartedLog));
    }

    /// <summary>4: an empty battery on the board starts the PC years back for a moment: the history stays.</summary>
    // Requirement: SPC-03, HWA-01
    [Fact]
    public void A_clock_years_back_does_not_cost_the_history()
    {
        var now = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 31, 12, 0, 0)));
        var history = new SpaceHistory();
        var memory = new MemoryFacts(16L << 30, 8L << 30);
        for (var d = 10; d > 0; d--)
        {
            history.Record([new DriveFacts("C:", 1000, 500 + d)], now.AddDays(-d));
            history.RecordMemory(memory, now.AddDays(-d));
        }
        history.Record([new DriveFacts("C:", 1000, 1)], now.AddYears(-6));
        history.RecordMemory(memory, now.AddYears(-6));
        Assert.Null(history.Dropped("C:", now.AddYears(-6))); // days later than the clock say nothing
        history.Record([new DriveFacts("C:", 1000, 400)], now);
        history.RecordMemory(memory, now);
        Assert.Equal(11, history.Points.Count(p => p.Day.Year > 2025));
        Assert.Equal(11, history.Memory.Count(m => m.Day.Year > 2025));
        Assert.Equal(107L, history.Dropped("C:", now));
    }

    /// <summary>9: every file of the batch is accounted for in the line of the first window.</summary>
    // Requirement: ACT-06
    [Fact]
    public void The_line_about_a_broken_off_cleaning_counts_every_file()
    {
        BrokenOff Broken(params FileResult[] files) => new("b", files, BrokenOffKind.Holding, DateTimeOffset.Now, files.Count(f => f.HeldAt is not null));
        var held = new FileResult("a", 1, Outcome.Done, null, "held");
        var gone = new FileResult("b", 1, Outcome.Done, Reasons.RemovedBeforeStop);
        var left = new FileResult("c", 1, Outcome.Stopped, Reasons.StoppedBeforeFile);
        Assert.Contains("1 no longer there", Broken(held, gone, left).Line(T), StringComparison.Ordinal);
        Assert.DoesNotContain("no longer there", Broken(held, left).Line(T), StringComparison.Ordinal);
    }

    /// <summary>13: a number too large for any Windows code is a number all the same.</summary>
    // Requirement: COD-01, COD-03
    [Theory]
    [InlineData("5000000000")]
    [InlineData("99999")]
    public void A_very_large_number_is_not_known_rather_than_no_code(string typed) =>
        Assert.Equal(ErrorAnswerKind.Unknown, ErrorCodes.Explain(T, typed).Kind);
}

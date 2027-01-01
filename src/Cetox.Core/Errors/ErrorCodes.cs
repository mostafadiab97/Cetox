using System.Globalization;
using System.Text.RegularExpressions;

namespace Cetox.Core.Errors;

public enum ErrorAnswerKind
{
    /// <summary>Nothing was typed.</summary>
    Empty,

    /// <summary>What was typed holds no error code Cetox can read.</summary>
    NotACode,

    /// <summary>A code, but not one Cetox knows: it says so and never guesses (COD-03).</summary>
    Unknown,

    Known,

    /// <summary>"Code 39" without "error": Device Manager counts its own codes, and they mean other things than Windows' errors.</summary>
    DeviceManager,
}

/// <param name="Code">The code in Windows' own form, "0x80070005"; null when nothing typed is a code.</param>
/// <param name="Meaning">What it means, for a known code only.</param>
/// <param name="NextStep">What to do next, for a known code only.</param>
public sealed record ErrorAnswer(ErrorAnswerKind Kind, string? Code = null, string? Meaning = null, string? NextStep = null);

/// <summary>"Explain this error code" (FR-21, COD): from a list inside Cetox; nothing goes online.</summary>
public static partial class ErrorCodes
{
    /// <summary>Explains a typed or pasted code: 0x80070005, 80070005, -2147024891 or 5, alone or inside a pasted message.</summary>
    public static ErrorAnswer Explain(TextSet t, string? typed)
    {
        if (string.IsNullOrWhiteSpace(typed)) return new(ErrorAnswerKind.Empty);
        if (OtherNumber(typed) is { } number) return new(ErrorAnswerKind.Unknown, number);
        if (Read(typed.Replace('\u2212', '-').Replace('\u2013', '-')) is not { } code)
            return DeviceCode().Match(typed) is { Success: true } device ? new(ErrorAnswerKind.DeviceManager, device.Groups[1].Value) : new(ErrorAnswerKind.NotACode);
        var shown = "0x" + code.ToString("X8", CultureInfo.InvariantCulture);
        return t.ErrorCodeWords.TryGetValue(code, out var words) ? new(ErrorAnswerKind.Known, shown, words.Meaning, words.NextStep) : new(ErrorAnswerKind.Unknown, shown);
    }

    /// <summary>Windows keeps its own short error numbers in the long form 0x8007nnnn (HRESULT_FROM_WIN32).</summary>
    private const uint ShortCodes = 0x80070000;

    /// <summary>A plain number, alone or after "error", that no Windows code is written as ("0", "99999"): it is named as it was
    /// typed and not known (inbox 160), instead of "no code in this text".</summary>
    private static string? OtherNumber(string text)
    {
        if (WithPrefix().IsMatch(text) || WithoutPrefix().IsMatch(text) || Negative().IsMatch(text) || Plain(text) is not { } number) return null;
        return ulong.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && (n is > 0 and <= 0xFFFF or >= 0x80000000 and <= uint.MaxValue) ? null : number;
    }

    /// <summary>A plain number counts only alone or right after "error": "5 GB" and a date are no codes.</summary>
    private static string? Plain(string text) =>
        Alone().Match(text) is { Success: true } alone ? alone.Groups[1].Value : AfterError().Match(text) is { Success: true } after ? after.Groups[1].Value : null;

    /// <summary>The code in the text, the surest form first; null when there is none. A real code wins from other numbers;
    /// of several, the first one that is an error (the high bit set), as Windows Setup writes them.</summary>
    private static uint? Read(string text)
    {
        uint? other = null;
        foreach (Match m in WithPrefix().Matches(text))
        {
            var value = uint.Parse(m.Groups[1].ValueSpan, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            if (value >= 0x80000000) return value;
            other ??= value; // shown as it is, never as a short code: 0x0000007B is a stop code, 123 a file name problem
        }
        if (WithoutPrefix().Match(text) is { Success: true } hex) return uint.Parse(hex.ValueSpan, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        if (Negative().Match(text) is { Success: true } minus && int.TryParse(minus.ValueSpan, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var signed)) return unchecked((uint)signed);
        if (other is not null) return other;
        if (Plain(text) is not { } number || !uint.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) return null;
        return n is > 0 and <= 0xFFFF ? ShortCodes + n : n >= 0x80000000 ? n : null;
    }

    [GeneratedRegex("(?<![0-9A-Za-z])0[xX]([0-9A-Fa-f]{1,8})(?![0-9A-Za-z])", RegexOptions.CultureInvariant)]
    private static partial Regex WithPrefix();

    /// <summary>Eight signs without "0x": the first is 8 to F (an error), so a date like 20261231 is none.</summary>
    [GeneratedRegex("(?<![0-9A-Za-z-])(?=[A-Fa-f]*[0-9])[89A-Fa-f][0-9A-Fa-f]{7}(?![0-9A-Za-z])", RegexOptions.CultureInvariant)]
    private static partial Regex WithoutPrefix();

    [GeneratedRegex("(?<![0-9A-Za-z.])-[0-9]{9,10}(?![0-9A-Za-z])", RegexOptions.CultureInvariant)]
    private static partial Regex Negative();

    [GeneratedRegex("^[\\s\"'(\\[]{0,8}([0-9]{1,10})[\\s\"')\\].,;:]{0,8}$", RegexOptions.CultureInvariant)]
    private static partial Regex Alone();

    [GeneratedRegex("(?<![A-Za-z])error(?:\\s{1,4}(?:code|number))?\\s{0,4}[:=#(]{0,2}\\s{0,4}([0-9]{1,10})(?![0-9A-Za-z%]|[.,:/-][0-9]|\\s{1,2}(?:[KMGT]?B|%))", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex AfterError();

    [GeneratedRegex("(?<![A-Za-z])code\\s{0,4}[:=#]?\\s{0,4}([0-9]{1,2})(?![0-9A-Za-z%]|[.,:/-][0-9])", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DeviceCode();
}

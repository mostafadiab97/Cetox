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
}

/// <param name="Code">The code in Windows' own form, "0x80070005"; null when nothing typed is a code.</param>
/// <param name="Meaning">What it means, for a known code only.</param>
/// <param name="NextStep">What to do next, for a known code only.</param>
public sealed record ErrorAnswer(ErrorAnswerKind Kind, string? Code = null, string? Meaning = null, string? NextStep = null);

/// <summary>"Explain this error code" (FR-21, COD): from a list inside Cetox; nothing goes online.</summary>
public static class ErrorCodes
{
    /// <summary>Explains a typed or pasted code: 0x80070005, 80070005, -2147024891 or 5, alone or inside a pasted message.</summary>
    public static ErrorAnswer Explain(TextSet t, string? typed) => throw new NotImplementedException();
}

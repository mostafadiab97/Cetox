using Xunit;

namespace Cetox.UiTests;

/// <summary>
/// Tests that need the built program (CETOX_EXE). Without it they are skipped by name, never "passed" (review T-01). In
/// the screen-test step CI sets CETOX_SCREEN=required: there nothing is skipped, and a missing program fails every one.
/// </summary>
public static class Screen
{
    public static string? Exe => Environment.GetEnvironmentVariable("CETOX_EXE") is { Length: > 0 } exe ? exe : null;

    public static bool Required => Environment.GetEnvironmentVariable("CETOX_SCREEN") == "required";

    internal static string? Why => Exe is null && !Required ? "needs the built program (CETOX_EXE); runs in the screen-test step" : null;
}

public sealed class ScreenFactAttribute : FactAttribute
{
    public ScreenFactAttribute() => Skip = Screen.Why!;
}

public sealed class ScreenTheoryAttribute : TheoryAttribute
{
    public ScreenTheoryAttribute() => Skip = Screen.Why!;
}

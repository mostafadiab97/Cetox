namespace Cetox.Core.Cleanup;

/// <summary>From which size single duplicates are listed (DUP-10, D-081). Copied folders are found whole whatever the choice.</summary>
public static class DuplicateSizes
{
    /// <summary>The choices, in MB.</summary>
    public static readonly int[] Choices = [1, 5, 10, 50];

    public const int DefaultMb = 10;

    /// <summary>The remembered choice, or <see cref="DefaultMb"/> when nothing (or something else) was stored.</summary>
    public static int Chosen(int? stored) => stored is { } mb && Choices.Contains(mb) ? mb : DefaultMb;

    public static long Bytes(int mb) => (long)mb << 20;
}

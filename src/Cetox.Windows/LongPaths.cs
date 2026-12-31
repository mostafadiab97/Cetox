using System.Runtime.InteropServices;
using Cetox.Core.Actions;

namespace Cetox.Windows;

/// <summary>Paths in their long form, so that a short name ("RUNNER~1") for the same folder is not taken for another one
/// (review X-10).</summary>
public static class LongPaths
{
    /// <summary>The long form of a path that exists; the path itself when Windows cannot say.</summary>
    public static string Of(string path)
    {
        var full = Path.GetFullPath(path);
        var buffer = new char[32768];
        var length = GetLongPathNameW(full, buffer, buffer.Length);
        return length > 0 && length < buffer.Length ? new string(buffer, 0, length) : full;
    }

    /// <summary>Whether a program file lies in the temporary folder of this account (L-01).</summary>
    public static bool InTemp(string program, string? temp = null) =>
        SafetyGuard.Inside(Of(program), Of(temp ?? Path.GetTempPath()).TrimEnd('\\'));

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetLongPathNameW(string shortPath, [Out] char[] longPath, int size);
}

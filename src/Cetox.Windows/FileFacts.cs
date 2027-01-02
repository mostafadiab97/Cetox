using System.Runtime.InteropServices;

namespace Cetox.Windows;

/// <summary>Small read-only facts about files and processes, gathered without side effects.</summary>
public static class FileFacts
{
    private const FileAttributes RecallOnOpen = (FileAttributes)0x40000;
    private const FileAttributes RecallOnDataAccess = (FileAttributes)0x400000;

    public static bool OnlineOnly(FileAttributes attributes) => (attributes & (FileAttributes.Offline | RecallOnOpen | RecallOnDataAccess)) != 0;

    /// <summary>True when reading the file's contents would download it from the cloud (OneDrive online-only).
    /// Cetox only looks, so it never opens such a file (review 0.1, finding 9).</summary>
    public static bool IsCloudOnly(string path)
    {
        try
        {
            return OnlineOnly(File.GetAttributes(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return true; // unknown: do not open it
        }
    }

    /// <summary>The program file of a process, asked with the smallest right Windows has ("limited query").
    /// Process.MainModule would ask to read the other program's memory, which antivirus tools rightly
    /// distrust (L-01, review 0.1, finding 5).</summary>
    public static string? ProcessImagePath(int processId)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var buffer = new char[1024];
            var size = buffer.Length;
            return QueryFullProcessImageName(handle, 0, buffer, ref size) ? new string(buffer, 0, size) : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private const int ProcessQueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(int access, bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(IntPtr process, int flags, [Out] char[] name, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}

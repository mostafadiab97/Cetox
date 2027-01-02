using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Cetox.Core.Diagnostics;

namespace Cetox.Windows;

/// <summary>What a Windows shortcut (.lnk) opens, read with Windows' own documented reader (IShellLinkW). Nothing is run, looked
/// for or repaired: the file is only read.</summary>
internal static class Shortcut
{
    /// <summary>The full path the shortcut names; null when it names no file (a Store app, a damaged file).</summary>
    public static string? Target(string file)
    {
        object? link = null;
        try
        {
            link = new ShellLink();
            ((IPersistFile)link).Load(file, 0); // 0: read only
            var path = Marshal.AllocCoTaskMem(MaxPath * sizeof(char));
            try
            {
                Marshal.WriteInt16(path, 0);
                ((IShellLinkW)link).GetPath(path, MaxPath, IntPtr.Zero, 0);
                return Marshal.PtrToStringUni(path) is { Length: > 0 } target && Path.IsPathFullyQualified(target) ? target : null;
            }
            finally { Marshal.FreeCoTaskMem(path); }
        }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException or InvalidCastException or ArgumentException or NotSupportedException)
        {
            Diag.Problem("startup", "a shortcut could not be read: " + Diag.P(file), ex);
            return null;
        }
        finally
        {
            if (link is not null) Marshal.FinalReleaseComObject(link);
        }
    }

    private const int MaxPath = 1024;

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    /// <summary>Only the first method is used; the others follow it in Windows' own order and are not declared.</summary>
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath(IntPtr file, int length, IntPtr data, uint flags);
    }
}

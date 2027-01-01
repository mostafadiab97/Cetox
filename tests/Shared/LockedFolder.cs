using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Cetox.Tests;

/// <summary>A folder nobody may list, for the time of a test. The build machine can run tests with Windows' right to make
/// backups switched on, and that right reads every folder whatever its permissions say; so it is switched off in the test's
/// own process (and in what it starts) first, and the lock is checked before the test goes on.</summary>
internal sealed class LockedFolder : IDisposable
{
    private readonly DirectoryInfo _folder;
    private readonly FileSystemAccessRule _rule = new(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.ListDirectory, AccessControlType.Deny);

    public LockedFolder(string folder)
    {
        NoBackupRight();
        _folder = new DirectoryInfo(folder);
        var acl = _folder.GetAccessControl();
        acl.AddAccessRule(_rule);
        _folder.SetAccessControl(acl);
        try { _ = Directory.GetFileSystemEntries(folder); }
        catch (UnauthorizedAccessException) { return; }
        Dispose();
        throw new InvalidOperationException("The test's locked folder can still be read, so the test would say nothing.");
    }

    public void Dispose()
    {
        var acl = _folder.GetAccessControl();
        acl.RemoveAccessRule(_rule);
        _folder.SetAccessControl(acl);
    }

    private static void NoBackupRight()
    {
        if (!OpenProcessToken(GetCurrentProcess(), 0x0020 | 0x0008, out var token)) throw new Win32Exception();
        try
        {
            if (!LookupPrivilegeValueW(null, "SeBackupPrivilege", out var id)) throw new Win32Exception();
            var off = new Privilege { Count = 1, Id = id, Attributes = 0 };
            if (!AdjustTokenPrivileges(token, false, ref off, 0, IntPtr.Zero, IntPtr.Zero)) throw new Win32Exception(); // not held at all: also fine
        }
        finally { CloseHandle(token); }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct Privilege { public int Count; public long Id; public int Attributes; }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool LookupPrivilegeValueW(string? system, string name, out long id);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref Privilege state, int length, IntPtr previous, IntPtr returned);
}

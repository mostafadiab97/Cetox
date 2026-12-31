using System.Runtime.InteropServices;
using Cetox.Core.Startup;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Startup entries of Store apps (APP-03), read only. Windows has no official way for another program to list or switch
/// them, so Cetox reads the numbers Windows' own Startup page keeps for this user and opens that page for changes. An
/// entry counts only while its package is installed for this user (documented package calls).
/// </summary>
internal static class StoreStartupProbe
{
    private const string AppModel = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\";
    private const string StateKeys = AppModel + "SystemAppData";
    private const string PackageKeys = AppModel + @"Repository\Packages\";

    /// <summary>Adds the entries; false when they could not be read.</summary>
    public static bool Read(List<StartupItem> items)
    {
        try
        {
            using var families = Registry.CurrentUser.OpenSubKey(StateKeys, writable: false);
            if (families is null) return true; // a user without any Store app
            var all = true;
            foreach (var family in families.GetSubKeyNames())
            {
                try { ReadFamily(items, families, family); }
                catch (Exception ex) when (Unreadable(ex)) { all = false; }
            }
            return all;
        }
        catch (Exception ex) when (Unreadable(ex) || ex is DllNotFoundException or EntryPointNotFoundException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("startup", "Store apps not read", ex);
            return false;
        }
    }

    private static bool Unreadable(Exception ex) => ex is System.Security.SecurityException or UnauthorizedAccessException or IOException;

    private static void ReadFamily(List<StartupItem> items, RegistryKey families, string family)
    {
        using var key = families.OpenSubKey(family, writable: false);
        if (key is null) return;
        string? package = null;
        foreach (var task in key.GetSubKeyNames())
        {
            using var entry = key.OpenSubKey(task, writable: false);
            if (entry?.GetValue("State") is not int state) continue;
            package ??= Installed(family);
            if (package is null) return; // left over from an app that is gone
            var on = StoreStartup.IsOn(state);
            var name = StoreStartup.Name(DisplayName(package), family);
            items.Add(new StartupItem(name, family, null, StartupScope.ThisUser, StartupSource.StoreApp, on ?? false,
                Publisher: null, Description: null, FileExists: true, Key: family + "!" + task, StateKnown: on is not null));
        }
    }

    private static string? DisplayName(string package)
    {
        using var key = Registry.CurrentUser.OpenSubKey(PackageKeys + package, writable: false);
        if (key?.GetValue("DisplayName") is not string name) return null;
        if (!name.StartsWith('@')) return name;
        var text = new char[512];
        return SHLoadIndirectString(name, text, (uint)text.Length, 0) == 0 ? new string(text, 0, Math.Max(0, Array.IndexOf(text, '\0'))) : null;
    }

    /// <summary>The full name of the package installed for this user, or null when there is none.</summary>
    private static string? Installed(string family)
    {
        uint count = 0, length = 0;
        const int moreData = 122; // ERROR_INSUFFICIENT_BUFFER: there is at least one
        if (GetPackagesByPackageFamily(family, ref count, null, ref length, null) != moreData || count == 0) return null;
        var names = new IntPtr[count];
        var text = new char[length];
        var pinned = GCHandle.Alloc(text, GCHandleType.Pinned); // the names point into this text
        try
        {
            return GetPackagesByPackageFamily(family, ref count, names, ref length, text) == 0 && count > 0 ? Marshal.PtrToStringUni(names[0]) : null;
        }
        finally
        {
            pinned.Free();
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetPackagesByPackageFamily(string packageFamilyName, ref uint count, [Out] IntPtr[]? packageFullNames, ref uint bufferLength, [Out] char[]? buffer);

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHLoadIndirectString(string source, [Out] char[] output, uint outputLength, IntPtr reserved);
}

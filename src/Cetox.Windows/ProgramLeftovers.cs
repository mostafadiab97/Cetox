using System.Diagnostics;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Cetox.Core.Startup;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Folders in Program Files left by apps that are no longer installed (0.9 plan section 6, Q46 A). Strict on purpose:
/// see <see cref="AdminCatalog.MaybeProgramLeftover"/>, plus at least 100 MB, nothing changed inside for 180 days, and
/// no driver file and nothing that looks like a person's own data (<see cref="OwnData"/>) inside. The administrator helper runs the same search again before it moves anything, and moves
/// only to the Recycle Bin.
/// </summary>
public static class ProgramLeftovers
{
    public static IReadOnlyList<(string Folder, long Bytes)> Find(DateTimeOffset now, CancellationToken cancel = default)
    {
        var roots = new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
            .Select(Environment.GetFolderPath).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var installed = CleanupProbe.InstalledNames();
        var used = UsedPaths();
        var list = new List<(string, long)>();
        foreach (var root in roots.Where(Directory.Exists))
        {
            string[] folders;
            try { folders = Directory.GetDirectories(root); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { continue; }
            foreach (var folder in folders)
            {
                cancel.ThrowIfCancellationRequested();
                try
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) continue;
                    if (!AdminCatalog.MaybeProgramLeftover(folder, installed, used)) continue;
                    if (!AdminOnly(folder)) continue; // a folder others can change: a link could be swapped in (review 0.9, 2)
                    var newest = Directory.GetCreationTimeUtc(folder);
                    var driver = false;
                    var userData = false;
                    var ownData = OwnData.In(folder);
                    var (bytes, _, denied) = CleanupMeasurer.Walk(folder, null, null, cancel, (path, _, changed) =>
                    {
                        if (changed > newest) newest = changed;
                        if (path.EndsWith(".sys", StringComparison.OrdinalIgnoreCase)) driver = true;
                        userData = userData || ownData(path); // old programs keep saved games and the like here (DUP-08)
                    });
                    if (!denied && !driver && !userData && bytes >= AdminCatalog.ProgramLeftoverMin && newest < (now - AdminCatalog.ProgramLeftoverUntouched).UtcDateTime)
                        list.Add((folder, bytes));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        return list.OrderByDescending(x => x.Item2).ToList();
    }

    /// <summary>
    /// Whether only administrators and Windows itself can change the folder and everything below it: no owner and no
    /// "allow" entry for anyone else with a right to create, delete, rename, write or change permissions. Only then can
    /// no normal program swap a link in while the helper moves the files to the Recycle Bin by path (review 0.9, 2).
    /// </summary>
    public static bool AdminOnly(string folder)
    {
        try
        {
            if (!AdminOnlyOne(new DirectoryInfo(folder))) return false;
            foreach (var sub in new DirectoryInfo(folder).EnumerateDirectories("*", new EnumerationOptions
                         { RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = 0 }))
                if ((sub.Attributes & FileAttributes.ReparsePoint) != 0 || !AdminOnlyOne(sub)) return false;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or InvalidOperationException)
        {
            return false; // cannot be checked: not offered
        }
    }

    private static readonly System.Security.Principal.SecurityIdentifier[] Trusted =
    [
        new("S-1-5-18"),     // SYSTEM
        new("S-1-5-32-544"), // Administrators
        new("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464"), // TrustedInstaller
    ];

    private const System.Security.AccessControl.FileSystemRights Changing =
        System.Security.AccessControl.FileSystemRights.CreateFiles | System.Security.AccessControl.FileSystemRights.CreateDirectories
        | System.Security.AccessControl.FileSystemRights.Delete | System.Security.AccessControl.FileSystemRights.DeleteSubdirectoriesAndFiles
        | System.Security.AccessControl.FileSystemRights.WriteData | System.Security.AccessControl.FileSystemRights.ChangePermissions
        | System.Security.AccessControl.FileSystemRights.TakeOwnership;

    private static bool AdminOnlyOne(DirectoryInfo dir)
    {
        var acl = dir.GetAccessControl();
        if (acl.GetOwner(typeof(System.Security.Principal.SecurityIdentifier)) is not System.Security.Principal.SecurityIdentifier owner || !Trusted.Contains(owner))
            return false;
        foreach (System.Security.AccessControl.FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(System.Security.Principal.SecurityIdentifier)))
        {
            if (rule.AccessControlType != System.Security.AccessControl.AccessControlType.Allow) continue;
            if ((rule.PropagationFlags & System.Security.AccessControl.PropagationFlags.InheritOnly) != 0) continue; // for children only
            if ((rule.FileSystemRights & Changing) == 0) continue;
            if (rule.IdentityReference is System.Security.Principal.SecurityIdentifier sid && Trusted.Contains(sid)) continue;
            return false;
        }
        return true;
    }

    /// <summary>Every file of the leftover folders, for the review (each folder is its own place root).</summary>
    public static IReadOnlyList<PlannedFile> Files(DateTimeOffset now, CancellationToken cancel = default)
    {
        var files = new List<PlannedFile>();
        foreach (var (folder, _) in Find(now, cancel))
            CleanupMeasurer.Walk(folder, null, null, cancel, (p, s, t) => files.Add(new PlannedFile(p, s, t, AdminCatalog.ProgramLeftovers, folder, UserChose: true)));
        return files;
    }

    /// <summary>Paths Windows still uses: install locations, uninstallers and icons of installed programs, services and
    /// drivers, "App Paths", startup entries and running programs.</summary>
    public static IReadOnlyList<string> UsedPaths()
    {
        var paths = new List<string>();
        void Add(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            var expanded = Environment.ExpandEnvironmentVariables(raw.Trim());
            var exe = StartupCommand.ExecutablePath(expanded.Split(',')[0]); // "x.exe,0" icons; quoted commands
            foreach (var p in new[] { expanded.Trim('"'), exe })
                if (p is { Length: > 3 } && p[1] == ':') paths.Add(p.TrimEnd('\\'));
        }
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            Read(RegistryHive.LocalMachine, view, @"Software\Microsoft\Windows\CurrentVersion\Uninstall", ["InstallLocation", "UninstallString", "DisplayIcon", "InstallSource"], Add);
            Read(RegistryHive.LocalMachine, view, @"Software\Microsoft\Windows\CurrentVersion\App Paths", ["", "Path"], Add);
        }
        Read(RegistryHive.CurrentUser, RegistryView.Registry64, @"Software\Microsoft\Windows\CurrentVersion\Uninstall", ["InstallLocation", "UninstallString", "DisplayIcon"], Add);
        Read(RegistryHive.LocalMachine, RegistryView.Registry64, @"SYSTEM\CurrentControlSet\Services", ["ImagePath"], Add);
        foreach (var item in StartupProbe.Read()) Add(item.ExecutablePath);
        foreach (var p in Process.GetProcesses())
            using (p)
                Add(FileFacts.ProcessImagePath(p.Id));
        return paths;
    }

    /// <summary>A few services keep their own key closed to everyone: that one is skipped, the rest is still read.</summary>
    private static RegistryKey? Open(RegistryKey root, string sub)
    {
        try { return root.OpenSubKey(sub); }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { return null; }
    }

    private static void Read(RegistryHive hive, RegistryView view, string path, string[] values, Action<string?> add)
    {
        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, view).OpenSubKey(path);
            foreach (var sub in root?.GetSubKeyNames() ?? [])
            {
                using var key = Open(root!, sub);
                foreach (var v in values) add(key?.GetValue(v) as string);
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            throw new IOException("Windows' list of programs and services could not be read, so no folder is called a leftover.", ex);
        }
    }
}

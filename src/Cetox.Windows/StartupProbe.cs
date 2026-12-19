using System.Diagnostics;
using Cetox.Core.Startup;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Lists programs that start at sign-in, the way Task Manager's Startup page sees them: the "Run" registry keys of this
/// user and of the PC, and the two Startup folders. Read-only. Every source may fail on its own (D-015).
/// Not yet: Store apps' startup tasks and scheduled tasks (listed as a known gap on the page).
/// </summary>
public static class StartupProbe
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Run32Key = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    public const string ApprovedRun = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public const string ApprovedRun32 = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32";
    public const string ApprovedFolder = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

    public static IReadOnlyList<StartupItem> Read()
    {
        if (ExamplePc.Active) return ExamplePc.Startup; // website pictures (inbox 35)
        var items = new List<StartupItem>();
        ReadRun(items, Registry.CurrentUser, RunKey, Registry.CurrentUser, ApprovedRun, StartupScope.ThisUser);
        ReadRun(items, Registry.LocalMachine, RunKey, Registry.LocalMachine, ApprovedRun, StartupScope.AllUsers);
        ReadRun(items, Registry.LocalMachine, Run32Key, Registry.LocalMachine, ApprovedRun32, StartupScope.AllUsers, wow32: true);
        ReadFolder(items, Environment.GetFolderPath(Environment.SpecialFolder.Startup), Registry.CurrentUser, StartupScope.ThisUser);
        ReadFolder(items, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), Registry.LocalMachine, StartupScope.AllUsers);
        return items;
    }

    private static void ReadRun(List<StartupItem> items, RegistryKey hive, string path, RegistryKey approvedHive, string approvedPath, StartupScope scope, bool wow32 = false)
    {
        try
        {
            using var key = hive.OpenSubKey(path, writable: false);
            if (key is null) return;
            using var approved = approvedHive.OpenSubKey(approvedPath, writable: false);
            foreach (var name in key.GetValueNames())
            {
                if (string.IsNullOrEmpty(name)) continue;
                var command = key.GetValue(name) as string ?? "";
                var enabled = StartupCommand.IsEnabled(approved?.GetValue(name) as byte[]);
                items.Add(Describe(name, command, scope, StartupSource.RegistryRun, enabled) with { Key = name, Wow32 = wow32 });
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // This source cannot be read for this user; the others still are.
        }
    }

    private static void ReadFolder(List<StartupItem> items, string folder, RegistryKey approvedHive, StartupScope scope)
    {
        try
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            using var approved = approvedHive.OpenSubKey(ApprovedFolder, writable: false);
            foreach (var file in Directory.EnumerateFiles(folder))
            {
                var fileName = Path.GetFileName(file);
                if (fileName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                var enabled = StartupCommand.IsEnabled(approved?.GetValue(fileName) as byte[]);
                // A shortcut (.lnk) is shown as itself: its target needs the Shell to resolve, which 0.1 does not do.
                items.Add(Describe(Path.GetFileNameWithoutExtension(file), file, scope, StartupSource.StartupFolder, enabled) with { Key = fileName });
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
        }
    }

    private static StartupItem Describe(string name, string command, StartupScope scope, StartupSource source, bool enabled)
    {
        var exe = StartupCommand.ExecutablePath(Environment.ExpandEnvironmentVariables(command));
        string? publisher = null, description = null;
        var exists = false;
        if (exe is not null)
        {
            try
            {
                exists = File.Exists(exe);
                if (exists && exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !FileFacts.IsCloudOnly(exe))
                {
                    var info = FileVersionInfo.GetVersionInfo(exe); // reads the file's version block; runs nothing
                    publisher = Blank(info.CompanyName);
                    description = Blank(info.FileDescription);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
            }
        }
        return new StartupItem(name, command, exe, scope, source, enabled, publisher, description, exists);
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

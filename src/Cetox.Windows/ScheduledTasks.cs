using System.Runtime.InteropServices;
using System.Security.Principal;
using Cetox.Core.Startup;

namespace Cetox.Windows;

/// <summary>
/// Scheduled tasks that start at sign-in (APP-03), through Windows' documented Task Scheduler interface
/// ("Schedule.Service"). Windows' own tasks (\Microsoft\Windows) are left out and can never be switched here. Turning
/// one off or on is Windows' own "Enabled" switch; the task itself is never changed or deleted.
/// </summary>
public static class ScheduledTasks
{
    private const int HiddenToo = 1;

    /// <summary>Adds the entries; false when the list, or a part of it, could not be read.</summary>
    internal static bool Read(List<StartupItem> items)
    {
        object? service = null;
        try
        {
            service = Connect();
            using var me = WindowsIdentity.GetCurrent();
            return ReadFolder(items, ((dynamic)service).GetFolder(@"\"), me);
        }
        catch (Exception ex) when (Known(ex))
        {
            Cetox.Core.Diagnostics.Diag.Problem("startup", "scheduled tasks not read", ex);
            return false;
        }
        finally
        {
            if (service is not null) Marshal.FinalReleaseComObject(service);
        }
    }

    /// <summary>Turns a task off or on; null when done, else why not ("task-admin": Windows asks for more rights).</summary>
    internal static string? Switch(string path, bool on)
    {
        if (SignInTask.IsWindowsOwn(path)) return "unusual";
        object? service = null;
        try
        {
            service = Connect();
            dynamic task = ((dynamic)service).GetFolder(@"\").GetTask(path);
            task.Enabled = on;
            // Read again: "done" only when Windows says so (NEV-06).
            return (bool)((dynamic)service).GetFolder(@"\").GetTask(path).Enabled == on ? null : "unknown";
        }
        catch (UnauthorizedAccessException) { return "task-admin"; }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException || (uint)ex.HResult is 0x80070002 or 0x80070003) { return "gone"; }
        catch (Exception ex) when (Known(ex)) { return ex.Message; }
        finally
        {
            if (service is not null) Marshal.FinalReleaseComObject(service);
        }
    }

    private static object Connect()
    {
        var type = Type.GetTypeFromProgID("Schedule.Service") ?? throw new InvalidOperationException("no Task Scheduler");
        dynamic service = Activator.CreateInstance(type)!;
        service.Connect();
        return service;
    }

    private static bool ReadFolder(List<StartupItem> items, dynamic folder, WindowsIdentity me)
    {
        if (SignInTask.IsWindowsOwn((string)folder.Path)) return true;
        var all = true;
        foreach (dynamic task in folder.GetTasks(HiddenToo))
        {
            try
            {
                if (SignInTask.Read((string)task.Path, (string)task.Xml, (bool)task.Enabled, user => IsMe(user, me)) is { } item)
                    items.Add(StartupProbe.WithFileFacts(item));
            }
            catch (Exception ex) when (Known(ex)) { all = false; } // gone meanwhile, or closed to this account
        }
        foreach (dynamic sub in folder.GetFolders(0))
        {
            try { all &= ReadFolder(items, sub, me); }
            catch (Exception ex) when (Known(ex)) { all = false; }
        }
        return all;
    }

    private static bool Known(Exception ex) => ex is COMException or UnauthorizedAccessException or IOException or InvalidOperationException or InvalidCastException
        or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException;

    /// <summary>A task names its user as a SID, "PC\name" or just "name".</summary>
    private static bool IsMe(string user, WindowsIdentity me)
    {
        if (user.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase)) return user.Equals(me.User?.Value, StringComparison.OrdinalIgnoreCase);
        if (user.Equals(me.Name, StringComparison.OrdinalIgnoreCase)) return true;
        try { return new NTAccount(user).Translate(typeof(SecurityIdentifier)).Equals(me.User); }
        catch (Exception ex) when (ex is IdentityNotMappedException or SystemException) { return false; }
    }
}

using Cetox.Core.Actions;
using Cetox.Core.Startup;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Turns startup apps off and on (FR-14) with Windows' own switch (<see cref="StartupApproval"/>). The log line is
/// written first; without it nothing changes. Items for all users need administrator rights: they are changed only when
/// <c>localMachine</c> is given (the administrator helper, after Windows' prompt), otherwise refused with "admin".
/// Every item ends with a result; nothing fails silently.
/// </summary>
public static class StartupSwitch
{
    public sealed record Result(StartupItem Item, bool Done, string? Why = null);

    /// <param name="currentUser">The registry hive of this user (a test hive in tests).</param>
    /// <param name="localMachine">The machine-wide hive, given only by the administrator helper.</param>
    public static IReadOnlyList<Result> Apply(IReadOnlyList<StartupItem> items, bool on, IActionLog log, DateTimeOffset now, RegistryKey? currentUser = null,
        RegistryKey? localMachine = null)
    {
        currentUser ??= Registry.CurrentUser;
        var batch = "startup-" + now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        if (items.Count == 0) return [];
        if (!log.Append(ActionLogFormat.Note(on ? "startup-on" : "startup-off", batch, now, items.Select(Describe))))
            return items.Select(i => new Result(i, false, "log")).ToList(); // no line, no change
        var results = new List<Result>();
        foreach (var item in items)
        {
            var allUsers = item.Scope == StartupScope.AllUsers;
            if (allUsers && localMachine is null) { results.Add(new(item, false, "admin")); continue; }
            if (item.Key is not { Length: > 0 } key) { results.Add(new(item, false, "unknown")); continue; }
            if (!item.CanSwitch) { results.Add(new(item, false, "windows-only")); continue; }
            if (Gone(item, allUsers ? localMachine! : currentUser)) { results.Add(new(item, false, "gone")); continue; }
            if (item.Source == StartupSource.ScheduledTask)
            {
                var why = ScheduledTasks.Switch(key, on);
                results.Add(new(item, why is null, why));
                continue;
            }
            var path = item.Source == StartupSource.StartupFolder ? StartupProbe.ApprovedFolder
                : allUsers && item.Wow32 ? StartupProbe.ApprovedRun32 : StartupProbe.ApprovedRun;
            try
            {
                using var approved = (allUsers ? localMachine! : currentUser).CreateSubKey(path, writable: true);
                var next = StartupApproval.Set(approved.GetValue(key) as byte[], on, now.UtcDateTime);
                if (next is null) { results.Add(new(item, false, "unusual")); continue; }
                approved.SetValue(key, next, RegistryValueKind.Binary);
                results.Add(new(item, true));
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                results.Add(new(item, false, ex.Message));
            }
        }
        return results;
    }

    /// <summary>The entry was taken away since the list was read, by its program or in Windows: there is nothing to switch, and a
    /// value written for it would stay behind (APP-01). A scheduled task says so itself.</summary>
    private static bool Gone(StartupItem item, RegistryKey hive)
    {
        try
        {
            if (item.Source == StartupSource.StartupFolder) return !File.Exists(item.Command);
            if (item.Source != StartupSource.RegistryRun) return false;
            using var run = hive.OpenSubKey(item.Wow32 ? StartupProbe.Run32Key : StartupProbe.RunKey, writable: false);
            return run?.GetValue(item.Key) is null;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false; // not known: the switch itself says what Windows answers
        }
    }

    /// <summary>"Name (Run)", "Name (Startup folder)" or "Name (scheduled task)": what the log keeps; no paths.</summary>
    public static string Describe(StartupItem item) =>
        $"{item.Name} ({item.Source switch { StartupSource.StartupFolder => "Startup folder", StartupSource.ScheduledTask => "scheduled task", StartupSource.StoreApp => "Store app", _ => "Run" }}{(item.Scope == StartupScope.AllUsers ? ", all users" : "")})";
}

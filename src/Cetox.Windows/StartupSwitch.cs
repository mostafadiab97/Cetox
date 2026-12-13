using Cetox.Core.Actions;
using Cetox.Core.Startup;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Turns startup apps off and on (FR-14) with Windows' own switch (<see cref="StartupApproval"/>). The log line is
/// written first; without it nothing changes. Items for all users need administrator rights and are refused here
/// (they go through the admin prompt). Every item ends with a result; nothing fails silently.
/// </summary>
public static class StartupSwitch
{
    public sealed record Result(StartupItem Item, bool Done, string? Why = null);

    /// <param name="currentUser">The registry hive of this user (a test hive in tests).</param>
    public static IReadOnlyList<Result> Apply(IReadOnlyList<StartupItem> items, bool on, IActionLog log, DateTimeOffset now, RegistryKey? currentUser = null)
    {
        currentUser ??= Registry.CurrentUser;
        var batch = "startup-" + now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        if (items.Count == 0) return [];
        if (!log.Append(ActionLogFormat.Note(on ? "startup-on" : "startup-off", batch, now, items.Select(Describe))))
            return items.Select(i => new Result(i, false, "log")).ToList(); // no line, no change
        var results = new List<Result>();
        foreach (var item in items)
        {
            if (item.Scope != StartupScope.ThisUser) { results.Add(new(item, false, "admin")); continue; }
            if (item.Key is not { Length: > 0 } key) { results.Add(new(item, false, "unknown")); continue; }
            var path = item.Source == StartupSource.StartupFolder ? StartupProbe.ApprovedFolder : StartupProbe.ApprovedRun;
            try
            {
                using var approved = currentUser.CreateSubKey(path, writable: true);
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

    /// <summary>"Name (Run)" or "Name (Startup folder)": what the log keeps; no paths.</summary>
    public static string Describe(StartupItem item) =>
        $"{item.Name} ({(item.Source == StartupSource.StartupFolder ? "Startup folder" : "Run")}{(item.Scope == StartupScope.AllUsers ? ", all users" : "")})";
}

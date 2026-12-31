using System.Text.Json;
using Cetox.Core.Startup;
using Cetox.Core.Watch;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>
/// Keeps the space history in %APPDATA%\Cetox\history.json. Same rules as the settings file: atomic write, a broken or
/// newer-format file is set aside (never lost), and a failure to save never stops the app. The file is a cache of
/// facts; deleting it only empties the charts.
/// </summary>
public sealed class HistoryStore(string folder)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public string FilePath => Path.Join(folder, "history.json");

    public static HistoryStore ForCurrentUser() =>
        // Local, not roaming: the history belongs to this PC; a roaming profile would mix two PCs' "C:" (finding 3).
        new(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cetox"));

    /// <summary>True when the file exists but could not be read (locked by a virus scan or the sign-in check). Saving is
    /// then refused, so 400 days of history are never replaced by an empty one (review 0.3, finding 2).</summary>
    public bool ReadFailed { get; private set; }

    public SpaceHistory Load()
    {
        ReadFailed = false;
        try
        {
            if (!File.Exists(FilePath)) return new SpaceHistory();
            var h = JsonSerializer.Deserialize<SpaceHistory>(File.ReadAllText(FilePath), Json);
            if (h is not null && h.Version == SpaceHistory.FormatVersion) return h;
            SetAside("other-version"); // a format this Cetox does not know: keep it, start fresh (caches versioned)
        }
        catch (JsonException)
        {
            SetAside("broken");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ReadFailed = true;
        }
        return new SpaceHistory();
    }

    public bool Save(SpaceHistory history)
    {
        if (ReadFailed) return false;
        var temp = FilePath + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, history, Json);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return false; // a full disk must not stop Cetox (L-04)
        }
    }

    private void SetAside(string why)
    {
        try { File.Move(FilePath, FilePath + "." + why + "-" + DateTime.Now.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture), overwrite: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

/// <summary>
/// The opt-in check at sign-in (FR-02): one value in this user's Run key, visible in Cetox's own startup list and in
/// Task Manager, removed when the user unticks the box. Nothing else starts Cetox in the background (NFR-09).
/// </summary>
public static class SignInCheck
{
    /// <summary>The same name as Task Manager shows (the program's description, SPC-06).</summary>
    public const string ValueName = "Cetox PC";

    /// <summary>The name until 0.15.0; <see cref="Repair"/> moves it, with Windows' own switch as it is.</summary>
    public const string OldName = "Cetox PC space check";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>On as Windows sees it: the entry is there and was not turned off in Task Manager, in Windows' Settings
    /// or on Cetox's own Startup page (second review O R-16).</summary>
    public static bool IsOn() => Current() is not null && StartupCommand.IsEnabled(Approved());

    private static byte[]? Approved()
    {
        using var key = Registry.CurrentUser.OpenSubKey(StartupProbe.ApprovedRun);
        return key?.GetValue(ValueName) as byte[];
    }

    /// <summary>The stored command, or null when the check is off.</summary>
    public static string? Current()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) as string;
    }

    /// <summary>At start: if the check points at a Cetox that is not there any more (a moved portable copy), point it here.
    /// One that is still there keeps it: a copy opened once from a USB stick must not take it over (second review).</summary>
    public static void Repair(string exePath)
    {
        MoveOldName();
        if (Current() is { } command && NeedsRepair(command, exePath, File.Exists)) Write(exePath);
    }

    private static void MoveOldName()
    {
        try
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (run?.GetValue(OldName) is not string command) return;
            using var approved = Registry.CurrentUser.OpenSubKey(StartupProbe.ApprovedRun, writable: true);
            if (run.GetValue(ValueName) is null)
            {
                // The switch first: turned off by the user, the check must never run in between.
                if (approved?.GetValue(OldName) is byte[] choice) approved.SetValue(ValueName, choice, RegistryValueKind.Binary);
                run.SetValue(ValueName, command, RegistryValueKind.String);
            }
            run.DeleteValue(OldName, throwOnMissingValue: false);
            approved?.DeleteValue(OldName, throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Cetox.Core.Diagnostics.Diag.Problem("startup", "the sign-in check keeps its old name", ex);
        }
    }

    public static bool NeedsRepair(string command, string exePath, Func<string, bool> exists) =>
        StartupCommand.ExecutablePath(command) is not { } old || (!old.Equals(exePath, StringComparison.OrdinalIgnoreCase) && !exists(old));

    /// <summary>Only the entry: whether Windows runs it stays as the user left it.</summary>
    private static bool Write(string exePath)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            key.SetValue(ValueName, $"\"{exePath}\" --watch", RegistryValueKind.String);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false;
        }
    }

    /// <summary>Turns the check on or off. Returns false when Windows refused (policy, no access).</summary>
    public static bool Set(bool on, string exePath)
    {
        if (on && !Write(exePath)) return false;
        try
        {
            if (!on)
            {
                using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                key.DeleteValue(OldName, throwOnMissingValue: false);
            }
            // Windows' own switch: turned off earlier in Task Manager, the entry would never run although it is there.
            if (Approved() is null) return true;
            using var approved = Registry.CurrentUser.CreateSubKey(StartupProbe.ApprovedRun, writable: true);
            approved.DeleteValue(ValueName, throwOnMissingValue: false); // no value means on
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false;
        }
    }
}

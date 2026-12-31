using System.Runtime.InteropServices;
using Cetox.Core.Actions;

namespace Cetox.Windows;

/// <summary>
/// The folders the safety guard protects on this PC, read where Windows itself keeps them (known folders, also when the
/// user moved them, for example into OneDrive), and the drives a holding area may use.
/// </summary>
public static class Protection
{
    // FOLDERID values (documented, KnownFolders.h).
    private static readonly Guid[] UserKnownFolders =
    [
        new("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"), // Desktop
        new("FDD39AD0-238F-46AF-ADB4-6C85480369C7"), // Documents
        new("374DE290-123F-4565-9164-39C4925E467B"), // Downloads
        new("4BD8D571-6D19-48D3-BE97-422220080E43"), // Music
        new("33E28130-4E1E-4676-835A-98395C3BC3BB"), // Pictures
        new("18989B1D-99B5-455B-841C-AB7C74E4DDFC"), // Videos
        new("1777F761-68AD-4D8A-87BD-30B759FA33DD"), // Favorites
        new("56784854-C6CB-462B-8169-88E350ACB882"), // Contacts
        new("4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4"), // Saved Games
        new("BFB9D5E0-C6A9-404C-B2B2-AE6DB6AF4968"), // Links
        new("7D1D3A04-DEBB-4115-95CF-2F29DA2920DA"), // Searches
        new("A520A1A4-1780-4FF6-BD18-167343C5AF16"), // LocalAppDataLow (holds no Safe place in 0.5)
    ];

    /// <summary>The guard for this PC: the user's own folders, OneDrive, Windows and program folders, Cetox's own
    /// folders and every holding area are protected; the profile and AppData folders can never be a place.</summary>
    public static SafetyGuard Guard()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var trees = new List<string>();
        // The user's own folders are protected unless the user ticked the very file (FR-15); see SafetyGuard.
        var personal = UserKnownFolders.Select(KnownFolder).OfType<string>().ToList();
        trees.AddRange(new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }.Select(Environment.GetEnvironmentVariable).OfType<string>());
        // The registry too: a program started from a service or an old session may have no OneDrive variables (second review).
        var (oneDrive, known) = OneDriveFolders(profile);
        trees.AddRange(oneDrive);
        if (!known) // set up, but its folder cannot be found: the user's own folders may be in it, so nothing there may go
        {
            Cetox.Core.Diagnostics.Diag.Problem("guard", "OneDrive is set up but its folder is not known; the user's own folders are not touched");
            trees.AddRange(personal);
        }
        var (cloud, allRead) = SyncFolders();
        if (!allRead) trees.AddRange(personal); // a cloud folder Cetox cannot name may lie in them (the same rule as for OneDrive)
        if (CleanupProbe.SandboxTokens is { } sandbox) trees.Add(Path.Join(sandbox["UserProfile"], "OneDrive")); // screen tests: more protection only
        trees.AddRange(new[]
        {
            Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86,
            Environment.SpecialFolder.CommonApplicationData,
        }.Select(Environment.GetFolderPath));
        trees.Add(Path.Join(local, "Cetox"));   // the installed app and its holding of nothing else
        trees.Add(Path.Join(local, ActionLogFile.HistoryFolderName)); // the log's second copy (inbox 71)
        trees.Add(Path.Join(roaming, "Cetox")); // settings and history
        trees.AddRange(DriveInfo.GetDrives().Select(d => Path.Join(d.Name, FileActions.HoldingFolderName)));
        var users = Path.GetDirectoryName(profile);
        var neverARoot = new[] { profile, local, roaming, users, Path.Join(profile, "AppData"), Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments) };
        return new SafetyGuard(trees.Where(t => !string.IsNullOrEmpty(t)), neverARoot.OfType<string>().Where(p => p.Length > 0), personal, cloud);
    }

    /// <summary>The OneDrive folders of this user: each account's "UserFolder" and the "OneDrive…" folders in the
    /// profile. False when an account is signed in and neither gives a folder.</summary>
    public static (IReadOnlyList<string> Folders, bool Known) OneDriveFolders(string profile, string key = @"Software\Microsoft\OneDrive\Accounts")
    {
        var folders = new List<string>();
        var known = true;
        try { folders.AddRange(Directory.GetDirectories(profile, "OneDrive*")); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        try
        {
            using var accounts = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key);
            foreach (var name in accounts?.GetSubKeyNames() ?? [])
            {
                using var account = accounts!.OpenSubKey(name);
                if (account?.GetValue("UserFolder") is string { Length: > 3 } folder) folders.Add(folder);
                else if (account?.GetValue("UserEmail") is string { Length: > 0 } && folders.Count == 0) known = false;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { known = folders.Count > 0; }
        return (folders, known || folders.Count > 0);
    }

    /// <summary>Downloads where Windows keeps it, also when the user moved it to another drive (review R-09).</summary>
    public static string Downloads() => KnownFolder(new("374DE290-123F-4565-9164-39C4925E467B")) is { Length: > 3 } folder ? folder
        : Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    /// <summary>Folders that a cloud program keeps the same on other devices, as far as the program registers them with Windows
    /// (review D-15; not every one does): protected like OneDrive, since a file removed here goes there too. False when
    /// an entry could not be read.</summary>
    public static (IReadOnlyList<string> Folders, bool AllRead) SyncFolders(string key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\SyncRootManager", Microsoft.Win32.RegistryKey? hive = null)
    {
        var folders = new List<string>();
        var allRead = true;
        void Try(Action read)
        {
            try { read(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                allRead = false;
                Cetox.Core.Diagnostics.Diag.Problem("guard", "a cloud folder registered with Windows could not be read; the user's own folders are not touched", ex);
            }
        }
        Try(() =>
        {
            using var all = (hive ?? Microsoft.Win32.Registry.LocalMachine).OpenSubKey(key);
            foreach (var name in all?.GetSubKeyNames() ?? [])
                Try(() => // each on its own: one closed entry does not hide the others
                {
                    using var roots = all!.OpenSubKey(name + @"\UserSyncRoots");
                    foreach (var user in roots?.GetValueNames() ?? [])
                        if (roots!.GetValue(user) is string { Length: > 3 } folder) folders.Add(folder.TrimEnd('\\'));
                });
        });
        return (folders.Distinct(StringComparer.OrdinalIgnoreCase).ToList(), allRead);
    }

    public static string? KnownFolder(Guid id)
    {
        var code = SHGetKnownFolderPath(id, 0, IntPtr.Zero, out var ptr);
        try { return code == 0 ? Marshal.PtrToStringUni(ptr) : null; }
        finally { Marshal.FreeCoTaskMem(ptr); } // freed also when the call failed (documented; a null pointer is fine)
    }

    /// <summary>The drives as the way chooser needs them. "Fixed" means a fixed disk that is not on USB (an external disk
    /// that calls itself fixed counts as removable: held files must not leave with it, Q35 A).</summary>
    public static IReadOnlyList<DriveSpace> Drives(string windowsDrive)
    {
        var list = new List<DriveSpace>();
        foreach (var d in DriveInfo.GetDrives())
        {
            var name = d.Name.TrimEnd('\\');
            try
            {
                var ready = d.IsReady;
                var fixedDisk = d.DriveType == DriveType.Fixed && !IsUsb(name);
                var other = !name.Equals(windowsDrive.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
                // BitLocker as Explorer shows it, for the encryption warning of the holding area (D-060).
                bool? encrypted = null;
                if (ready && fixedDisk)
                    encrypted = Encryption.BitLocker(name) switch
                    {
                        Cetox.Core.Status.OnOff.On => true,
                        Cetox.Core.Status.OnOff.Off => false,
                        _ => (bool?)null,
                    };
                list.Add(new DriveSpace(name, fixedDisk, ready, ready ? d.AvailableFreeSpace : 0, ready && fixedDisk && other && HoldingStore.CanHold(name), encrypted));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                list.Add(new DriveSpace(name, false, false, 0, false));
            }
        }
        // Inbox 75: how Cetox read each drive's encryption, for "Copy diagnostic log" (letters and states only).
        Cetox.Core.Diagnostics.Diag.Info("drives", "encryption: " + string.Join(", ", list.Where(d => d.Fixed && d.Ready)
            .Select(d => $"{d.Name} {(d.Encrypted switch { true => "on", false => "off", _ => "not known" })}")));
        return list;
    }

    /// <summary>The disk's bus as Windows reports it (IOCTL_STORAGE_QUERY_PROPERTY, documented); unknown counts as USB.</summary>
    public static bool IsUsb(string drive)
    {
        using var handle = CreateFileW(@"\\.\" + drive.TrimEnd('\\'), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (handle.IsInvalid) return true;
        var query = new byte[12]; // STORAGE_PROPERTY_QUERY: PropertyId 0 (device), QueryType 0 (standard), 4 spare bytes
        var buffer = new byte[1024];
        if (!DeviceIoControl(handle, 0x002D1400, query, query.Length, buffer, buffer.Length, out var got, IntPtr.Zero) || got < 32) return true;
        var busType = BitConverter.ToInt32(buffer, 28); // STORAGE_DEVICE_DESCRIPTOR.BusType
        return busType == 7; // BusTypeUsb
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags, IntPtr token, out IntPtr path);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle device, uint code, byte[] input, int inputSize, byte[] output, int outputSize, out int returned, IntPtr overlapped);
}

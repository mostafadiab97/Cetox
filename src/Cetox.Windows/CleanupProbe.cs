using Cetox.Core.Diagnostics;
using System.Runtime.InteropServices;
using Cetox.Core.Actions;
using Cetox.Core.Cleanup;
using Microsoft.Win32;

namespace Cetox.Windows;

/// <summary>Measures every catalog place on this PC (FR-08). Reads only; nothing is removed in 0.3.</summary>
public static class CleanupProbe
{
    /// <summary>"Big old files": at least this big ...</summary>
    public const long BigFileMin = 500L << 20;

    /// <summary>... and not changed for this long.</summary>
    public static readonly TimeSpan BigFileUntouched = TimeSpan.FromDays(180);

    /// <summary>Copies smaller than this are not worth the time it takes to compare them.</summary>
    public const long DuplicateMin = 10L << 20;

    /// <summary>A copied folder is offered from this size (one copy), whatever the size of its files (inbox 49).</summary>
    public const long CopiedFolderMin = 1L << 20;

    /// <summary>Leftover folders: at least this big and untouched for this long.</summary>
    public const long LeftoverMin = 100L << 20;

    public static readonly TimeSpan LeftoverUntouched = TimeSpan.FromDays(180);

    /// <summary>Measures every place, reporting each finished item (for a live list) and honouring Stop.</summary>
    public static Task<IReadOnlyList<CleanupItem>> MeasureAllAsync(IProgress<CleanupItem>? progress, CancellationToken cancel) => Task.Run(() =>
    {
        if (ExamplePc.Active) // website pictures (inbox 35): nothing on this PC is read
        {
            var example = ExamplePc.Cleanup();
            foreach (var item in example) progress?.Report(item);
            return example;
        }
        var now = DateTimeOffset.Now;
        var tokens = Tokens();
        var list = new List<CleanupItem>();
        var running = new Lazy<IReadOnlyCollection<string>>(ProcessProbe.RunningNames); // read once, for the temp rule
        foreach (var loc in CleanupCatalog.All)
        {
            cancel.ThrowIfCancellationRequested();
            CleanupItem item;
            try
            {
                item = loc.Scanner switch
                {
                    CleanupCatalog.RecycleBin => RecycleBin(loc),
                    CleanupCatalog.OneDrive => OneDrive(loc, cancel),
                    CleanupCatalog.OldDownloads => OldDownloads(loc, tokens, now, cancel),
                    CleanupCatalog.BigOldFiles => BigOld(loc, now, cancel),
                    CleanupCatalog.Duplicates => Duplicates(loc, cancel),
                    CleanupCatalog.Leftovers => Leftovers(loc, tokens, now, cancel),
                    AdminCatalog.ProgramLeftovers => ProgramLeftoverItem(loc, now, cancel),
                    OldDrivers.PlaceId => OldDriverItem(loc),
                    _ => CleanupMeasurer.Measure(loc, tokens, now, cancel, running.Value),
                };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or COMException)
            {
                Diag.Problem("look", $"{loc.Id}: not readable", ex);
                item = new CleanupItem(loc, 0, 0, [], NotReadable: true); // never stop the whole look for one place
            }
            Diag.Info("look", $"{loc.Id}: {item.Files:N0} files, {item.Bytes:N0} bytes" + (item.NotReadable ? ", not readable" : ""));
            list.Add(item);
            progress?.Report(item);
        }
        return (IReadOnlyList<CleanupItem>)list;
    }, cancel);

    /// <summary>Set only by "--sandbox" (UI tests): every user folder token points into a test folder.</summary>
    public static IReadOnlyDictionary<string, string>? SandboxTokens { get; set; }

    public static IReadOnlyDictionary<string, string> Tokens()
    {
        if (SandboxTokens is { } sandbox) return sandbox;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["LocalAppData"] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ["AppData"] = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            ["UserProfile"] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ["Temp"] = Path.GetTempPath().TrimEnd('\\'),
            ["Windows"] = windows,
            ["SystemDrive"] = Path.GetPathRoot(windows)?.TrimEnd('\\') ?? "C:",
            ["ProgramData"] = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        };
    }

    /// <summary>The user's own folders (wherever Windows keeps them, also when moved into OneDrive). In a UI-test sandbox:
    /// the same names inside the sandbox.</summary>
    public static IReadOnlyList<string> UserFolders() => SandboxTokens is { } sandbox
        ? SandboxFolders(sandbox, "Desktop", "Documents", "Pictures", "Videos", "Music", "Downloads", @"OneDrive\Documents").Where(Directory.Exists).ToList()
        : new[]
        {
            Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures,
            Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic,
        }.Select(Environment.GetFolderPath)
        .Append(Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"))
        .Where(p => p.Length > 0 && Directory.Exists(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    internal static IEnumerable<string> SandboxFolders(IReadOnlyDictionary<string, string> sandbox, params string[] names) =>
        names.Select(n => Path.Join(sandbox["UserProfile"], n));

    private static CleanupItem RecycleBin(CleanupLocation loc)
    {
        var info = new RecycleBinInfo { Size = Marshal.SizeOf<RecycleBinInfo>() };
        return SHQueryRecycleBinW(null, ref info) == 0
            ? new CleanupItem(loc, info.Bytes, (int)Math.Min(info.Items, int.MaxValue), [])
            : new CleanupItem(loc, 0, 0, [], NotReadable: true);
    }

    /// <summary>OneDrive files kept on this PC that are not set to "Always keep on this device": they can be made
    /// online-only (they stay in OneDrive and download again when opened).</summary>
    private static CleanupItem OneDrive(CleanupLocation loc, CancellationToken cancel)
    {
        const FileAttributes pinned = (FileAttributes)0x80000;
        long bytes = 0;
        var files = 0;
        var roots = OneDriveRoots();
        foreach (var root in roots)
        {
            var (b, f, _) = CleanupMeasurer.Walk(root, null, null, cancel, include: a => (a & pinned) == 0);
            bytes += b;
            files += f;
        }
        return new CleanupItem(loc, bytes, files, roots.Select(r => new CleanupEntry(r)).ToList());
    }

    public static IReadOnlyList<string> OneDriveRoots()
    {
        var list = new List<string>();
        try
        {
            using var accounts = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\OneDrive\Accounts");
            foreach (var name in accounts?.GetSubKeyNames() ?? [])
            {
                using var account = accounts!.OpenSubKey(name);
                if (account?.GetValue("UserFolder") is string folder && Directory.Exists(folder)) list.Add(folder);
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
        }
        return list.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static CleanupItem OldDownloads(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, CancellationToken cancel)
    {
        var entries = new List<CleanupEntry>();
        long bytes = 0;
        var files = 0;
        foreach (var folder in loc.Paths.SelectMany(p => CleanupCatalog.Expand(p, tokens)))
        {
            var (b, f, _) = CleanupMeasurer.Walk(folder, null, now - loc.OlderThan!.Value, cancel, (p, s, t) => entries.Add(new CleanupEntry(p, s, t)));
            bytes += b;
            files += f;
        }
        return new CleanupItem(loc, bytes, files, entries.OrderByDescending(e => e.Size).Take(20).ToList());
    }

    private static CleanupItem BigOld(CleanupLocation loc, DateTimeOffset now, CancellationToken cancel)
    {
        var found = CleanupMeasurer.BigOldFiles(UserFolders(), BigFileMin, BigFileUntouched, now, cancel);
        return new CleanupItem(loc, found.Sum(f => f.Size), found.Count, found.Take(20).Select(f => new CleanupEntry(f.Path, f.Size, f.Changed)).ToList());
    }

    private static CleanupItem Duplicates(CleanupLocation loc, CancellationToken cancel)
    {
        var found = CleanupMeasurer.FindDuplicates(UserFolders(), DuplicateMin, CopiedFolderMin, cancel);
        var entries = found.Folders.Select(f => (Extra: f.Extra, Entry: new CleanupEntry(f.Folders[0] + Path.DirectorySeparatorChar, f.Size, null, f.Folders.Count)))
            .Concat(found.Files.Select(s => (Extra: s.Extra, Entry: new CleanupEntry(s.Paths[0], s.Size, null, s.Paths.Count))))
            .OrderByDescending(x => x.Extra).Take(20).Select(x => x.Entry).ToList();
        return new CleanupItem(loc, found.Extra, found.Files.Sum(s => s.Paths.Count - 1) + found.Folders.Sum(f => f.Files.Count * (f.Folders.Count - 1)), entries);
    }

    private static CleanupItem Leftovers(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, CancellationToken cancel)
    {
        var found = CleanupMeasurer.Leftovers([tokens["AppData"], tokens["LocalAppData"]], InstalledNames(), LeftoverMin, LeftoverUntouched, now, cancel);
        return new CleanupItem(loc, found.Sum(f => f.Size), found.Count, found.Take(20).Select(f => new CleanupEntry(f.Path, f.Size)).ToList());
    }

    private static CleanupItem OldDriverItem(CleanupLocation loc)
    {
        var old = DriverStore.Old();
        return new CleanupItem(loc, old.Sum(p => p.Size), old.Count, old.Take(20).Select(p => new CleanupEntry($"{p.Original} ({p.Provider}, {p.Inf})", p.Size)).ToList());
    }

    private static CleanupItem ProgramLeftoverItem(CleanupLocation loc, DateTimeOffset now, CancellationToken cancel)
    {
        var found = ProgramLeftovers.Find(now, cancel);
        return new CleanupItem(loc, found.Sum(f => f.Bytes), found.Count, found.Take(20).Select(f => new CleanupEntry(f.Folder, f.Bytes)).ToList());
    }

    /// <summary>Names and publishers of installed programs (both registry views, this user and the PC).</summary>
    public static IReadOnlyCollection<string> InstalledNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (hive, view) in new[] { (RegistryHive.CurrentUser, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32) })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view).OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
                foreach (var sub in root?.GetSubKeyNames() ?? [])
                {
                    using var key = root!.OpenSubKey(sub);
                    if (key?.GetValue("DisplayName") is string n) names.Add(n);
                    if (key?.GetValue("Publisher") is string p) names.Add(p);
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
            }
        }
        return names;
    }

    /// <summary>SHQUERYRBINFO: 24 bytes with natural alignment on x64 (Cetox ships for win-x64 only; on x86 the
    /// header packs it to 20 bytes and this layout would need Pack = 1).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct RecycleBinInfo
    {
        public int Size;
        public long Bytes;
        public long Items;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBinW(string? rootPath, ref RecycleBinInfo info);
}

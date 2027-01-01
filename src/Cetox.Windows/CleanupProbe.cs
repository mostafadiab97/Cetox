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

    /// <summary>Single copies from this size on when the user chose nothing (DUP-10, <see cref="DuplicateSizes"/>).</summary>
    public const long DuplicateMin = (long)DuplicateSizes.DefaultMb << 20;

    /// <summary>A copied folder is offered from this size (one copy), whatever the size of its files (inbox 49).</summary>
    public const long CopiedFolderMin = 1L << 20;

    /// <summary>Leftover folders: at least this big and untouched for this long.</summary>
    public const long LeftoverMin = 100L << 20;

    public static readonly TimeSpan LeftoverUntouched = TimeSpan.FromDays(180);

    /// <summary>Measures every place, reporting each finished item (for a live list) and honouring Stop.</summary>
    public static Task<IReadOnlyList<CleanupItem>> MeasureAllAsync(IProgress<CleanupItem>? progress, CancellationToken cancel, long duplicatesFrom = DuplicateMin) => Task.Run(() =>
    {
        var now = DateTimeOffset.Now;
        var tokens = Tokens();
        var list = new List<CleanupItem>();
        var running = new Lazy<IReadOnlyCollection<string>>(ProcessProbe.RunningNames); // read once, for the temp rule
        // The user's folders are walked once for all four readers below (second review F P-05).
        var walk = new Lazy<SharedWalk>(() => new SharedWalk(UserFolders().Concat(OneDriveRoots())));
        foreach (var loc in CleanupCatalog.All)
        {
            cancel.ThrowIfCancellationRequested();
            CleanupItem item;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                item = loc.Scanner switch
                {
                    CleanupCatalog.RecycleBin => RecycleBin(loc),
                    CleanupCatalog.OneDrive => OneDrive(loc, walk.Value, cancel),
                    CleanupCatalog.OldDownloads => OldDownloads(loc, tokens, now, walk.Value, cancel),
                    CleanupCatalog.BigOldFiles => BigOld(loc, now, walk.Value, cancel),
                    CleanupCatalog.Duplicates => Duplicates(loc, walk.Value, duplicatesFrom, cancel),
                    CleanupCatalog.Leftovers => Leftovers(loc, tokens, now, cancel),
                    AdminCatalog.ProgramLeftovers => ProgramLeftoverItem(loc, now, cancel),
                    OldDrivers.PlaceId => OldDriverItem(loc),
                    _ => CleanupMeasurer.Measure(loc, tokens, now, cancel, running.Value, FileActions.IsElsewhere),
                };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or COMException)
            {
                Diag.Problem("look", $"{loc.Id}: not readable", ex);
                item = new CleanupItem(loc, 0, 0, [], NotReadable: true); // never stop the whole look for one place
            }
            Diag.Info("look", $"{loc.Id}: {item.Files:N0} files, {item.Bytes:N0} bytes, {watch.ElapsedMilliseconds:N0} ms" + (item.NotReadable ? ", not readable" : ""));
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
            ["Downloads"] = Protection.Downloads(),
            ["Temp"] = Path.GetTempPath().TrimEnd('\\'),
            ["Windows"] = windows,
            ["SystemDrive"] = Path.GetPathRoot(windows)?.TrimEnd('\\') ?? "C:",
            ["ProgramData"] = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        };
    }

    /// <summary>The user's own folders on this PC's disks (wherever Windows keeps them, also when moved into OneDrive).
    /// Folders on a network or substituted drive are left out (review R-05, <see cref="AwayUserFolders"/>).</summary>
    public static IReadOnlyList<string> UserFolders() => AllUserFolders().Where(Here).ToList();

    /// <summary>On a disk of this PC, and not reached through a link (review D-17): what is elsewhere would be refused at the action.</summary>
    internal static bool Here(string folder) => LocalDisk.Holds(folder) && !FileActions.IsElsewhere(folder);

    /// <summary>The user's own folders that are on a network or substituted drive: not looked at, named on the page.</summary>
    public static IReadOnlyList<string> AwayUserFolders() => AllUserFolders().Where(f => !Here(f)).ToList();

    /// <summary>In a UI-test sandbox: the same names inside the sandbox.</summary>
    private static IReadOnlyList<string> AllUserFolders() => SandboxTokens is { } sandbox
        ? SandboxFolders(sandbox, "Desktop", "Documents", "Pictures", "Videos", "Music", "Downloads", @"OneDrive\Documents").Where(Directory.Exists).ToList()
        : new[]
        {
            Environment.SpecialFolder.Desktop, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures,
            Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic,
        }.Select(Environment.GetFolderPath)
        .Append(Protection.Downloads())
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
    private static CleanupItem OneDrive(CleanupLocation loc, SharedWalk walk, CancellationToken cancel)
    {
        const FileAttributes pinned = (FileAttributes)0x80000;
        long bytes = 0;
        var files = 0;
        var roots = OneDriveRoots();
        foreach (var root in roots)
        {
            foreach (var f in walk.Under(root, cancel).Where(f => (f.Attributes & pinned) == 0))
            {
                bytes += f.Size;
                files++;
            }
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

    private static CleanupItem OldDownloads(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, SharedWalk walk, CancellationToken cancel)
    {
        var entries = new List<CleanupEntry>();
        long bytes = 0;
        var files = 0;
        foreach (var folder in loc.Paths.SelectMany(p => CleanupCatalog.Expand(p, tokens)).Where(Here)) // moved to a network drive: left alone (LOK-09)
        {
            foreach (var f in walk.Under(folder, cancel).Where(f => f.Changed <= (now - loc.OlderThan!.Value).UtcDateTime))
            {
                entries.Add(new CleanupEntry(f.Path, f.Size, f.Changed));
                bytes += f.Size;
                files++;
            }
        }
        return new CleanupItem(loc, bytes, files, entries.OrderByDescending(e => e.Size).Take(20).ToList(),
            NamesLeftOut: walk.LeftOut(loc.Paths.SelectMany(p => CleanupCatalog.Expand(p, tokens)).Where(Here)));
    }

    private static CleanupItem BigOld(CleanupLocation loc, DateTimeOffset now, SharedWalk walk, CancellationToken cancel)
    {
        var found = YourFilesPlanner.BigOld(loc, UserFolders(), now, Protection.Guard(), cancel, walk);
        return new CleanupItem(loc, found.Sum(f => f.Size), found.Count, found.Take(20).Select(f => new CleanupEntry(f.Path, f.Size, f.ChangedUtc)).ToList(),
            NamesLeftOut: walk.LeftOut(UserFolders()));
    }

    private static CleanupItem Duplicates(CleanupLocation loc, SharedWalk walk, long from, CancellationToken cancel)
    {
        var found = DuplicateCache.Find(UserFolders(), from, CopiedFolderMin, fresh: true, cancel, walk);
        var entries = found.Folders.Select(f => (Extra: f.Extra, Entry: new CleanupEntry(f.Folders[0] + Path.DirectorySeparatorChar, f.Size, null, f.Folders.Count)))
            .Concat(found.Files.Select(s => (Extra: s.Extra, Entry: new CleanupEntry(s.Paths[0], s.Size, null, s.Paths.Count))))
            .OrderByDescending(x => x.Extra).Take(20).Select(x => x.Entry).ToList();
        return new CleanupItem(loc, found.Extra, found.Files.Sum(s => s.Paths.Count - 1) + found.Folders.Sum(f => f.Files.Count * (f.Folders.Count - 1)), entries, LimitReached: found.LimitReached,
            NamesLeftOut: walk.LeftOut(UserFolders()));
    }

    internal static IReadOnlyList<string> AppDataHere(IReadOnlyDictionary<string, string> tokens) => new[] { tokens["AppData"], tokens["LocalAppData"] }.Where(Here).ToList();

    private static CleanupItem Leftovers(CleanupLocation loc, IReadOnlyDictionary<string, string> tokens, DateTimeOffset now, CancellationToken cancel)
    {
        var found = CleanupMeasurer.Leftovers(AppDataHere(tokens), ProgramsStillThere(), LeftoverMin, LeftoverUntouched, now, cancel, ProgramLeftovers.UsedPaths());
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

    /// <summary>
    /// Every name a program on this PC goes by, for AppData leftovers (review D-08): installed programs and Store apps,
    /// the names of Start-menu and desktop shortcuts (a portable program the user starts), and the folders in Program
    /// Files and the user's Programs folder. A folder matching any of them is never called a leftover.
    /// </summary>
    public static IReadOnlyCollection<string> ProgramsStillThere()
    {
        var names = new HashSet<string>(InstalledNames(), StringComparer.OrdinalIgnoreCase);
        foreach (var place in new[] { Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu,
                     Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory })
        {
            var folder = Environment.GetFolderPath(place);
            if (folder.Length == 0 || !Directory.Exists(folder)) continue;
            try
            {
                foreach (var link in Directory.EnumerateFiles(folder, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
                    names.Add(Path.GetFileNameWithoutExtension(link));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                     Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs") })
        {
            if (root.Length == 0 || !Directory.Exists(root)) continue;
            try { names.UnionWith(Directory.GetDirectories(root).Select(Path.GetFileName).OfType<string>()); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return names;
    }

    /// <summary>Names and publishers of installed programs (both registry views, this user and the PC) and the names of
    /// this user's Store apps (review D-08).</summary>
    public static IReadOnlyCollection<string> InstalledNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            // The documented registry home of this user's packages (what Get-AppxPackage lists), read only.
            using var packages = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages");
            names.UnionWith(CleanupMeasurer.StorePackageNames(packages?.GetSubKeyNames() ?? []));
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            throw new IOException("The list of Store apps could not be read, so no folder is called a leftover.", ex);
        }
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
                // A list read only in part would call an installed program's folder a leftover (second review).
                throw new IOException("The list of installed programs could not be read, so no folder is called a leftover.", ex);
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

using System.Diagnostics;
using System.IO.Enumeration;

namespace Cetox.Core.Space;

/// <summary>One folder in the space map. Files are not kept one by one (a drive has millions); only their totals
/// and the biggest files of the whole scan (<see cref="SpaceScanResult.BiggestFiles"/>).</summary>
public sealed class SpaceNode
{
    internal SpaceNode(string name, string fullPath, SpaceNode? parent)
    {
        Name = name;
        FullPath = fullPath;
        Parent = parent;
    }

    public string Name { get; }
    public string FullPath { get; }
    public SpaceNode? Parent { get; }

    /// <summary>Bytes of files that are really on this drive, this folder and everything below it.</summary>
    public long Size { get; internal set; }

    /// <summary>Bytes of cloud files that only appear here (OneDrive "online-only"): they take no space on the drive.</summary>
    public long CloudOnlySize { get; internal set; }

    /// <summary>Bytes of the files directly in this folder (not in sub-folders).</summary>
    public long OwnFilesSize { get; internal set; }

    public long FileCount { get; internal set; }
    public long FolderCount { get; internal set; }

    /// <summary>True when some folder at or below this one could not be read (access denied, in use, removed).</summary>
    public bool Incomplete { get; internal set; }

    /// <summary>True for links to other places (junctions, symbolic links): never followed, so nothing is counted twice.</summary>
    public bool IsLink { get; internal set; }

    internal List<SpaceNode> ChildList { get; } = [];

    /// <summary>Sub-folders, biggest first.</summary>
    public IReadOnlyList<SpaceNode> Children => ChildList;

    /// <summary>Share of the parent's size, 0..1.</summary>
    public double ShareOfParent => Parent is { Size: > 0 } p ? (double)Size / p.Size : 1.0;
}

public sealed record BigFile(string Name, string FolderPath, long Size, DateTime LastWriteUtc);

public sealed record ScanProgress(long Files, long Folders, long Bytes, string CurrentFolder);

public sealed class SpaceScanResult
{
    public required SpaceNode Root { get; init; }
    public required IReadOnlyList<BigFile> BiggestFiles { get; init; }
    public required long UnreadableFolders { get; init; }
    /// <summary>Folders Windows itself cannot open, because their name ends with a dot or a space (ACT-08); not in
    /// <see cref="UnreadableFolders"/>.</summary>
    public long OddNames { get; init; }
    public required TimeSpan Elapsed { get; init; }
    public required bool Cancelled { get; init; }

    /// <summary>When the scan ended (for the space history).</summary>
    public DateTimeOffset Finished { get; init; } = DateTimeOffset.Now;
}

/// <summary>
/// Walks a folder tree and adds up sizes. Read-only: it opens no file, it only lists folders.
/// Rules: links (junctions, symbolic links) are not followed; folders that cannot be read are counted as unreadable and
/// the scan goes on (L-03); cloud-only files are counted apart because they take no space on the drive.
/// Without admin rights some system folders cannot be read; the result says how many.
/// </summary>
public static class SpaceScanner
{
    public const int BiggestFilesKept = 100;

    // FILE_ATTRIBUTE_RECALL_ON_OPEN and FILE_ATTRIBUTE_RECALL_ON_DATA_ACCESS: placeholders of cloud files.
    private const FileAttributes RecallOnOpen = (FileAttributes)0x00040000;
    private const FileAttributes RecallOnDataAccess = (FileAttributes)0x00400000;
    private const FileAttributes CloudOnly = FileAttributes.Offline | RecallOnOpen | RecallOnDataAccess;

    private readonly record struct Entry(string Name, bool IsDirectory, bool IsLink, long Length, FileAttributes Attributes, DateTime LastWriteUtc);

    public static Task<SpaceScanResult> ScanAsync(string rootPath, IProgress<ScanProgress>? progress = null, CancellationToken cancel = default) =>
        Task.Run(() => Scan(rootPath, progress, cancel), CancellationToken.None);

    public static SpaceScanResult Scan(string rootPath, IProgress<ScanProgress>? progress = null, CancellationToken cancel = default)
    {
        var watch = Stopwatch.StartNew();
        var full = Path.GetFullPath(rootPath);
        var root = new SpaceNode(DisplayName(full), full, null);
        var biggest = new PriorityQueue<BigFile, long>();
        long files = 0, folders = 0, bytes = 0, unreadable = 0, odd = 0;
        var lastReport = TimeSpan.Zero;
        var cancelled = false;

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = false,
            ReturnSpecialDirectories = false,
            AttributesToSkip = 0, // count hidden and system files too: they take space
        };

        // Depth-first with an explicit stack, so a deep tree cannot overflow the call stack.
        var stack = new Stack<SpaceNode>();
        stack.Push(root);
        var visitOrder = new List<SpaceNode>();
        while (stack.Count > 0)
        {
            if (cancel.IsCancellationRequested)
            {
                cancelled = true;
                break;
            }
            var node = stack.Pop();
            visitOrder.Add(node);
            List<Entry> entries;
            try
            {
                entries = List(node.FullPath, options);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            {
                node.Incomplete = true;
                unreadable++;
                continue;
            }

            foreach (var raw in entries)
            {
                // Only junctions and symbolic links are links. OneDrive placeholders, compressed system files and
                // deduplicated files are reparse points too, but they hold real data and must be counted.
                var e = raw.IsLink ? raw with { IsLink = IsLink(Path.Join(node.FullPath, raw.Name), raw.IsDirectory) } : raw;
                if (e.IsDirectory && !Cleanup.CleanupMeasurer.PlainName(e.Name))
                {
                    // Windows cuts the dot or the space: it would open another folder, or none (ACT-08).
                    node.Incomplete = true;
                    odd++;
                }
                else if (e.IsDirectory)
                {
                    var child = new SpaceNode(e.Name, Path.Join(node.FullPath, e.Name), node) { IsLink = e.IsLink };
                    node.ChildList.Add(child);
                    folders++;
                    if (!e.IsLink) stack.Push(child);
                }
                else if (e.IsLink)
                {
                    // A file symbolic link takes (almost) no space itself; its target is counted where it lives.
                    node.FileCount++;
                    files++;
                }
                else if ((e.Attributes & CloudOnly) != 0)
                {
                    node.CloudOnlySize += e.Length;
                    node.FileCount++;
                    files++;
                }
                else
                {
                    node.OwnFilesSize += e.Length;
                    node.FileCount++;
                    files++;
                    bytes += e.Length;
                    Keep(biggest, new BigFile(e.Name, node.FullPath, e.Length, e.LastWriteUtc));
                }
            }

            if (progress is not null && watch.Elapsed - lastReport > TimeSpan.FromMilliseconds(200))
            {
                lastReport = watch.Elapsed;
                progress.Report(new ScanProgress(files, folders, bytes, node.FullPath));
            }
        }

        // Add up from the leaves: children were visited after their parents.
        for (var i = visitOrder.Count - 1; i >= 0; i--) Total(visitOrder[i]);
        if (cancelled) MarkUnvisited(root, visitOrder);

        progress?.Report(new ScanProgress(files, folders, bytes, full));
        var list = new List<BigFile>(biggest.Count);
        while (biggest.Count > 0) list.Add(biggest.Dequeue());
        list.Reverse();
        return new SpaceScanResult { Root = root, BiggestFiles = list, UnreadableFolders = unreadable, OddNames = odd, Elapsed = watch.Elapsed, Cancelled = cancelled };
    }

    private static List<Entry> List(string path, EnumerationOptions options)
    {
        var enumerable = new FileSystemEnumerable<Entry>(path,
            (ref FileSystemEntry e) => new Entry(
                e.FileName.ToString(),
                e.IsDirectory,
                (e.Attributes & FileAttributes.ReparsePoint) != 0,
                e.IsDirectory ? 0 : e.Length,
                e.Attributes,
                e.LastWriteTimeUtc.UtcDateTime),
            options);
        return [.. enumerable];
    }

    /// <summary>True for junctions and symbolic links (they point elsewhere); false for other reparse points.
    /// Reading the link target does not download a cloud file. When it cannot be read, the entry is treated as a link
    /// (not followed), which is the safe side.</summary>
    public static bool IsLink(string fullPath, bool isDirectory)
    {
        try
        {
            FileSystemInfo info = isDirectory ? new DirectoryInfo(fullPath) : new FileInfo(fullPath);
            return info.LinkTarget is not null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or NotSupportedException)
        {
            return true;
        }
    }

    private static void Keep(PriorityQueue<BigFile, long> heap, BigFile file)
    {
        if (heap.Count < BiggestFilesKept) heap.Enqueue(file, file.Size);
        else if (heap.TryPeek(out _, out var smallest) && file.Size > smallest) heap.EnqueueDequeue(file, file.Size);
    }

    private static void Total(SpaceNode node)
    {
        long size = node.OwnFilesSize, cloud = node.CloudOnlySize, fileCount = node.FileCount, folderCount = 0;
        var incomplete = node.Incomplete;
        foreach (var c in node.ChildList)
        {
            size += c.Size;
            cloud += c.CloudOnlySize;
            fileCount += c.FileCount;
            folderCount += 1 + c.FolderCount;
            incomplete |= c.Incomplete;
        }
        node.Size = size;
        node.CloudOnlySize = cloud;
        node.FileCount = fileCount;
        node.FolderCount = folderCount;
        node.Incomplete = incomplete;
        node.ChildList.Sort((a, b) => b.Size.CompareTo(a.Size));
    }

    private static void MarkUnvisited(SpaceNode root, List<SpaceNode> visited)
    {
        var seen = new HashSet<SpaceNode>(visited);
        var stack = new Stack<SpaceNode>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            if (!seen.Contains(n) && !n.IsLink)
            {
                for (var p = n; p is not null; p = p.Parent) p.Incomplete = true;
            }
            foreach (var c in n.ChildList) stack.Push(c);
        }
    }

    private static string DisplayName(string fullPath)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(fullPath);
        var name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? fullPath : name;
    }
}

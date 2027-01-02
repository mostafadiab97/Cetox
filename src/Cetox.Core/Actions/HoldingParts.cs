namespace Cetox.Core.Actions;

/// <summary>
/// A very large holding cleaning is kept as several ordinary batches that share one id (HLD-12). Each part has its own folder
/// and its own list, small enough to be read back, also by an older Cetox, and by the same strict rules as any batch.
/// For the user they are one: <see cref="Together"/>.
/// </summary>
public static class HoldingParts
{
    /// <summary>A list grows no larger than about this (half of <see cref="HoldingManifest.MaxBytes"/>).</summary>
    public const int PartBytes = HoldingManifest.MaxBytes / 2;

    /// <summary>What a file's entry takes beside its two paths: names, indent, size, fingerprint.</summary>
    private const int EntryRoom = 200 + HoldingManifest.FingerprintRoom;

    /// <summary>What a folder's dates take beside its path.</summary>
    private const int DatesRoom = 260;

    /// <summary>
    /// The plan as one part (itself) or several. Together they hold exactly the files of the plan, each once. The files of a
    /// folder, and of a copied folder, stay together unless they alone are too many.
    /// </summary>
    /// <param name="heldRoot">The folder of this batch in the holding area: every held path begins with it.</param>
    /// <param name="taken">Whether a batch id is in use already.</param>
    public static IReadOnlyList<CleanupPlan> Split(CleanupPlan plan, string heldRoot, Func<string, bool>? taken = null, int partBytes = PartBytes)
    {
        var root = JsonRoom(heldRoot) + EntryRoom;
        var parts = new List<List<PlannedFile>> { new() };
        var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long used = 0;
        foreach (var unit in plan.Files.GroupBy(f => f.CopyFolder ?? AdminCatalog.Parent(f.Path), StringComparer.OrdinalIgnoreCase))
        {
            var files = unit.ToList();
            if (used > 0 && used + files.Sum(f => root + 2L * JsonRoom(f.Path)) + Folders(files[0], add: false) > partBytes) Next();
            foreach (var f in files)
            {
                var room = root + 2L * JsonRoom(f.Path) + Folders(f, add: false);
                if (used > 0 && used + room > partBytes)
                {
                    Next();
                    room = root + 2L * JsonRoom(f.Path) + Folders(f, add: false);
                }
                Folders(f, add: true);
                parts[^1].Add(f);
                used += room;
            }
        }
        if (parts.Count == 1) return [plan];
        var ids = new HashSet<string>(StringComparer.Ordinal) { plan.Id };
        return parts.Select((files, i) => plan with { Id = i == 0 ? plan.Id : Free(), Files = files, Group = plan.Id }).ToList();

        void Next()
        {
            parts.Add([]);
            folders.Clear();
            used = 0;
        }

        // The list names every folder between a file and its place with its dates, and those of copied folders once more.
        long Folders(PlannedFile f, bool add)
        {
            long room = 0;
            for (var d = AdminCatalog.Parent(f.Path); d.Length > 3 && d.Length >= Math.Min(f.Root.Length, f.CopyFolder?.Length ?? int.MaxValue) && !folders.Contains(d); d = AdminCatalog.Parent(d))
            {
                if (add) folders.Add(d);
                room += (f.CopyFolder is null ? 1 : 2) * JsonRoom(d) + DatesRoom;
            }
            return room;
        }

        // The same date and time, so a part is a Cetox batch like any other; only the last four digits differ.
        string Free()
        {
            var begin = plan.Id[..^4];
            for (var n = Convert.ToInt32(plan.Id[^4..], 16) + 1; ; n++)
            {
                var id = begin + (n & 0xFFFF).ToString("x4", System.Globalization.CultureInfo.InvariantCulture);
                if (taken?.Invoke(id) != true && ids.Add(id)) return id;
            }
        }
    }

    /// <summary>At most this many bytes a text takes in a list: a backslash is written twice, letters beyond plain English
    /// and a few signs as "\u1234".</summary>
    public static int JsonRoom(string text)
    {
        var room = 0;
        foreach (var c in text)
            room += char.IsAsciiLetterOrDigit(c) || c is ' ' or '.' or ':' or '-' or '_' or '(' or ')' ? 1 : c == '\\' ? 2 : 6;
        return room;
    }

    /// <summary>Roughly the room Cetox's own lists and log lines of a holding cleaning take on the Windows drive, all written
    /// beside the files it moves (WAY-09).</summary>
    public static long OwnRoom(IReadOnlyCollection<PlannedFile> files) => files.Sum(f => 4L * JsonRoom(f.Path) + 600);

    /// <summary>Never less than <see cref="OwnRoom"/>, without looking at every letter.</summary>
    public static long OwnRoomAtMost(IReadOnlyCollection<PlannedFile> files) => files.Sum(f => 24L * f.Path.Length + 600);

    /// <summary>The batches as the user knows them: the parts of one cleaning as one, with its id, and the parts in
    /// <see cref="HoldingManifest.Parts"/>.</summary>
    public static IReadOnlyList<HoldingManifest> Together(IEnumerable<HoldingManifest> batches) =>
        batches.GroupBy(m => m.Group ?? m.BatchId, StringComparer.Ordinal).Select(g =>
        {
            var parts = g.OrderBy(m => m.BatchId == g.Key ? 0 : 1).ThenBy(m => m.BatchId, StringComparer.Ordinal).ToList();
            var first = parts[0];
            if (parts.Count == 1 && first.Group is null) return first;
            return first with
            {
                BatchId = g.Key,
                Files = parts.SelectMany(m => m.Files).ToList(),
                KeepDays = parts.Max(m => m.KeepDays),
                Folders = parts.SelectMany(m => m.Folders ?? []).ToList() is { Count: > 0 } f ? f : null,
                Dates = parts.SelectMany(m => m.Dates ?? []).DistinctBy(d => d.Path, StringComparer.OrdinalIgnoreCase).ToList() is { Count: > 0 } d ? d : null,
                Parts = parts,
            };
        }).ToList();

    /// <summary>One result for the whole cleaning.</summary>
    public static BatchResult Together(CleanupPlan plan, IReadOnlyList<BatchResult> results) => results.Count == 1 ? results[0] with { BatchId = plan.Id }
        : new(plan.Id, plan.Way, results.SelectMany(r => r.Files).ToList(), results.Any(r => r.Started), results.All(r => r.LogComplete),
            // A copied folder in two parts is looked at twice: what the last look found counts.
            results.SelectMany(r => r.Folders ?? []).GroupBy(f => f.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.Last()).ToList(), plan.Id);
}

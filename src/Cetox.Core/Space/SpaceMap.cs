namespace Cetox.Core.Space;

/// <summary>What one area of the map stands for.</summary>
public enum MapPart
{
    /// <summary>One sub-folder.</summary>
    Folder,

    /// <summary>The files directly in the folder shown.</summary>
    OwnFiles,

    /// <summary>All sub-folders too small for an area of their own, together.</summary>
    SmallFolders,
}

/// <summary>One rectangle of the map, in the units of the size asked for.</summary>
/// <param name="Node">The folder; null for <see cref="MapPart.OwnFiles"/> and <see cref="MapPart.SmallFolders"/>.</param>
/// <param name="Folders">How many sub-folders it stands for: 1 for a folder, 0 for the files.</param>
/// <param name="Size">Bytes, the same number as in the list.</param>
/// <param name="Share">Share of the folder shown, 0..1.</param>
public sealed record MapTile(MapPart Part, SpaceNode? Node, int Folders, long Size, double Share, double X, double Y, double Width, double Height)
{
    /// <summary>True when there is something to see inside: only then the area can be opened.</summary>
    public bool CanOpen => Part == MapPart.Folder && Node is { IsLink: false, Size: > 0 };
}

/// <summary>The map of one scanned folder (MAP-01): rectangles that fill the area, each as big as its share.
/// Known method: "squarified treemap" (rows along the shorter side, as square as possible).</summary>
public static class SpaceMap
{
    /// <summary>No folder gets an area narrower or lower than this; smaller ones go together into one.</summary>
    public const double SmallestSide = 28;

    private readonly record struct Part(MapPart Kind, SpaceNode? Node, int Folders, long Size);

    /// <summary>The areas, biggest first. Empty when there is nothing to show or no room.</summary>
    public static IReadOnlyList<MapTile> Layout(SpaceNode folder, double width, double height)
    {
        if (!(width > 0 && height > 0 && double.IsFinite(width) && double.IsFinite(height))) return [];
        var folders = folder.Children.Where(c => c.Size > 0)
            .OrderByDescending(c => c.Size).ThenBy(c => c.Name, StringComparer.Ordinal).ToList();
        var own = Math.Max(0, folder.OwnFilesSize);
        var total = own + folders.Sum(c => (double)c.Size);
        if (total <= 0) return [];

        // From the most folders that could fit down to none, until each one that keeps its own area is big enough.
        var smallest = SmallestSide * SmallestSide * total / (width * height);
        var shown = folders.Count(c => c.Size >= smallest);
        while (true)
        {
            var parts = folders.Take(shown).Select(c => new Part(MapPart.Folder, c, 1, c.Size)).ToList();
            if (own > 0) parts.Add(new(MapPart.OwnFiles, null, 0, own));
            if (shown < folders.Count) parts.Add(new(MapPart.SmallFolders, null, folders.Count - shown, folders.Skip(shown).Sum(c => c.Size)));
            var tiles = Arrange(parts.OrderByDescending(p => p.Size).ToList(), total, width, height); // stable: equal sizes keep their order
            if (shown == 0 || tiles.All(t => t.Part != MapPart.Folder || (t.Width >= SmallestSide && t.Height >= SmallestSide))) return tiles;
            shown--;
        }
    }

    private static List<MapTile> Arrange(List<Part> parts, double total, double width, double height)
    {
        var tiles = new List<MapTile>(parts.Count);
        double x = 0, y = 0, w = width, h = height, left = total; // the room not used yet, and the bytes it stands for
        for (var from = 0; from < parts.Count;)
        {
            var side = Math.Min(w, h);
            var unit = w * h / left; // area of one byte
            double sum = parts[from].Size;
            var to = from + 1;
            var worst = Worst(parts[from].Size, parts[from].Size, sum, side, unit);
            while (to < parts.Count)
            {
                var next = Worst(parts[from].Size, parts[to].Size, sum + parts[to].Size, side, unit);
                if (next > worst) break;
                worst = next;
                sum += parts[to++].Size;
            }
            var last = to == parts.Count; // the last row takes exactly what is left, so nothing stays empty by rounding
            var thick = last ? Math.Max(w, h) : sum * unit / side;
            var along = 0.0;
            for (var i = from; i < to; i++)
            {
                var length = i == to - 1 ? side - along : side * parts[i].Size / sum;
                var (tx, ty, tw, th) = w >= h ? (x, y + along, thick, length) : (x + along, y, length, thick);
                tiles.Add(new(parts[i].Kind, parts[i].Node, parts[i].Folders, parts[i].Size, parts[i].Size / total, tx, ty, tw, th));
                along += length;
            }
            if (w >= h) { x += thick; w -= thick; }
            else { y += thick; h -= thick; }
            left -= sum;
            from = to;
        }
        return tiles;
    }

    /// <summary>The longest side against the shortest in a row, for its biggest and its smallest part.</summary>
    private static double Worst(double biggest, double smallest, double sum, double side, double unit)
    {
        var row = sum * unit;
        return Math.Max(side * side * biggest * unit / (row * row), row * row / (side * side * smallest * unit));
    }

    /// <summary>A folder's name with what the reader must know about it, the same words in the list and on the map.</summary>
    public static string Label(TextSet t, SpaceNode node) =>
        node.IsLink ? $"{node.Name}  ({t.LinkNotFollowed})" : node.Incomplete ? $"{node.Name}  ({t.NotComplete})" : node.Name;

    /// <summary>The name shown in an area.</summary>
    public static string Label(TextSet t, MapTile tile) => tile.Part switch
    {
        MapPart.OwnFiles => t.OwnFiles,
        MapPart.SmallFolders => t.MapSmallFolders(tile.Folders),
        _ => Label(t, tile.Node!),
    };

    /// <summary>What a screen reader says for an area, with the same facts as the row in the list.</summary>
    public static string Spoken(TextSet t, MapTile tile) => Spoken(Label(t, tile), SizeFormat.Bytes(tile.Size), tile.Share);

    /// <summary>"Videos, 3.2 GB, 45%".</summary>
    public static string Spoken(string label, string size, double share) =>
        $"{label}, {size}, {(share * 100).ToString("0", System.Globalization.CultureInfo.InvariantCulture)}%";
}

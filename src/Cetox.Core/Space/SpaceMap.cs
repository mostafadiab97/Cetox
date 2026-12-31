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
    public bool CanOpen => throw new NotImplementedException();
}

/// <summary>The map of one scanned folder (MAP-01): rectangles that fill the area, each as big as its share.</summary>
public static class SpaceMap
{
    /// <summary>No folder gets an area narrower or lower than this; smaller ones go together into one.</summary>
    public const double SmallestSide = 28;

    /// <summary>The areas, biggest first. Empty when there is nothing to show or no room.</summary>
    public static IReadOnlyList<MapTile> Layout(SpaceNode folder, double width, double height) => throw new NotImplementedException();

    /// <summary>What a screen reader says for an area, with the same facts as the row in the list.</summary>
    public static string Spoken(TextSet t, MapTile tile) => throw new NotImplementedException();
}

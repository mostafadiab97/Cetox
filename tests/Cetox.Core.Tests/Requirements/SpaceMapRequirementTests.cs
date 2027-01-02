using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using Cetox.Core.Reports;
using Cetox.Core.Space;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>MAP-01 and MAP-02: a scanned folder as a map, with the same numbers and the same facts as the list. Written from
/// the requirement, before the code (D-079).</summary>
public sealed class SpaceMapRequirementTests : IDisposable
{
    private const long Mb = 1L << 20, Gb = 1L << 30, Tb = 1L << 40;

    private static readonly TextSet T = Texts.English;

    private readonly string _root = Path.Join(Path.GetTempPath(), "cetox-map-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    // ---- Folders made up in memory (terabytes and thousands of folders do not fit on a test PC) ----

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern SpaceNode NewNode(string name, string fullPath, SpaceNode? parent);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Size")]
    private static extern void SetSize(SpaceNode node, long value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_OwnFilesSize")]
    private static extern void SetOwnFiles(SpaceNode node, long value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_CloudOnlySize")]
    private static extern void SetCloudOnly(SpaceNode node, long value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Incomplete")]
    private static extern void SetIncomplete(SpaceNode node, bool value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_IsLink")]
    private static extern void SetIsLink(SpaceNode node, bool value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_ChildList")]
    private static extern List<SpaceNode> ChildList(SpaceNode node);

    /// <summary>A folder as the scanner leaves it: sub-folders biggest first, the size is the files plus the sub-folders.</summary>
    private static SpaceNode Folder(long ownFiles, params long[] subFolders)
    {
        var folder = NewNode("Made up", "/made-up", null);
        foreach (var size in subFolders.OrderDescending())
        {
            var name = "Folder " + ChildList(folder).Count.ToString(CultureInfo.InvariantCulture);
            var child = NewNode(name, "/made-up/" + name, folder);
            SetSize(child, size);
            SetOwnFiles(child, size);
            ChildList(folder).Add(child);
        }
        SetOwnFiles(folder, ownFiles);
        SetSize(folder, ownFiles + subFolders.Sum());
        return folder;
    }

    private static MapTile FolderTile(SpaceNode node, double share = 0.5) => new(MapPart.Folder, node, 1, node.Size, share, 0, 0, 100, 100);

    private static SpaceNode Named(string name, long size)
    {
        var node = NewNode(name, "/made-up/" + name, null);
        SetSize(node, size);
        SetOwnFiles(node, size);
        return node;
    }

    // ---- The rules every map keeps ----

    /// <summary>MAP-01: everything that must be true of any map: nothing lost, true numbers, true areas, no gap, no overlap.</summary>
    private static void IsTrueMap(SpaceNode folder, double width, double height, IReadOnlyList<MapTile> map)
    {
        Assert.NotEmpty(map);
        var withSize = folder.Children.Where(c => c.Size > 0).ToList();
        var own = map.Where(m => m.Part == MapPart.Folder).ToList();

        // One area per folder, with the numbers of the list.
        Assert.All(own, m =>
        {
            Assert.NotNull(m.Node);
            Assert.Equal(1, m.Folders);
            Assert.Equal(m.Node.Size, m.Size);
            Assert.True(m.Width >= SpaceMap.SmallestSide - 1e-6 && m.Height >= SpaceMap.SmallestSide - 1e-6, $"too small to hit: {m.Width} x {m.Height}");
        });
        var shown = own.Select(m => m.Node!).ToHashSet();
        Assert.Equal(own.Count, shown.Count);
        Assert.Subset(withSize.ToHashSet(), shown);

        // The files directly in the folder.
        var files = map.Where(m => m.Part == MapPart.OwnFiles).ToList();
        Assert.Equal(folder.OwnFilesSize > 0 ? 1 : 0, files.Count);
        Assert.All(files, m =>
        {
            Assert.Null(m.Node);
            Assert.Equal(0, m.Folders);
            Assert.Equal(folder.OwnFilesSize, m.Size);
        });

        // Every other folder is counted in the one area for the small ones, and none of them is bigger than one shown.
        var rest = withSize.Where(c => !shown.Contains(c)).ToList();
        var small = map.Where(m => m.Part == MapPart.SmallFolders).ToList();
        Assert.Equal(rest.Count > 0 ? 1 : 0, small.Count);
        Assert.All(small, m =>
        {
            Assert.Null(m.Node);
            Assert.Equal(rest.Count, m.Folders);
            Assert.Equal(rest.Sum(c => c.Size), m.Size);
        });
        if (rest.Count > 0 && own.Count > 0) Assert.True(rest.Max(c => c.Size) <= own.Min(m => m.Size), "a bigger folder was hidden among the small ones");

        // Together the whole folder, biggest first.
        Assert.Equal(folder.Size, map.Sum(m => m.Size));
        Assert.Equal(1.0, map.Sum(m => m.Share), 6);
        Assert.All(map, m => Assert.Equal((double)m.Size / folder.Size, m.Share, 9));
        Assert.All(map.Zip(map.Skip(1)), p => Assert.True(p.First.Size >= p.Second.Size, "not biggest first"));

        // Areas as big as the shares, inside, filling all, never one over another.
        var all = width * height;
        var side = Math.Max(width, height) * 1e-6;
        Assert.All(map, m =>
        {
            Assert.True(Math.Abs(m.Width * m.Height - m.Share * all) <= all * 1e-6, $"area {m.Width * m.Height}, expected {m.Share * all}");
            Assert.True(m.Width >= 0 && m.Height >= 0, "negative side");
            Assert.True(m.X >= -side && m.Y >= -side && m.X + m.Width <= width + side && m.Y + m.Height <= height + side, "outside the map");
        });
        Assert.True(Math.Abs(map.Sum(m => m.Width * m.Height) - all) <= all * 1e-6, "the map has a gap");
        for (var i = 0; i < map.Count; i++)
            for (var j = i + 1; j < map.Count; j++)
            {
                var (a, b) = (map[i], map[j]);
                var over = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
                var down = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
                Assert.False(over > side && down > side, $"areas {i} and {j} overlap");
            }
    }

    private static IReadOnlyList<MapTile> TrueMap(SpaceNode folder, double width = 800, double height = 600)
    {
        var map = SpaceMap.Layout(folder, width, height);
        IsTrueMap(folder, width, height, map);
        return map;
    }

    // ---- MAP-01: the areas ----

    /// <summary>MAP-01: a really scanned folder: the map has the numbers the scan found.</summary>
    [Fact]
    public void MAP_01_a_scanned_folder_gives_a_map_with_the_same_numbers()
    {
        void Make(string path, int bytes)
        {
            var full = Path.Join(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllBytes(full, new byte[bytes]);
        }
        Make("Videos/holiday.bin", 50_000);
        Make("Music/old/song.bin", 30_000);
        Make("notes.bin", 20_000);
        Directory.CreateDirectory(Path.Join(_root, "Empty"));

        var map = TrueMap(SpaceScanner.Scan(_root).Root);

        Assert.Equal([MapPart.Folder, MapPart.Folder, MapPart.OwnFiles], map.Select(m => m.Part));
        Assert.Equal(["Videos", "Music", null], map.Select(m => m.Node?.Name));
        Assert.Equal([50_000L, 30_000L, 20_000L], map.Select(m => m.Size));
        Assert.True(map[0].CanOpen && map[1].CanOpen);
        Assert.False(map[2].CanOpen);
    }

    /// <summary>MAP-01: folders with plenty of room each get their own area; they are not hidden among the small ones.</summary>
    [Fact]
    public void MAP_01_folders_with_plenty_of_room_have_their_own_area()
    {
        var map = TrueMap(Folder(10 * Gb, 40 * Gb, 25 * Gb, 15 * Gb, 10 * Gb));
        Assert.Equal(4, map.Count(m => m.Part == MapPart.Folder));
        Assert.DoesNotContain(map, m => m.Part == MapPart.SmallFolders);

        map = TrueMap(Folder(0, Gb, Gb, Gb, Gb));
        Assert.Equal(4, map.Count);
        Assert.All(map, m => Assert.Equal(MapPart.Folder, m.Part));
    }

    /// <summary>MAP-01: one part alone fills the whole map.</summary>
    [Fact]
    public void MAP_01_one_part_alone_fills_the_map()
    {
        var folder = Assert.Single(TrueMap(Folder(0, 5)));
        Assert.Equal(MapPart.Folder, folder.Part);
        var files = Assert.Single(TrueMap(Folder(5)));
        Assert.Equal(MapPart.OwnFiles, files.Part);
    }

    /// <summary>MAP-01: folders without a size have no area and are not counted among the small ones.</summary>
    [Fact]
    public void MAP_01_folders_that_take_no_space_are_not_on_the_map()
    {
        var map = TrueMap(Folder(0, 8 * Gb, 4 * Gb, 0, 0, 0));
        Assert.Equal(2, map.Count);
        map = TrueMap(Folder(0, 8 * Tb, 1, 1, 0, 0));
        Assert.Equal(2, Assert.Single(map, m => m.Part == MapPart.SmallFolders).Folders);
    }

    /// <summary>MAP-01: folders too small for an area go together into one, which says how many they are.</summary>
    [Fact]
    public void MAP_01_folders_too_small_go_together()
    {
        // 100 folders of 1/1000 of the map each: 480 units of area, less than the smallest area of 28 x 28.
        var map = TrueMap(Folder(0, [500, 400, .. Enumerable.Repeat(1L, 100)]));
        Assert.Equal(2, map.Count(m => m.Part == MapPart.Folder));
        var small = Assert.Single(map, m => m.Part == MapPart.SmallFolders);
        Assert.Equal(100, small.Folders);
        Assert.Equal(100, small.Size);
    }

    /// <summary>MAP-01: when no folder has enough room, all of them are one area, and none is lost.</summary>
    [Fact]
    public void MAP_01_when_all_are_too_small_they_are_one_area()
    {
        var one = Assert.Single(TrueMap(Folder(0, [.. Enumerable.Repeat(Mb, 5000)])));
        Assert.Equal(MapPart.SmallFolders, one.Part);
        Assert.Equal(5000, one.Folders);

        // A map smaller than the smallest area.
        var tiny = TrueMap(Folder(3, 9, 5), 20, 20);
        Assert.Equal(2, Assert.Single(tiny, m => m.Part == MapPart.SmallFolders).Folders);
        Assert.Equal(2, tiny.Count);
    }

    /// <summary>MAP-01: the rules hold for any folder and any shape of window.</summary>
    [Theory]
    [InlineData(800, 600)]
    [InlineData(1920, 1000)]
    [InlineData(300, 900)]
    [InlineData(1200, 30)]
    [InlineData(29, 700)]
    [InlineData(1000, 27)]
    [InlineData(28, 28)]
    [InlineData(333.3, 217.7)]
    [InlineData(0.5, 0.25)]
    public void MAP_01_every_map_is_true(double width, double height)
    {
        var random = new Random(2027);
        for (var round = 0; round < 60; round++)
        {
            var spread = random.Next(1, 13); // from nearly equal to very unequal sizes
            var sizes = Enumerable.Range(0, random.Next(1, 90)).Select(_ => (long)Math.Pow(10, random.NextDouble() * spread)).ToArray();
            var files = random.Next(3) switch { 0 => 0L, 1 => 1L, _ => (long)Math.Pow(10, random.NextDouble() * spread) };
            TrueMap(Folder(files, sizes), width, height);
        }
    }

    /// <summary>MAP-01: sizes that differ by only a little, and halving sizes, are the hard shapes for a map.</summary>
    [Fact]
    public void MAP_01_equal_and_halving_sizes_are_true_too()
    {
        foreach (var count in new[] { 1, 2, 3, 7, 50, 200, 500, 600, 650 })
        {
            TrueMap(Folder(0, [.. Enumerable.Repeat(Gb, count)]));
            TrueMap(Folder(Gb, [.. Enumerable.Range(0, count).Select(i => Gb + i)]));
        }
        TrueMap(Folder(1, [.. Enumerable.Range(0, 42).Select(i => 1L << i)]));
    }

    /// <summary>MAP-01: one giant and many tiny folders, in terabytes: the giant is shown and the tiny ones are still counted.</summary>
    [Fact]
    public void MAP_01_one_giant_and_many_tiny_folders()
    {
        var map = TrueMap(Folder(1, [16 * Tb, .. Enumerable.Repeat(1L, 5000)]));
        Assert.Equal(MapPart.Folder, map[0].Part);
        Assert.Equal(16 * Tb, map[0].Size);
        Assert.Equal(5000, Assert.Single(map, m => m.Part == MapPart.SmallFolders).Folders);

        // Giant files directly in the folder leave no room for its sub-folders.
        map = TrueMap(Folder(16 * Tb, 3, 2, 1));
        Assert.Equal(MapPart.OwnFiles, map[0].Part);
        Assert.Equal(3, Assert.Single(map, m => m.Part == MapPart.SmallFolders).Folders);
    }

    /// <summary>MAP-01: tens of thousands of sub-folders do not hold up the window (a generous limit for a slow test PC).</summary>
    [Fact]
    public void MAP_01_a_folder_with_very_many_sub_folders_is_quick()
    {
        var folder = Folder(Gb, [.. Enumerable.Range(1, 50_000).Select(i => 10 * Tb / i / i + i)]);
        var clock = Stopwatch.StartNew();
        var map = SpaceMap.Layout(folder, 1600, 900);
        clock.Stop();
        IsTrueMap(folder, 1600, 900, map);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), $"took {clock.Elapsed}");
    }

    /// <summary>MAP-01: the same folder gives the same map each time: nothing jumps when it is drawn again.</summary>
    [Fact]
    public void MAP_01_the_same_folder_gives_the_same_map()
    {
        long[] sizes = [.. Enumerable.Range(0, 80).Select(i => (i * 37L % 11 + 1) * Mb)];
        var folder = Folder(7 * Mb, sizes);
        var first = SpaceMap.Layout(folder, 800, 600);
        Assert.NotEmpty(first);
        Assert.True(first.SequenceEqual(SpaceMap.Layout(folder, 800, 600)));
        // The same content scanned again.
        Assert.Equal(first.Select(Place), SpaceMap.Layout(Folder(7 * Mb, sizes), 800, 600).Select(Place));

        static (MapPart, string?, long, double, double, double, double) Place(MapTile m) => (m.Part, m.Node?.Name, m.Size, m.X, m.Y, m.Width, m.Height);
    }

    /// <summary>MAP-01: no room gives no map, and no error.</summary>
    [Theory]
    [InlineData(0, 600)]
    [InlineData(800, 0)]
    [InlineData(-1, 600)]
    [InlineData(800, -5)]
    [InlineData(-800, -600)]
    [InlineData(double.NaN, 600)]
    [InlineData(800, double.NaN)]
    public void MAP_01_without_room_there_is_no_map(double width, double height) => Assert.Empty(SpaceMap.Layout(Folder(Gb, Gb, Mb), width, height));

    /// <summary>MAP-01: a folder that takes no space has no areas: empty, only empty sub-folders, or only online files.</summary>
    [Fact]
    public void MAP_01_a_folder_that_takes_no_space_has_no_areas()
    {
        Assert.Empty(SpaceMap.Layout(Folder(0), 800, 600));
        Assert.Empty(SpaceMap.Layout(Folder(0, 0, 0), 800, 600));
        var online = Folder(0);
        SetCloudOnly(online, 5 * Gb);
        Assert.Empty(SpaceMap.Layout(online, 800, 600));
    }

    // ---- MAP-02: opening ----

    /// <summary>MAP-02: a folder opens when files or sub-folders inside take space.</summary>
    [Fact]
    public void MAP_02_a_folder_with_something_inside_can_be_opened()
    {
        Assert.True(FolderTile(Folder(Gb)).CanOpen);
        Assert.True(FolderTile(Folder(0, Gb)).CanOpen);
        Assert.True(FolderTile(Folder(1, 1)).CanOpen);
    }

    /// <summary>MAP-02, NEV-06: a folder that was only partly read can still be opened.</summary>
    [Fact]
    public void MAP_02_a_folder_not_read_completely_can_be_opened()
    {
        var node = Named("Shared", Gb);
        SetIncomplete(node, true);
        Assert.True(FolderTile(node).CanOpen);
    }

    /// <summary>MAP-02: nothing inside takes space: opening would show an empty map.</summary>
    [Fact]
    public void MAP_02_a_folder_with_nothing_inside_cannot_be_opened()
    {
        Assert.False(FolderTile(Folder(0)).CanOpen);
        Assert.False(FolderTile(Folder(0, 0, 0)).CanOpen);
        var online = Folder(0);
        SetCloudOnly(online, 5 * Gb);
        Assert.False(FolderTile(online).CanOpen);
    }

    /// <summary>MAP-02: links are never followed, and the files and the small folders are no folder to open.</summary>
    [Fact]
    public void MAP_02_links_files_and_small_folders_cannot_be_opened()
    {
        var link = Named("Elsewhere", Gb);
        SetIsLink(link, true);
        Assert.False(FolderTile(link).CanOpen);
        Assert.False(new MapTile(MapPart.OwnFiles, null, 0, Gb, 0.5, 0, 0, 100, 100).CanOpen);
        Assert.False(new MapTile(MapPart.SmallFolders, null, 12, Gb, 0.5, 0, 0, 100, 100).CanOpen);
    }

    // ---- MAP-02: what a screen reader says ----

    /// <summary>MAP-02: name, size and share, in the form of the list row.</summary>
    [Theory]
    [InlineData(0.45, "45%")]
    [InlineData(0.4512, "45%")]
    [InlineData(0.4588, "46%")]
    [InlineData(0.07, "7%")]
    [InlineData(1.0, "100%")]
    public void MAP_02_a_folder_is_spoken_with_name_size_and_share(double share, string percent)
    {
        var size = 3_435_973_836L; // 3.2 GB
        Assert.Equal($"Videos, {SizeFormat.Bytes(size)}, {percent}", SpaceMap.Spoken(T, FolderTile(Named("Videos", size), share)));
    }

    /// <summary>MAP-02: the same words as in the list, on a PC with other number habits too ("45%", not "45 %").</summary>
    [Fact]
    public void MAP_02_the_share_is_spoken_the_same_on_every_pc()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal($"Videos, {SizeFormat.Bytes(3 * Gb)}, 45%", SpaceMap.Spoken(T, FolderTile(Named("Videos", 3 * Gb), 0.45)));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>MAP-02: the files directly in the folder have the same words as in the list.</summary>
    [Fact]
    public void MAP_02_the_own_files_are_spoken_as_in_the_list() =>
        Assert.Equal($"{T.OwnFiles}, {SizeFormat.Bytes(2 * Gb)}, 30%", SpaceMap.Spoken(T, new(MapPart.OwnFiles, null, 0, 2 * Gb, 0.3, 0, 0, 100, 100)));

    /// <summary>MAP-02: the area of the small folders says how many they are.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(12)]
    [InlineData(1234)]
    public void MAP_02_the_small_folders_are_spoken_with_their_number(int folders)
    {
        Assert.Equal($"{T.MapSmallFolders(folders)}, {SizeFormat.Bytes(40 * Mb)}, 2%",
            SpaceMap.Spoken(T, new(MapPart.SmallFolders, null, folders, 40 * Mb, 0.02, 0, 0, 100, 100)));
    }

    /// <summary>MAP-02, NEV-06: a folder not read completely says so: its number is not the whole truth.</summary>
    [Fact]
    public void MAP_02_a_folder_not_read_completely_says_so()
    {
        var node = Named("Shared", Gb);
        SetIncomplete(node, true);
        Assert.Equal($"Shared  ({T.NotComplete}), {SizeFormat.Bytes(Gb)}, 50%", SpaceMap.Spoken(T, FolderTile(node)));
    }

    /// <summary>MAP-02: a link says that it was not followed.</summary>
    [Fact]
    public void MAP_02_a_link_says_so()
    {
        var node = Named("Elsewhere", 0);
        SetIsLink(node, true);
        Assert.Equal($"Elsewhere  ({T.LinkNotFollowed}), {SizeFormat.Bytes(0)}, 0%", SpaceMap.Spoken(T, FolderTile(node, 0)));
    }
}

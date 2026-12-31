using System.Security.Principal;
using System.Text;
using Xunit;

namespace Cetox.Tests.Shared;

/// <summary>Proof that a file is in Windows' Recycle Bin (NEV-05), read here from the bin's own files, without Cetox's code: a
/// file that only left its folder may have been deleted for good.</summary>
public static class RealBin
{
    /// <summary>The contents of every item in this account's bin that came from <paramref name="original"/>.</summary>
    public static List<string> From(string original)
    {
        using var me = WindowsIdentity.GetCurrent();
        var folder = Path.Join(Path.GetPathRoot(original), "$Recycle.Bin", me.User!.Value);
        var found = new List<string>();
        foreach (var note in Directory.Exists(folder) ? Directory.GetFiles(folder, "$I*") : [])
        {
            var bytes = File.ReadAllBytes(note);
            if (bytes.Length < 30 || BitConverter.ToInt64(bytes, 0) != 2) continue; // Windows 10 and later
            var name = Encoding.Unicode.GetString(bytes, 28, (BitConverter.ToInt32(bytes, 24) - 1) * 2);
            if (name.Equals(original, StringComparison.OrdinalIgnoreCase)) found.Add(Path.Join(folder, "$R" + Path.GetFileName(note)[2..]));
        }
        return found;
    }

    /// <summary>Gone from its folder, and in the bin exactly once with the same content.</summary>
    public static void Holds(string original, byte[] content)
    {
        Assert.False(File.Exists(original), original + " is still in its folder");
        var item = Assert.Single(From(original));
        Assert.Equal(content.Length, new FileInfo(item).Length);
        Assert.True(content.AsSpan().SequenceEqual(File.ReadAllBytes(item)), "the bin holds another content for " + original);
    }
}

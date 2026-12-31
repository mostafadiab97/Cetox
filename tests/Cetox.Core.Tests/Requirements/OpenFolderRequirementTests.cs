using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>SPC-07: the button that opens a folder names it ("Open Videos"), shortened with "…" when the name is long.
/// Written from the requirement, before the code (D-079).</summary>
public sealed class OpenFolderRequirementTests
{
    private const int Longest = 45;

    private static string Said(string path) => Texts.English.OpenFolderNamed(path);

    /// <summary>SPC-07: only the folder's own name, whole, whatever is in it; a drive is named as it is.</summary>
    [Theory]
    [InlineData(@"C:\Users\x\Videos", "Open Videos")]
    [InlineData(@"D:\Videos", "Open Videos")]
    [InlineData(@"C:\Users\x\Holiday 2024, part 2", "Open Holiday 2024, part 2")]
    [InlineData(@"C:\Users\x\my_music", "Open my_music")]
    [InlineData(@"C:\Users\x\node.js v1.2", "Open node.js v1.2")]
    [InlineData(@"C:\Users\x\{0}", "Open {0}")]
    [InlineData(@"C:\Users\x\Фото", "Open Фото")]
    [InlineData(@"\\server\share\Videos", "Open Videos")]
    [InlineData(@"D:\", @"Open D:\")]
    [InlineData(@"C:\", @"Open C:\")]
    public void SPC_07_the_button_names_the_folder(string path, string expected) => Assert.Equal(expected, Said(path));

    /// <summary>SPC-07: a name of up to 30 characters is whole, also deep down in a long path.</summary>
    [Fact]
    public void SPC_07_a_normal_name_is_never_shortened()
    {
        var deep = @"C:\" + string.Join('\\', Enumerable.Repeat("a folder on the way", 20)) + @"\";
        for (var length = 1; length <= 30; length++)
        {
            var name = new string('n', length);
            Assert.Equal("Open " + name, Said(@"C:\" + name));
            Assert.Equal("Open " + name, Said(deep + name));
        }
    }

    /// <summary>SPC-07: at every length the text fits; it is the whole name, or the beginning of it with "…".</summary>
    [Fact]
    public void SPC_07_a_long_name_keeps_its_beginning_and_says_that_it_is_shortened()
    {
        for (var length = 31; length <= 255; length++) // 255: the longest name Windows allows
        {
            var name = string.Concat(Enumerable.Range(0, length).Select(i => (char)('a' + i % 26)));
            var said = Said(@"C:\Users\x\" + name);
            Assert.True(said.Length <= Longest, $"{length} characters: \"{said}\" is {said.Length} long");
            if (said == "Open " + name) continue;
            Assert.Contains("…", said, StringComparison.Ordinal);
            Assert.StartsWith("Open " + name[..10], said, StringComparison.Ordinal);
        }
    }

    /// <summary>SPC-07: a sign made of two characters (a picture) is not cut in half, wherever the cut falls.</summary>
    [Fact]
    public void SPC_07_shortening_leaves_no_half_sign()
    {
        for (var before = 0; before < 2; before++)
        {
            var said = Said(@"C:\" + new string('a', before) + string.Concat(Enumerable.Repeat("📁", 60)));
            Assert.True(said.Length <= Longest, said);
            Assert.Contains("…", said, StringComparison.Ordinal);
            for (var i = 0; i < said.Length; i++)
                if (char.IsHighSurrogate(said[i])) Assert.True(i + 1 < said.Length && char.IsLowSurrogate(said[++i]), "half a sign");
                else Assert.False(char.IsLowSurrogate(said[i]), "half a sign");
        }
    }
}

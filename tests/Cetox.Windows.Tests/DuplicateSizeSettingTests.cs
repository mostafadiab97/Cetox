using System.Globalization;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Windows.Tests;

/// <summary>DUP-10: the chosen size for duplicates is remembered. Written from the requirement, before the code (D-079).</summary>
public sealed class DuplicateSizeSettingTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("cetox-size-setting-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private int ChosenAfterRestart() => DuplicateSizes.Chosen(new SettingsStore(_folder).Load().DuplicatesFromMb);

    /// <summary>DUP-10: nothing chosen yet is 10 MB.</summary>
    [Fact]
    public void DUP_10_nothing_chosen_yet_is_10() => Assert.Equal(10, ChosenAfterRestart());

    /// <summary>DUP-10: each choice is there again after a restart, also when another setting is changed later.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(50)]
    public void DUP_10_the_choice_is_remembered(int mb)
    {
        Assert.True(new SettingsStore(_folder).Save(new AppSettings { DuplicatesFromMb = mb }));
        Assert.Equal(mb, ChosenAfterRestart());

        var store = new SettingsStore(_folder);
        var settings = store.Load();
        settings.HoldingDays = 14;
        Assert.True(store.Save(settings));
        Assert.Equal(mb, ChosenAfterRestart());
    }

    /// <summary>DUP-10: a damaged value is 10 MB again, never costs the user the other choices, and can be replaced.</summary>
    [Theory]
    [InlineData("null")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("7")]
    [InlineData("99999999999999")]
    [InlineData("3.5")]
    [InlineData("true")]
    [InlineData("\"nonsense\"")]
    [InlineData("\"\"")]
    [InlineData("[1]")]
    [InlineData("{\"mb\":1}")]
    public void DUP_10_a_damaged_value_is_10_again_and_the_other_settings_stay(string value)
    {
        var store = new SettingsStore(_folder);
        File.WriteAllText(store.FilePath, string.Create(CultureInfo.InvariantCulture, $"{{\"HoldingDays\":14,\"DuplicatesFromMb\":{value}}}"));
        var settings = store.Load();
        Assert.Equal(10, DuplicateSizes.Chosen(settings.DuplicatesFromMb));
        Assert.Equal(14, settings.HoldingDays);
        settings.DuplicatesFromMb = 50;
        Assert.True(store.Save(settings));
        Assert.Equal(50, ChosenAfterRestart());
        Assert.Equal(14, new SettingsStore(_folder).Load().HoldingDays);
    }
}

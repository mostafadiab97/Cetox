using System.Text.RegularExpressions;
using Cetox.Core.Cleanup;
using Xunit;

namespace Cetox.Core.Tests.Requirements;

/// <summary>LOK-12, LOK-13, HLD-11, NEV-06: the words and the order of the category tabs of Clean up, and which one is open
/// after a look. Written from the requirements, before the code (D-079, D-084).</summary>
public sealed class CleanupLayoutRequirementTests
{
    private static readonly TextSet T = Texts.English;

    private static readonly CleanupRisk[] InOrder = [CleanupRisk.Safe, CleanupRisk.CheckFirst, CleanupRisk.YourFiles, CleanupRisk.AdminOnly];

    private static CleanupItem Item(CleanupRisk risk, bool holds) =>
        new(CleanupCatalog.All.First(l => l.Risk == risk), holds ? 5L << 20 : 0, holds ? 3 : 0, []);

    /// <summary>LOK-13: four categories, each once, the safe one first.</summary>
    [Fact]
    public void LOK_13_the_four_categories_stand_in_a_fixed_order() => Assert.Equal(InOrder, CleanupTabs.Order);

    public static TheoryData<int> EveryMix()
    {
        var data = new TheoryData<int>();
        for (var mix = 0; mix < 16; mix++) data.Add(mix);
        return data;
    }

    /// <summary>LOK-13: whichever categories hold something (one bit each), the first of them is open after a look; when
    /// none does, Safe is. The order in which the places were measured does not matter.</summary>
    [Theory]
    [MemberData(nameof(EveryMix))]
    public void LOK_13_the_first_category_that_holds_something_is_open_after_a_look(int mix)
    {
        var items = InOrder.Select((risk, i) => Item(risk, (mix & (1 << i)) != 0)).ToList();
        var expected = mix == 0 ? CleanupRisk.Safe : InOrder[Enumerable.Range(0, 4).First(i => (mix & (1 << i)) != 0)];
        Assert.Equal(expected, CleanupTabs.OpenAfterLook(items));
        Assert.Equal(expected, CleanupTabs.OpenAfterLook(items.AsEnumerable().Reverse().ToList()));
    }

    /// <summary>LOK-13: a look that was stopped before the first place opens Safe.</summary>
    [Fact]
    public void LOK_13_a_look_without_any_place_opens_Safe() => Assert.Equal(CleanupRisk.Safe, CleanupTabs.OpenAfterLook([]));

    /// <summary>LOK-13: an empty place before a full one of the same category does not hide the full one.</summary>
    [Fact]
    public void LOK_13_one_full_place_is_enough_for_its_category()
    {
        var places = CleanupCatalog.All.Where(l => l.Risk == CleanupRisk.CheckFirst).Take(2).ToList();
        Assert.Equal(2, places.Count);
        Assert.Equal(CleanupRisk.CheckFirst, CleanupTabs.OpenAfterLook(
            [Item(CleanupRisk.Safe, false), new(places[0], 0, 0, []), new(places[1], 10, 1, []), Item(CleanupRisk.YourFiles, true)]));
    }

    /// <summary>LOK-13: a category with tick boxes says how many are ticked.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(12)]
    public void LOK_13_a_card_says_how_many_places_are_ticked(int ticked)
    {
        var said = T.CategoryTicked(ticked, canTick: true);
        Assert.Matches($@"(?<!\d){ticked}(?!\d)", said);
        Assert.Contains("ticked", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("look only", said, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>LOK-13: with tick boxes but no tick, the card says so and never calls itself "look only".</summary>
    [Fact]
    public void LOK_13_a_card_without_a_tick_says_none()
    {
        var said = T.CategoryTicked(0, canTick: true);
        Assert.Matches(new Regex(@"\b(0|no|none|nothing)\b", RegexOptions.IgnoreCase), said);
        Assert.DoesNotContain("look only", said, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>NEV-06: "0 ticked" would say that something could be ticked where nothing can.</summary>
    [Fact]
    public void NEV_06_a_category_without_tick_boxes_says_look_only()
    {
        var said = T.CategoryTicked(0, canTick: false);
        Assert.Contains("look only", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ticked", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("0", said, StringComparison.Ordinal);
    }

    /// <summary>LOK-13, LOK-02: a screen reader hears the category in words, its size and its ticks.</summary>
    [Theory]
    [InlineData(CleanupRisk.Safe, "safe")]
    [InlineData(CleanupRisk.CheckFirst, "check first")]
    [InlineData(CleanupRisk.YourFiles, "your")]
    [InlineData(CleanupRisk.AdminOnly, "admin")]
    public void LOK_13_a_tab_is_heard_with_its_category_size_and_ticks(CleanupRisk risk, string word)
    {
        var heard = T.CategoryName(risk, "1.6 GB", T.CategoryTicked(2, canTick: true));
        Assert.Contains(word, heard, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1.6 GB", heard, StringComparison.Ordinal);
        Assert.Contains(T.CategoryTicked(2, canTick: true), heard, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>LOK-13: with the same size and ticks, the four tabs still sound different.</summary>
    [Fact]
    public void LOK_13_no_two_tabs_sound_the_same() =>
        Assert.Equal(4, InOrder.Select(r => T.CategoryName(r, "0 B", "look only")).Distinct(StringComparer.OrdinalIgnoreCase).Count());

    /// <summary>HLD-11: the card shows the newest batch and says how many more there are.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(14)]
    public void HLD_11_the_card_says_how_many_more_batches_there_are(int more)
    {
        Assert.Matches($@"(?<!\d){more}(?!\d)", T.HeldMore(more));
        Assert.Contains("more", T.HeldMore(more), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>D-084: the page is called like its menu item.</summary>
    [Fact]
    public void The_page_is_called_Clean_up() => Assert.Equal("Clean up", T.CleanupHeading);
}

using TaskBoard.Shared.Cards;

namespace TaskBoard.Shared.Tests;

public class CardPlacementTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void A_Card_put_into_a_List_sorts_at_that_place_and_no_other_changes(int index)
    {
        string[] ranks = ["c", "i", "r"];

        var placement = CardPlacement.At(ranks, index);

        Assert.Empty(placement.Following);
        List<string> after = [.. ranks];
        after.Insert(index, placement.Rank);
        Assert.Equal(after.Order(StringComparer.Ordinal), after);
        Assert.Equal(4, after.Distinct().Count());
    }

    [Theory]
    [InlineData(new[] { "c", "i", "i", "r" }, 2)]
    [InlineData(new[] { "i", "i", "i" }, 1)]
    public void Between_Cards_of_equal_rank_those_behind_are_given_new_ranks(string[] ranks, int index)
    {
        var placement = CardPlacement.At(ranks, index);

        List<string> after = [.. ranks[..index], placement.Rank, .. placement.Following, .. ranks[(index + placement.Following.Count)..]];
        Assert.Equal(ranks.Length + 1, after.Count);
        Assert.Equal(after.Order(StringComparer.Ordinal), after);
        Assert.Single(after, placement.Rank);
        Assert.True(string.CompareOrdinal(after[index - 1], after[index]) < 0);
        Assert.True(string.CompareOrdinal(after[index], after[index + 1]) < 0);
    }

    // The Cards of the List are a, b, c; "-" is the bottom.
    [Theory]
    [InlineData('c', 'a', 'a', false)] // upwards: in front of the Card under the pointer
    [InlineData('a', 'b', 'c', true)] // downwards: behind it
    [InlineData('a', 'c', '-', true)]
    [InlineData('a', '-', '-', false)]
    [InlineData('z', 'b', 'b', false)] // from another List: in front
    [InlineData('z', '-', '-', false)]
    public void A_dragged_Card_lands_next_to_the_Card_under_the_pointer(char dragged, char over, char before, bool behind)
    {
        var landing = CardPlacement.Landing(['a', 'b', 'c'], dragged, over == '-' ? null : over);

        Assert.Equal(new Landing<char>(before == '-' ? null : before, behind), landing);
    }

    [Theory]
    [InlineData('a', 'a')]
    [InlineData('c', '-')]
    public void There_is_no_landing_where_the_Card_would_not_move(char dragged, char over) =>
        Assert.Null(CardPlacement.Landing(['a', 'b', 'c'], dragged, over == '-' ? null : over));
}

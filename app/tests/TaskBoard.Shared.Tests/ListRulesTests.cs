using TaskBoard.Shared.Lists;

namespace TaskBoard.Shared.Tests;

public class ListRulesTests
{
    // Four Lists with these ranks, in this order.
    private static readonly string[] Ranks = ["b", "d", "f", "h"];

    [Theory]
    [InlineData(2, ListDirection.Left, "b", "d")]
    [InlineData(1, ListDirection.Right, "f", "h")]
    [InlineData(1, ListDirection.Left, null, "b")]
    [InlineData(2, ListDirection.Right, "h", null)]
    public void A_moved_List_gets_a_rank_beyond_one_neighbour(int index, ListDirection direction, string? above, string? below)
    {
        var rank = ListOrder.RankAfterMove(Ranks, index, direction)!;

        if (above is not null) Assert.True(string.CompareOrdinal(above, rank) < 0, $"{rank} is not after {above}");
        if (below is not null) Assert.True(string.CompareOrdinal(rank, below) < 0, $"{rank} is not before {below}");
    }

    [Theory]
    [InlineData(0, ListDirection.Left)]
    [InlineData(3, ListDirection.Right)]
    public void A_List_at_the_end_it_is_moved_towards_stays(int index, ListDirection direction) =>
        Assert.Null(ListOrder.RankAfterMove(Ranks, index, direction));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void An_empty_name_is_refused(string? name) => Assert.NotNull(ListName.Error(name));

    [Fact]
    public void A_name_may_have_up_to_100_characters()
    {
        Assert.Null(ListName.Error(" " + new string('a', 100) + " "));
        Assert.NotNull(ListName.Error(new string('a', 101)));
    }
}

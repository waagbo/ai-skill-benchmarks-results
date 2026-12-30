using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class OrderingTests
{
    [Theory]
    [InlineData("c", 0, "c,a,b")]
    [InlineData("a", 2, "b,c,a")]
    [InlineData("a", 0, "a,b,c")]
    [InlineData("a", 99, "b,c,a")]
    [InlineData("b", -1, "b,a,c")]
    public void Moves_an_item_to_a_position(string item, int index, string expected) =>
        Assert.Equal(expected, string.Join(",", Ordering.Place(["a", "b", "c"], item, index)));

    [Fact]
    public void Places_an_item_that_comes_from_elsewhere() =>
        Assert.Equal(["a", "x", "b"], Ordering.Place(["a", "b"], "x", 1));

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void A_list_can_be_removed_only_without_cards(int activeCards, bool allowed) =>
        Assert.Equal(allowed, ListRules.CanRemove(activeCards));
}

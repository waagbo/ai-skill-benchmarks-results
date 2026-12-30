using TaskBoard.Rules.Lists;

namespace TaskBoard.UnitTests.Features.Lists;

public class ListOrderTests
{
    [Theory]
    [InlineData("b", MoveDirection.Left, "bac")]
    [InlineData("b", MoveDirection.Right, "acb")]
    [InlineData("a", MoveDirection.Left, "abc")]
    [InlineData("c", MoveDirection.Right, "abc")]
    public void Moving_swaps_a_list_with_its_neighbour_and_stops_at_the_ends(string moved, MoveDirection direction, string expected) =>
        Assert.Equal(expected, string.Concat(ListOrder.Move(["a", "b", "c"], moved, direction)));
}

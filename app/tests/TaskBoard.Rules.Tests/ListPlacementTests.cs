using TaskBoard.Shared.Rules;

namespace TaskBoard.Rules.Tests;

public sealed class ListPlacementTests
{
    [Theory]
    [InlineData(new int[0], 0)]
    [InlineData(new[] { 0, 1, 2 }, 3)]
    [InlineData(new[] { 7, 2 }, 8)] // Gaps and any order: only the highest counts.
    public void A_List_put_on_a_Board_goes_after_all_of_them(int[] taken, int position) =>
        Assert.Equal(position, ListPlacement.Last(taken));

    [Theory]
    [InlineData(0, ListDirection.Left, false)]
    [InlineData(0, ListDirection.Right, true)]
    [InlineData(1, ListDirection.Left, true)]
    [InlineData(1, ListDirection.Right, true)]
    [InlineData(2, ListDirection.Left, true)]
    [InlineData(2, ListDirection.Right, false)]
    public void A_List_cannot_move_past_either_end(int index, ListDirection direction, bool may) =>
        Assert.Equal(may, ListPlacement.CanMove(index, 3, direction));

    [Fact]
    public void The_only_List_cannot_move()
    {
        Assert.False(ListPlacement.CanMove(0, 1, ListDirection.Left));
        Assert.False(ListPlacement.CanMove(0, 1, ListDirection.Right));
    }

    [Theory]
    [InlineData(2, ListDirection.Left, "ACBD")]
    [InlineData(1, ListDirection.Right, "ACBD")]
    [InlineData(0, ListDirection.Left, "ABCD")]
    [InlineData(3, ListDirection.Right, "ABCD")]
    public void A_moved_List_changes_places_with_its_neighbour_on_that_side(
        int index, ListDirection direction, string order) =>
        Assert.Equal(order, string.Concat(ListPlacement.Move(["A", "B", "C", "D"], index, direction)));
}

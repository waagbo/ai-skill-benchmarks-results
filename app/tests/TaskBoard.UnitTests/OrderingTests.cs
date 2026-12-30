using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class OrderingTests
{
    [Theory]
    [InlineData(new int[0], 0)]
    [InlineData(new[] { 0, 1, 2 }, 3)]
    [InlineData(new[] { 4, 0 }, 5)] // archived cards leave gaps
    public void Something_new_goes_after_everything_else(int[] positions, int expected) =>
        Assert.Equal(expected, Ordering.NextPosition(positions));
}

public class ShiftTests
{
    [Theory]
    [InlineData(2, -1, new[] { 2, 1, 3 })]
    [InlineData(2, 1, new[] { 1, 3, 2 })]
    [InlineData(1, -1, new[] { 1, 2, 3 })] // already first
    [InlineData(3, 1, new[] { 1, 2, 3 })] // already last
    public void Moving_a_list_one_step_swaps_it_with_its_neighbour(int moved, int offset, int[] expected) =>
        Assert.Equal(expected, Ordering.Shift([1, 2, 3], moved, offset));
}

using TaskBoard.Rules;

namespace TaskBoard.UnitTests;

public class PositionsTests
{
    [Fact]
    public void The_first_position_is_zero() => Assert.Equal(0, Positions.After([]));

    [Fact]
    public void A_new_position_follows_the_highest_one() => Assert.Equal(8, Positions.After([3, 7, 0]));
}

using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class ListRulesTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    [Fact]
    public void Only_a_list_without_cards_can_be_removed()
    {
        Assert.True(ListRules.CanRemove(cardCount: 0));
        Assert.False(ListRules.CanRemove(cardCount: 1));
    }

    [Fact]
    public void A_list_moves_one_place_left_or_right()
    {
        Assert.Equal([B, A, C], ListRules.Shift([A, B, C], B, -1));
        Assert.Equal([A, C, B], ListRules.Shift([A, B, C], B, 1));
    }

    [Fact]
    public void The_outer_lists_stay_at_the_edge()
    {
        Assert.Equal([A, B], ListRules.Shift([A, B], A, -1));
        Assert.Equal([A, B], ListRules.Shift([A, B], B, 1));
    }
}

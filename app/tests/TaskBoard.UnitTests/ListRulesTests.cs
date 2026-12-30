using TaskBoard.Web.Domain;

namespace TaskBoard.UnitTests;

public sealed class ListRulesTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    [Fact]
    public void A_list_swaps_places_with_its_neighbour()
    {
        Assert.Equal([B, A, C], Ordering.Shift([A, B, C], B, -1));
        Assert.Equal([A, C, B], Ordering.Shift([A, B, C], B, 1));
    }

    [Fact]
    public void A_list_at_the_end_stays_there()
    {
        Assert.Equal([A, B, C], Ordering.Shift([A, B, C], A, -1));
        Assert.Equal([A, B, C], Ordering.Shift([A, B, C], C, 1));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Only_a_list_without_cards_can_be_removed(int cardsLeft, bool removable) =>
        Assert.Equal(removable, ListRemoval.Refusal(cardsLeft) is null);
}

using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class CardOrderTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid X = Guid.NewGuid();

    [Fact]
    public void A_card_dropped_on_a_card_below_takes_its_place()
    {
        Assert.Equal([B, C, A], CardOrder.Drop([A, B, C], A, C));
    }

    [Fact]
    public void A_card_dropped_on_a_card_above_takes_its_place()
    {
        Assert.Equal([C, A, B], CardOrder.Drop([A, B, C], C, A));
    }

    [Fact]
    public void A_card_from_another_list_takes_the_place_of_the_card_it_is_dropped_on()
    {
        Assert.Equal([A, X, B, C], CardOrder.Drop([A, B, C], X, B));
    }

    [Fact]
    public void A_card_dropped_below_the_last_card_goes_to_the_bottom()
    {
        Assert.Equal([B, C, A], CardOrder.Drop([A, B, C], A, null));
        Assert.Equal([A, X], CardOrder.Drop([A], X, null));
        Assert.Equal([X], CardOrder.Drop([], X, null));
    }
}

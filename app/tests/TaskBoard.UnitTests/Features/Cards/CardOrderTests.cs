using TaskBoard.Rules.Cards;

namespace TaskBoard.UnitTests.Features.Cards;

public class CardOrderTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), New = Guid.NewGuid();

    [Fact]
    public void A_card_goes_before_the_named_card_or_else_to_the_bottom()
    {
        Assert.Equal([A, New, B, C], CardOrder.Place([A, B, C], New, B));
        Assert.Equal([A, B, C, New], CardOrder.Place([A, B, C], New, null));
        // The named card has left the List since the Member saw it.
        Assert.Equal([A, B, New], CardOrder.Place([A, B], New, C));
    }

    [Fact]
    public void A_card_moves_within_its_list()
    {
        Assert.Equal([C, A, B], CardOrder.Place([A, B, C], C, A));
        Assert.Equal([B, C, A], CardOrder.Place([A, B, C], A, null));
        Assert.Equal([A, B, C], CardOrder.Place([A, B, C], B, B));
    }

    [Fact]
    public void A_card_can_go_directly_below_the_named_card()
    {
        Assert.Equal([A, B, New, C], CardOrder.Place([A, B, C], New, B, below: true));
        Assert.Equal([B, C, A], CardOrder.Place([A, B, C], A, C, below: true));
        Assert.Equal([A, B, New], CardOrder.Place([A, B], New, C, below: true));
        Assert.Equal([A, B, C], CardOrder.Place([A, B, C], B, B, below: true));
    }

    [Fact]
    public void A_dropped_card_takes_the_place_of_the_card_it_is_dropped_on()
    {
        // Dragged down: it ends up below the target. Dragged up, or from another List: above it.
        Assert.True(CardOrder.DropsBelow([A, B, C], A, B));
        Assert.True(CardOrder.DropsBelow([A, B, C], A, C));
        Assert.False(CardOrder.DropsBelow([A, B, C], C, A));
        Assert.False(CardOrder.DropsBelow([A, B, C], New, B));
    }
}

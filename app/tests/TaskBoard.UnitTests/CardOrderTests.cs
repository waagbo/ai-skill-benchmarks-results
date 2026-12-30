using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class CardOrderTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), New = Guid.NewGuid();

    [Fact]
    public void A_card_is_placed_before_its_anchor() => Assert.Equal([A, New, B, C], CardOrder.Insert([A, B, C], New, B));

    [Fact]
    public void Without_an_anchor_or_with_one_that_is_gone_it_goes_last()
    {
        Assert.Equal([A, B, New], CardOrder.Insert([A, B], New, null));
        Assert.Equal([A, B, New], CardOrder.Insert([A, B], New, C));
    }

    [Fact]
    public void Moving_within_a_list_does_not_duplicate_the_card() => Assert.Equal([C, A, B], CardOrder.Insert([A, B, C], C, A));

    [Theory]
    [InlineData(0, "B")]
    [InlineData(1, "C")]
    [InlineData(2, null)]
    public void A_drop_position_among_the_other_cards_gives_the_anchor(int newIndex, string? expected)
    {
        var anchor = CardOrder.AnchorAt([A, B, C], A, newIndex);

        Assert.Equal(expected switch { "B" => B, "C" => C, _ => (Guid?)null }, anchor);
    }
}

public sealed class DropTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), Other = Guid.NewGuid();

    [Fact]
    public void Dragging_down_within_a_list_goes_after_the_card_dropped_on()
    {
        Assert.Equal(C, CardOrder.AnchorForDrop([A, B, C], A, B));
        Assert.Null(CardOrder.AnchorForDrop([A, B, C], A, C));
    }

    [Fact]
    public void Dragging_up_or_from_another_list_goes_before_the_card_dropped_on()
    {
        Assert.Equal(A, CardOrder.AnchorForDrop([A, B, C], C, A));
        Assert.Equal(B, CardOrder.AnchorForDrop([A, B, C], Other, B));
    }

    [Fact]
    public void Dropping_on_the_end_of_a_list_goes_last() => Assert.Null(CardOrder.AnchorForDrop([A, B], Other, null));
}

public sealed class StepTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Stepping_the_middle_card_swaps_it_with_its_neighbour(int step)
    {
        Assert.True(CardOrder.TryStep([A, B, C], B, step, out var before));
        Assert.Equal(step < 0 ? [B, A, C] : [A, C, B], CardOrder.Insert([A, B, C], B, before));
    }

    [Fact]
    public void The_first_card_cannot_go_up_nor_the_last_down()
    {
        Assert.False(CardOrder.TryStep([A, B], A, -1, out _));
        Assert.False(CardOrder.TryStep([A, B], B, 1, out _));
    }
}

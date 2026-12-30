using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class OrderingTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid Elsewhere = Guid.NewGuid();

    [Theory]
    [InlineData(0, "b,a,c")]
    [InlineData(2, "a,c,b")]
    [InlineData(-5, "b,a,c")]
    [InlineData(99, "a,c,b")]
    public void MoveToIndex_places_the_item_and_stays_inside_the_list(int index, string expected)
    {
        var items = new List<string> { "a", "b", "c" };

        Ordering.MoveToIndex(items, "b", index);

        Assert.Equal(expected, string.Join(',', items));
    }

    [Fact]
    public void A_card_dropped_on_a_card_above_it_goes_before_that_card() =>
        Assert.Equal(A, Ordering.BeforeCardForDrop([A, B, C], draggedCardId: C, targetCardId: A));

    [Fact]
    public void A_card_dropped_on_a_card_below_it_goes_after_that_card() =>
        Assert.Equal(C, Ordering.BeforeCardForDrop([A, B, C], draggedCardId: A, targetCardId: B));

    [Fact]
    public void A_card_dropped_on_the_last_card_below_it_goes_to_the_end() =>
        Assert.Null(Ordering.BeforeCardForDrop([A, B, C], draggedCardId: A, targetCardId: C));

    [Fact]
    public void A_card_from_another_list_goes_before_the_card_it_is_dropped_on() =>
        Assert.Equal(B, Ordering.BeforeCardForDrop([A, B, C], draggedCardId: Elsewhere, targetCardId: B));
}

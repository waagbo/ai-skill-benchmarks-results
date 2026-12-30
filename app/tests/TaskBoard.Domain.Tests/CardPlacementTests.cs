namespace TaskBoard.Domain.Tests;

public class CardPlacementTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), X = Guid.NewGuid();

    [Fact]
    public void A_card_from_elsewhere_goes_before_the_named_card() =>
        Assert.Equal([A, X, B, C], CardPlacement.Place([A, B, C], X, before: B));

    [Fact]
    public void With_no_card_named_it_goes_to_the_end() =>
        Assert.Equal([A, B, C, X], CardPlacement.Place([A, B, C], X, before: null));

    [Fact]
    public void It_can_go_into_an_empty_list() =>
        Assert.Equal([X], CardPlacement.Place([], X, before: null));

    [Theory]
    [InlineData(2, 0, "CAB")] // up
    [InlineData(0, 2, "BAC")] // down
    public void A_card_already_in_the_list_is_moved_not_copied(int moved, int before, string expected)
    {
        Guid[] cards = [A, B, C];

        var placed = CardPlacement.Place(cards, cards[moved], cards[before]);

        Assert.Equal(expected.Select(name => cards[name - 'A']), placed);
    }

    [Fact]
    public void Before_itself_leaves_the_list_as_it_is() =>
        Assert.Equal([A, B, C], CardPlacement.Place([A, B, C], B, before: B));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void It_cannot_go_before_a_card_that_is_not_in_the_list(bool beforeItself) =>
        Assert.Null(CardPlacement.Place([A, B], X, before: beforeItself ? X : C));
}

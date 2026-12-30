namespace TaskBoard.Rules.Tests;

public class CardPlacementTests
{
    [Theory]
    [InlineData("A B C", "X", "B", "A X B C")] // from another list, before a card
    [InlineData("A B C", "X", null, "A B C X")] // none to place it before: the end
    [InlineData("", "X", null, "X")] // an empty list
    [InlineData("A B C", "C", "A", "C A B")] // up within the list
    [InlineData("A B C", "A", "C", "B A C")] // down within the list: just before C
    [InlineData("A B C", "A", null, "B C A")]
    [InlineData("A B C", "X", "gone", "A B C X")] // the other card has left the list: the end
    [InlineData("A B C", "B", "B", "A B C")] // before itself: it stays
    public void A_moved_card_lands(string list, string card, string? before, string expected) =>
        Assert.Equal(Split(expected), CardPlacement.Place(Split(list), card, before));

    // With a filter on, only some cards are seen: here A, B and C. The lowercase ones are hidden.
    [Theory]
    [InlineData("C", "B", "A h C B i")] // dropped on a visible card: just before it
    [InlineData("A", null, "h B i C A")] // dropped at the end: after the hidden cards too
    public void Hidden_cards_keep_their_order(string card, string? before, string expected) =>
        Assert.Equal(Split(expected), CardPlacement.Place(Split("A h B i C"), card, before));

    private static string[] Split(string cards) => cards.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}

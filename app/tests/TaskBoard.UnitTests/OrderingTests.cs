using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using Xunit;

namespace TaskBoard.UnitTests;

public sealed class OrderingTests
{
    private static readonly Guid Target = Guid.NewGuid();

    private static List<Card> Cards(params string[] titles) =>
        [.. titles.Select((title, i) => Make.Card(title, Target, i))];

    private static IEnumerable<string> InOrder(params IEnumerable<Card> cards) => cards.OrderBy(c => c.Position).Select(c => c.Title);

    [Theory]
    [InlineData("a", "x a b")]
    [InlineData("b", "a x b")]
    [InlineData(null, "a b x")]
    public void A_card_goes_in_front_of_another_or_at_the_end(string? before, string expected)
    {
        var others = Cards("a", "b");
        var card = Make.Card("x");

        Ordering.PlaceCard(card, others, Target, others.Find(c => c.Title == before)?.Id);

        Assert.Equal(expected.Split(' '), InOrder([.. others, card]));
        Assert.Equal(Target, card.ListId);

        // Only the card that was moved counts as moved, not those that made room for it.
        Assert.Equal(4, card.MoveCount);
        Assert.All(others, c => Assert.Equal(3, c.MoveCount));
    }

    [Fact]
    public void If_the_card_to_go_in_front_of_has_gone_the_card_goes_to_the_end()
    {
        var others = Cards("a", "b");
        var card = Make.Card("x");

        Ordering.PlaceCard(card, others, Target, Guid.NewGuid());

        Assert.Equal(["a", "b", "x"], InOrder([.. others, card]));
    }

    [Fact]
    public void Dropping_a_card_in_front_of_itself_changes_nothing()
    {
        var card = Make.Card("x", position: 3);
        var list = card.ListId;

        Ordering.PlaceCard(card, Cards("a"), Target, card.Id);

        Assert.Equal((list, 3, 3), (card.ListId, card.Position, card.MoveCount));
    }

    [Theory]
    [InlineData(0, "c a b")]
    [InlineData(1, "a c b")]
    [InlineData(99, "a b c")]
    [InlineData(-5, "c a b")]
    public void A_list_moves_to_the_wanted_place(int index, string expected)
    {
        var lists = new[] { "a", "b", "c" }.Select((name, i) => new BoardList { Name = name, Position = i }).ToList();

        Ordering.MoveList(lists, lists[2], index);

        Assert.Equal(expected.Split(' '), lists.OrderBy(l => l.Position).Select(l => l.Name));
    }

    [Fact]
    public void Something_new_comes_after_everything_else()
    {
        Assert.Equal(0, Ordering.After([]));
        Assert.Equal(8, Ordering.After([2, 7, 0]));
    }
}

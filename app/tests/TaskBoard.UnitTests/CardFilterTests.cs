using TaskBoard.Client.Services;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();

    private static CardSummaryDto Card(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, [.. labels], [], 0, 0);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_filter_lets_every_card_through(string? text) =>
        Assert.True(CardFilter.Matches(Card("Anything"), text, []));

    [Theory]
    [InlineData("pricing", true)]
    [InlineData("  PRICING ", true)]
    [InlineData("yearly", true)]
    [InlineData("blog", false)]
    public void Text_is_searched_in_title_and_description_without_case(string text, bool expected) =>
        Assert.Equal(expected, CardFilter.Matches(Card("Design the pricing page", "Yearly price first"), text, []));

    [Fact]
    public void A_card_needs_only_one_of_the_chosen_labels()
    {
        var card = Card("Audit", labels: [Design, Research]);

        Assert.True(CardFilter.Matches(card, null, [Research]));
        Assert.True(CardFilter.Matches(card, null, [Content, Design]));
        Assert.False(CardFilter.Matches(card, null, [Content]));
        Assert.False(CardFilter.Matches(Card("No labels"), null, [Content]));
    }

    [Fact]
    public void Text_and_label_must_both_match()
    {
        var card = Card("Audit", labels: [Design]);

        Assert.True(CardFilter.Matches(card, "aud", [Design]));
        Assert.False(CardFilter.Matches(card, "aud", [Content]));
        Assert.False(CardFilter.Matches(card, "blog", [Design]));
    }
}

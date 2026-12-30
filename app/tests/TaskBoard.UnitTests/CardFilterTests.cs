using TaskBoard.Client.Rules;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();

    private static CardDto Card(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, 0, labels, [], []);

    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("PRICING", true)]
    [InlineData("yearly", true)]
    [InlineData("blog", false)]
    public void Text_matches_title_and_description_ignoring_case(string text, bool matches) =>
        Assert.Equal(matches, CardFilter.Matches(Card("Pricing page", "Yearly price first"), text, []));

    [Fact]
    public void Several_labels_show_cards_having_any_of_them()
    {
        Assert.True(CardFilter.Matches(Card("a", labels: Design), "", [Design, Content]));
        Assert.False(CardFilter.Matches(Card("a"), "", [Design, Content]));
    }

    [Fact]
    public void Text_and_labels_must_both_match()
    {
        Assert.False(CardFilter.Matches(Card("alpha", labels: Design), "beta", [Design]));
        Assert.False(CardFilter.Matches(Card("alpha", labels: Content), "alpha", [Design]));
        Assert.True(CardFilter.Matches(Card("alpha", labels: Design), "alpha", [Design]));
    }
}

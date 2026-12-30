using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid(), Content = Guid.NewGuid(), Research = Guid.NewGuid();

    private static readonly CardDto Card = new(
        Guid.NewGuid(), Guid.NewGuid(), "Design the pricing page", "Show the Yearly price first.", null, 1, [Design, Content], [], []);

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("PRICING", true)]   // title, ignoring case
    [InlineData(" yearly ", true)]  // description, ignoring case and surrounding space
    [InlineData("monthly", false)]
    public void Text_matches_title_or_description(string text, bool expected) =>
        Assert.Equal(expected, new CardFilter(text, []).Matches(Card));

    [Fact]
    public void Any_one_of_the_selected_labels_is_enough()
    {
        Assert.True(new CardFilter("", [Research, Content]).Matches(Card));
        Assert.False(new CardFilter("", [Research]).Matches(Card));
    }

    [Theory]
    [InlineData("pricing", true, true)]
    [InlineData("pricing", false, false)]
    [InlineData("monthly", true, false)]
    public void Text_and_labels_must_both_match(string text, bool labelOnCard, bool expected) =>
        Assert.Equal(expected, new CardFilter(text, [labelOnCard ? Design : Research]).Matches(Card));

    [Theory]
    [InlineData("", false, false)]
    [InlineData("  ", false, false)]
    [InlineData("a", false, true)]
    [InlineData("", true, true)]
    public void A_filter_is_active_when_it_could_hide_something(string text, bool label, bool expected) =>
        Assert.Equal(expected, new CardFilter(text, label ? [Design] : []).IsActive);
}

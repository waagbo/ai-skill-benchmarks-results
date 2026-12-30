using TaskBoard.Rules.Filter;

namespace TaskBoard.UnitTests.Features.Filter;

public class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();

    private static bool Matches(CardFilter filter, params Guid[] labels) =>
        filter.Matches("Design the pricing page", "Compare the three plans.", labels);

    [Fact]
    public void An_empty_filter_matches_every_card() => Assert.True(Matches(CardFilter.None));

    [Theory]
    [InlineData("pricing")]
    [InlineData("PRICING Page")]
    [InlineData("three PLANS")]
    [InlineData("  pricing ")]
    public void Text_matches_the_title_or_the_description_ignoring_case(string text) =>
        Assert.True(Matches(CardFilter.None with { Text = text }));

    [Fact]
    public void Text_found_in_neither_does_not_match() => Assert.False(Matches(CardFilter.None with { Text = "invoice" }));

    [Fact]
    public void Text_does_not_match_across_the_title_and_the_description() =>
        Assert.False(Matches(CardFilter.None with { Text = "page Compare" }));

    [Fact]
    public void A_card_with_any_of_the_selected_labels_matches() =>
        Assert.True(Matches(CardFilter.None.Toggle(Design).Toggle(Content), Content, Research));

    [Fact]
    public void A_card_with_none_of_the_selected_labels_does_not_match()
    {
        Assert.False(Matches(CardFilter.None.Toggle(Design), Content));
        Assert.False(Matches(CardFilter.None.Toggle(Design)));
    }

    [Theory]
    [InlineData("pricing", true, true)]
    [InlineData("pricing", false, false)]
    [InlineData("invoice", true, false)]
    public void Text_and_labels_must_both_match(string text, bool carried, bool expected) =>
        Assert.Equal(expected, Matches(CardFilter.None.Toggle(Design) with { Text = text }, carried ? Design : Content));

    [Fact]
    public void Toggling_a_label_twice_takes_it_out_again() =>
        Assert.True(Matches(CardFilter.None.Toggle(Design).Toggle(Design), Content));
}

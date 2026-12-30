using TaskBoard.Shared.Cards;
using TaskBoard.Shared.Filtering;

namespace TaskBoard.Shared.Tests;

public class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();

    private static CardSummary Card(string title, string description = "", params Guid[] labels) =>
        new() { Id = Guid.NewGuid(), Title = title, Description = description, LabelIds = labels, Rank = "i" };

    [Theory]
    [InlineData("pricing")]
    [InlineData("PRICING PAGE")]
    [InlineData("  pricing ")]
    public void Text_matches_the_title_ignoring_case(string text) =>
        Assert.True(new CardFilter { Text = text }.Matches(Card("Design the Pricing page")));

    [Fact]
    public void Text_matches_the_description_ignoring_case() =>
        Assert.True(new CardFilter { Text = "redirect" }.Matches(Card("Old addresses", "Write the REDIRECT map")));

    [Theory]
    [InlineData("analytics")]
    [InlineData("map Write")] // not across the end of the title into the description
    public void A_Card_without_the_text_in_either_is_left_out(string text) =>
        Assert.False(new CardFilter { Text = text }.Matches(Card("The map", "Write it")));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Without_text_or_Labels_every_Card_matches(string text) =>
        Assert.True(new CardFilter { Text = text }.Matches(Card("Anything")));

    [Fact]
    public void With_several_Labels_selected_a_Card_with_any_of_them_matches()
    {
        var filter = new CardFilter().Toggle(Design).Toggle(Content);

        Assert.True(filter.Matches(Card("a", labels: Design)));
        Assert.True(filter.Matches(Card("b", labels: [Research, Content])));
        Assert.False(filter.Matches(Card("c", labels: Research)));
        Assert.False(filter.Matches(Card("d")));
    }

    [Fact]
    public void Text_and_Labels_must_both_match()
    {
        var filter = new CardFilter { Text = "page" }.Toggle(Design);

        Assert.True(filter.Matches(Card("Pricing page", labels: Design)));
        Assert.False(filter.Matches(Card("Pricing page", labels: Content)));
        Assert.False(filter.Matches(Card("Logo", labels: Design)));
    }

    [Fact]
    public void Toggling_a_Label_again_deselects_it()
    {
        var filter = new CardFilter().Toggle(Design).Toggle(Design);

        Assert.False(filter.Selects(Design));
        Assert.True(filter.Matches(Card("a", labels: Content)));
    }
}

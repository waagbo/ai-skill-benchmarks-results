namespace TaskBoard.Domain.Tests;

public class CardFilterTests
{
    [Theory]
    [InlineData("redirect", true)] // in the title
    [InlineData("REDIRECT", true)]
    [InlineData("old addresses", true)] // in the description
    [InlineData("ÜBER", true)] // beyond ASCII
    [InlineData("analytics", false)]
    public void Text_matches_title_or_description_ignoring_case(string text, bool matches) =>
        Assert.Equal(matches, new CardFilter(text, []).Matches("Write the Redirect map", "All Old addresses, über alles", []));

    private static readonly Guid Content = Guid.NewGuid(), Design = Guid.NewGuid(), Research = Guid.NewGuid();

    [Fact]
    public void A_card_with_any_of_the_selected_labels_matches()
    {
        var filter = new CardFilter("", [Content, Design]);

        Assert.True(filter.Matches("Title", "", [Design, Research]));
        Assert.False(filter.Matches("Title", "", [Research]));
        Assert.False(filter.Matches("Title", "", []));
    }

    [Theory]
    [InlineData("map", true, true)]
    [InlineData("map", false, false)] // the text alone is not enough
    [InlineData("blog", true, false)] // nor is the Label
    public void Text_and_labels_must_both_match(string text, bool hasLabel, bool matches) =>
        Assert.Equal(matches, new CardFilter(text, [Content]).Matches("Redirect map", "", hasLabel ? [Content] : [Design]));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void With_no_text_and_no_labels_everything_matches(string text)
    {
        var filter = new CardFilter(text, []);

        Assert.True(filter.Matches("Title", "", []));
        Assert.False(filter.IsActive);
    }

    [Fact]
    public void Spaces_around_the_text_are_ignored() =>
        Assert.True(new CardFilter(" map ", []).Matches("Redirect map", "", []));
}

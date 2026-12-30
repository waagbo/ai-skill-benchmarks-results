namespace TaskBoard.Rules.Tests;

public class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();

    private static readonly Guid Research = Guid.NewGuid();

    private static readonly Guid Content = Guid.NewGuid();

    private static CardFilter Filter(string text = "", params Guid[] labelIds) => new(text, new HashSet<Guid>(labelIds));

    [Theory]
    [InlineData("pricing")]
    [InlineData("PRICING PAGE")]
    [InlineData("three PLANS")]
    public void Text_matches_part_of_the_title_or_the_description_ignoring_case(string text) =>
        Assert.True(Filter(text).Matches("Design the pricing page", "Show the Three plans side by side.", []));

    [Fact]
    public void Text_found_in_neither_title_nor_description_does_not_match() =>
        Assert.False(Filter("blog").Matches("Design the pricing page", "Show the three plans side by side.", []));

    [Fact]
    public void Spaces_around_the_text_don_t_count()
    {
        Assert.True(Filter("  pricing ").Matches("Design the pricing page", "", []));
        Assert.True(Filter("   ").Matches("Write", "", []));
    }

    [Fact]
    public void Selected_Labels_match_a_Card_with_any_of_them()
    {
        var filter = Filter("", Design, Research);

        Assert.True(filter.Matches("Audit", "", [Research]));
        Assert.True(filter.Matches("Audit", "", [Content, Design]));
        Assert.False(filter.Matches("Audit", "", [Content]));
        Assert.False(filter.Matches("Audit", "", []));
    }

    [Fact]
    public void With_both_text_and_Labels_a_Card_must_match_both()
    {
        var filter = Filter("audit", Design);

        Assert.True(filter.Matches("Accessibility audit", "", [Design]));
        Assert.False(filter.Matches("Accessibility audit", "", [Research]));
        Assert.False(filter.Matches("Pricing page", "", [Design]));
    }

    [Fact]
    public void Nothing_asked_for_shows_every_Card()
    {
        Assert.True(CardFilter.None.Matches("Write the redirect map", "", []));
        Assert.True(CardFilter.None.Matches("Write the redirect map", "Old to new.", [Content]));
    }
}

using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid(), Content = Guid.NewGuid();

    private static readonly CardDto Card =
        new(Guid.NewGuid(), Guid.NewGuid(), "Pricing page", "Compare the PLANS", null, 0, [Design], [], []);

    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("pricing", true)]
    [InlineData("plans", true)]
    [InlineData("blog", false)]
    public void Text_matches_title_or_description_ignoring_case(string text, bool expected) =>
        Assert.Equal(expected, CardFilter.Matches(Card, text, []));

    [Fact]
    public void One_of_the_selected_labels_is_enough_and_text_must_match_too()
    {
        Assert.True(CardFilter.Matches(Card, "", [Content, Design]));
        Assert.False(CardFilter.Matches(Card, "", [Content]));
        Assert.False(CardFilter.Matches(Card, "blog", [Design]));
    }
}

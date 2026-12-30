using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class CardFilterTests
{
    private static readonly Guid Content = Guid.NewGuid();
    private static readonly Guid Design = Guid.NewGuid();

    private static bool Matches(string text, params Guid[] labels) =>
        CardFilter.Matches("Design the Pricing page", "Three plans side by side", [Design], text, labels);

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("pricing", true)]
    [InlineData("SIDE BY", true)]
    [InlineData(" plans ", true)]
    [InlineData("blog", false)]
    public void Text_matches_title_or_description_ignoring_case(string text, bool expected) =>
        Assert.Equal(expected, Matches(text));

    [Fact]
    public void One_of_the_selected_labels_is_enough() => Assert.True(Matches("", Content, Design));

    [Fact]
    public void A_card_without_any_selected_label_is_hidden() => Assert.False(Matches("", Content));

    [Fact]
    public void Text_and_labels_must_both_match()
    {
        Assert.False(Matches("blog", Design));
        Assert.False(Matches("pricing", Content));
        Assert.True(Matches("pricing", Design));
    }
}

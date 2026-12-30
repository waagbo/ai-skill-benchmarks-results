using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid(), Content = Guid.NewGuid(), Other = Guid.NewGuid();

    private static readonly CardSummary Card = new(
        Guid.NewGuid(), "Pricing Page", "Show the YEARLY price first", null, 1, [Design, Content], [], 0, 0);

    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("pricing", true)]
    [InlineData(" page ", true)]
    [InlineData("yearly", true)] // in the description
    [InlineData("monthly", false)]
    public void Text_matches_title_or_description_ignoring_case(string text, bool matches) =>
        Assert.Equal(matches, new CardFilter { Text = text }.Matches(Card));

    [Fact]
    public void Any_one_of_the_chosen_labels_is_enough()
    {
        var filter = new CardFilter();
        filter.Toggle(Other);
        Assert.False(filter.Matches(Card));

        filter.Toggle(Content);
        Assert.True(filter.Matches(Card));
        Assert.True(filter.IsSelected(Content));
    }

    [Fact]
    public void Text_and_labels_must_both_match()
    {
        var filter = new CardFilter { Text = "monthly" };
        filter.Toggle(Design);
        Assert.False(filter.Matches(Card));

        filter.Text = "price";
        Assert.True(filter.Matches(Card));
    }

    [Fact]
    public void Choosing_a_label_again_lets_go_of_it()
    {
        var filter = new CardFilter();
        filter.Toggle(Other);
        filter.Toggle(Other);

        Assert.True(filter.Matches(Card));
    }
}

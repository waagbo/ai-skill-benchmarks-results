using TaskBoard.Contracts;

namespace TaskBoard.UnitTests;

public sealed class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();

    private static readonly CardDto Card = new(
        Guid.NewGuid(), Guid.NewGuid(), "Design the Pricing page", "Yearly price first. Åpne tabellen.",
        DueDate: null, Version: 1, Checklist: [], LabelIds: [Design, Research], AssigneeIds: []);

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData(null, true)]
    [InlineData("pricing", true)]
    [InlineData("  PRICING  ", true)]
    [InlineData("yearly", true)]
    [InlineData("åPNE", true)]
    [InlineData("invoice", false)]
    public void Text_matches_the_title_or_the_description_ignoring_case(string? text, bool shown) =>
        Assert.Equal(shown, CardFilter.Matches(Card, text, []));

    [Fact]
    public void Several_selected_labels_show_cards_with_any_of_them()
    {
        Assert.True(CardFilter.Matches(Card, "", [Content, Research]));
        Assert.False(CardFilter.Matches(Card, "", [Content]));
    }

    [Fact]
    public void Text_and_labels_must_both_match()
    {
        Assert.True(CardFilter.Matches(Card, "pricing", [Design]));
        Assert.False(CardFilter.Matches(Card, "invoice", [Design]));
        Assert.False(CardFilter.Matches(Card, "pricing", [Content]));
    }

    // A card that was just added has a title and nothing else.
    [Theory]
    [InlineData("Invoice", null, false, false)]
    [InlineData("Invoice", "inv", false, false)]
    [InlineData("Invoice", "pricing", false, true)]
    [InlineData("Invoice", null, true, true)]
    public void The_user_is_told_when_the_filter_hides_a_card_just_added(
        string title, string? text, bool labelSelected, bool hidden) =>
        Assert.Equal(hidden, CardFilter.HidesNewCard(title, text, labelSelected ? [Design] : []));
}

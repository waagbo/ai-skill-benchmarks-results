using TaskBoard.Shared;

namespace TaskBoard.Tests;

public class RuleTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);
    private static readonly Guid Content = Guid.NewGuid();
    private static readonly Guid Design = Guid.NewGuid();

    private static CardDto Card(string title = "Design the pricing page", string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, 1, labels, [], []);

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(int days, bool overdue) =>
        Assert.Equal(overdue, Rules.IsOverdue(Today.AddDays(days), Today));

    [Fact]
    public void A_card_without_a_due_date_is_never_overdue() => Assert.False(Rules.IsOverdue(null, Today));

    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("PRICING", true)]
    [InlineData(" yearly ", true)]
    [InlineData("blog", false)]
    public void The_text_filter_looks_in_title_and_description_and_ignores_case(string text, bool shown) =>
        Assert.Equal(shown, Rules.Matches(Card(description: "Yearly price first"), text, []));

    [Fact]
    public void The_label_filter_shows_cards_with_any_chosen_label()
    {
        Assert.True(Rules.Matches(Card(labels: Design), "", [Content, Design]));
        Assert.False(Rules.Matches(Card(labels: Design), "", [Content]));
        Assert.False(Rules.Matches(Card(), "", [Content]));
    }

    [Fact]
    public void Text_and_label_filters_must_both_match() =>
        Assert.False(Rules.Matches(Card(labels: Design), "blog", [Design]));

    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("carol", "C")]
    [InlineData("Anna Maria de Vries", "AV")]
    [InlineData("", "?")]
    public void Initials_come_from_the_first_and_last_name(string name, string initials) =>
        Assert.Equal(initials, Rules.Initials(name));
}

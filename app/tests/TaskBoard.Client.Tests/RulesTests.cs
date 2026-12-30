using TaskBoard.Shared;

namespace TaskBoard.Client.Tests;

public class RulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    [Theory]
    [InlineData("2026-12-28", true)]
    [InlineData("2026-12-29", false)]
    [InlineData("2026-12-30", false)]
    [InlineData(null, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(string? due, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(due is null ? null : DateOnly.Parse(due), Today));

    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("Cher", "C")]
    [InlineData("Ana Maria de Souza", "AS")]
    public void Initials_come_from_the_first_and_last_name(string name, string initials) =>
        Assert.Equal(initials, Initials.Of(name));

    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();

    private static CardSummaryDto Card(string title, string description, params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, [.. labels], [], 0, 0, 0);

    [Theory]
    [InlineData("PRICING", true)]
    [InlineData("yearly", true)]
    [InlineData("  ", true)]
    [InlineData("roadmap", false)]
    public void The_text_filter_looks_in_title_and_description_ignoring_case(string text, bool shown) =>
        Assert.Equal(shown, CardFilter.Matches(Card("Design the pricing page", "The Yearly price first."), text, []));

    [Fact]
    public void With_several_labels_selected_a_card_with_any_of_them_is_shown()
    {
        Assert.True(CardFilter.Matches(Card("a", "", Design), "", [Design, Content]));
        Assert.False(CardFilter.Matches(Card("a", ""), "", [Design]));
    }

    [Fact]
    public void With_text_and_labels_a_card_must_match_both()
    {
        Assert.True(CardFilter.Matches(Card("Pricing", "", Design), "pric", [Design]));
        Assert.False(CardFilter.Matches(Card("Pricing", "", Content), "pric", [Design]));
        Assert.False(CardFilter.Matches(Card("Blog", "", Design), "pric", [Design]));
    }
}

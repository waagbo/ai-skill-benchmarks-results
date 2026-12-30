using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public sealed class CardRulesTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static CardDto Card(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, 0, 0, labels, []);

    [Theory]
    [InlineData(null, true)]
    [InlineData("   ", true)]
    [InlineData("pricing", true)]
    [InlineData("  PRICING  ", true)]
    [InlineData("yearly", true)]
    [InlineData("roadmap", false)]
    public void Text_matches_the_title_or_the_description(string? text, bool expected) =>
        Assert.Equal(expected, CardRules.Matches(Card("Design the pricing page", "Yearly price first"), text, []));

    [Fact]
    public void Text_ignores_case_in_letters_outside_english() =>
        Assert.True(CardRules.Matches(Card("Bestill Ørret"), "ørret", []));

    [Fact]
    public void A_card_needs_any_one_of_the_chosen_labels()
    {
        var card = Card("Audit", labels: Design);

        Assert.True(CardRules.Matches(card, null, [Design, Content]));
        Assert.False(CardRules.Matches(card, null, [Content]));
        Assert.False(CardRules.Matches(Card("No labels"), null, [Content]));
    }

    [Fact]
    public void Text_and_labels_must_both_match()
    {
        var card = Card("Audit", labels: Design);

        Assert.False(CardRules.Matches(card, "blog", [Design]));
        Assert.True(CardRules.Matches(card, "aud", [Design]));
    }

    [Theory]
    [InlineData("2026-12-27", true)]
    [InlineData("2026-12-28", false)]
    [InlineData("2026-12-29", false)]
    [InlineData(null, false)]
    public void Only_a_date_before_today_is_overdue(string? due, bool expected) =>
        Assert.Equal(expected, CardRules.IsOverdue(due is null ? null : DateOnly.Parse(due), Today));

    [Theory]
    [InlineData("2026-12-30", "30 Dec")]
    [InlineData("2027-01-11", "11 Jan")]
    [InlineData("2028-01-11", "11 Jan 2028")]
    [InlineData("2025-12-01", "1 Dec 2025")]
    public void A_due_date_shows_the_year_only_when_far_away(string due, string expected) =>
        Assert.Equal(expected, CardRules.FormatDueDate(DateOnly.Parse(due), Today));
}

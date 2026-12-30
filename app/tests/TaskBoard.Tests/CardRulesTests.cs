using TaskBoard.Shared;

namespace TaskBoard.Tests;

public sealed class CardRulesTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid(), X = Guid.NewGuid();

    [Theory]
    [InlineData(0, 'a')]
    [InlineData(1, 'b')]
    [InlineData(2, null)]
    public void Without_a_filter_the_index_names_the_card_to_insert_before(int newIndex, char? expected)
    {
        Guid? before = CardPlacement.BeforeCardId([A, B], [A, B], X, newIndex);

        Assert.Equal(expected switch { 'a' => A, 'b' => B, _ => null }, before);
    }

    [Fact]
    public void Within_a_list_the_moved_card_does_not_count_as_a_position()
    {
        Assert.Equal(C, CardPlacement.BeforeCardId([A, B, C], [A, B, C], A, 1));
        Assert.Null(CardPlacement.BeforeCardId([A, B, C], [A, B, C], A, 2));
    }

    [Fact]
    public void Dropped_after_the_last_visible_card_it_stays_ahead_of_hidden_ones()
    {
        // B and D are hidden by a filter.
        Assert.Equal(D, CardPlacement.BeforeCardId([A, B, C, D], [A, C], X, 2));
    }

    [Fact]
    public void Dropped_on_a_list_with_nothing_visible_it_goes_to_the_end()
    {
        Assert.Null(CardPlacement.BeforeCardId([A, B], [], X, 0));
    }

    [Theory]
    [InlineData("2026-12-27", true)]
    [InlineData("2026-12-28", false)]
    [InlineData("2026-12-29", false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(string due, bool overdue)
    {
        Assert.Equal(overdue, DueDates.IsOverdue(DateOnly.Parse(due), new DateOnly(2026, 12, 28)));
    }

    [Fact]
    public void A_card_without_a_due_date_is_never_overdue()
    {
        Assert.False(DueDates.IsOverdue(null, new DateOnly(2026, 12, 28)));
    }

    [Fact]
    public void The_year_is_shown_only_for_dates_far_away()
    {
        var today = new DateOnly(2026, 12, 28);

        Assert.Equal("11 Jan", DueDates.Format(new DateOnly(2027, 1, 11), today));
        Assert.Equal("11 Jan 2026", DueDates.Format(new DateOnly(2026, 1, 11), today));
    }

    [Theory]
    [InlineData("", "", true)]
    [InlineData("  PRICING ", "", true)]
    [InlineData("yearly", "", true)]
    [InlineData("blog", "", false)]
    [InlineData("", "a", true)]
    [InlineData("", "b", false)]
    [InlineData("", "ab", true)]
    [InlineData("blog", "a", false)]
    public void Filtering_needs_the_text_and_any_of_the_labels(string text, string labels, bool visible)
    {
        var card = new CardDto(X, "Design the pricing page", "Show the yearly price first", null, 0, [A], [], []);
        Guid[] chosen = labels.Select(l => l == 'a' ? A : B).ToArray();

        Assert.Equal(visible, CardFilter.Matches(card, text, chosen));
    }

    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("cher", "C")]
    [InlineData("Ada Byron Lovelace", "AL")]
    public void Initials_come_from_the_first_and_last_word(string name, string initials)
    {
        Assert.Equal(initials, Initials.Of(name));
    }
}

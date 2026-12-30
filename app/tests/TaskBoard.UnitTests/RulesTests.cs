using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class DueDateTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    [Theory]
    [InlineData("2026-12-28", true)]
    [InlineData("2026-12-29", false)]
    [InlineData("2026-12-30", false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(string due, bool overdue) =>
        Assert.Equal(overdue, DueDates.IsOverdue(DateOnly.Parse(due), Today));

    [Theory]
    [InlineData("2026-12-30", "30 Dec")]
    [InlineData("2026-01-05", "5 Jan")]
    [InlineData("2027-01-11", "11 Jan 2027")]
    [InlineData("2025-12-31", "31 Dec 2025")]
    public void A_date_shows_the_year_when_it_is_not_the_current_one(string date, string shown) =>
        Assert.Equal(shown, DueDates.Format(DateOnly.Parse(date), Today));
}

public class InitialsTests
{
    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("bob lind", "BL")]
    [InlineData("Carol Ann Dahl", "CD")]
    [InlineData("Cher", "C")]
    [InlineData("  ", "?")]
    [InlineData("😀 Smith", "😀S")]
    public void Initials_come_from_the_first_and_the_last_name(string name, string initials) =>
        Assert.Equal(initials, People.Initials(name));
}

public class CardFilterTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Content = Guid.NewGuid();

    private static CardDto Card(string title, string description, params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, [.. labels], [], [], 0);

    [Theory]
    [InlineData("PRICING", true)]
    [InlineData("yearly price", true)]
    [InlineData("  pricing ", true)]
    [InlineData("blog", false)]
    [InlineData("", true)]
    public void Text_matches_titles_and_descriptions_ignoring_case(string text, bool shown) =>
        Assert.Equal(shown, CardFilter.Matches(Card("Design the pricing page", "With the Yearly Price first."), text, []));

    [Fact]
    public void With_several_labels_cards_with_any_of_them_show()
    {
        Assert.True(CardFilter.Matches(Card("a", "", Design), "", [Design, Content]));
        Assert.True(CardFilter.Matches(Card("a", "", Content), "", [Design, Content]));
        Assert.False(CardFilter.Matches(Card("a", ""), "", [Design, Content]));
    }

    [Fact]
    public void With_text_and_labels_a_card_must_match_both()
    {
        Assert.True(CardFilter.Matches(Card("pricing", "", Design), "price".Replace("price", "pric"), [Design]));
        Assert.False(CardFilter.Matches(Card("pricing", "", Content), "pric", [Design]));
        Assert.False(CardFilter.Matches(Card("blog", "", Design), "pric", [Design]));
    }
}

public class DropTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid X = Guid.NewGuid();

    private static string Name(Guid? card) => card == A ? "A" : card == B ? "B" : card == C ? "C" : card == X ? "X" : "bottom";

    private static Guid? Card(string name) => name switch { "A" => A, "B" => B, "C" => C, "X" => X, _ => null };

    // The list holds A, B, C from top to bottom; X comes from another list.
    [Theory]
    [InlineData("A", "B", false, "C")] // Down: takes the place of the card it is dropped on.
    [InlineData("A", "C", false, "bottom")]
    [InlineData("C", "A", false, "A")] // Up: the same.
    [InlineData("C", "B", false, "B")]
    [InlineData("X", "B", false, "B")] // From another list: goes where that card is.
    [InlineData("X", "bottom", false, "bottom")]
    [InlineData("A", "bottom", false, "bottom")]
    [InlineData("A", "C", true, "C")] // With a filter on, always above the card it was dropped on.
    [InlineData("X", "C", true, "C")]
    public void A_dropped_card_lands_where_it_was_dropped(string dragged, string target, bool filtered, string before)
    {
        var move = Drop.Plan([A, B, C], Card(dragged)!.Value, Card(target), filtered);

        Assert.NotNull(move);
        Assert.Equal(before, Name(move.Before));
    }

    [Theory]
    [InlineData("A", "A", false)]
    [InlineData("C", "bottom", false)]
    [InlineData("A", "B", true)]
    public void A_drop_that_changes_nothing_is_not_a_move(string dragged, string target, bool filtered) =>
        Assert.Null(Drop.Plan([A, B, C], Card(dragged)!.Value, Card(target), filtered));
}

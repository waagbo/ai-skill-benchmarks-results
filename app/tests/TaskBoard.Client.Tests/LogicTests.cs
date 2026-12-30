using TaskBoard.Client.Logic;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Tests;

public class LogicTests
{
    private static readonly Guid Design = Guid.NewGuid();
    private static readonly Guid Research = Guid.NewGuid();

    private static CardSummaryDto Card(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), title, description, null, labels, [], 0, 0);

    private static BoardDto Board(params ListDto[] lists) => new(Guid.NewGuid(), "Board", BoardRole.Owner, [], [], lists);

    private static ListDto List(params CardSummaryDto[] cards) => new(Guid.NewGuid(), "List", cards);

    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("PRICING", true)]
    [InlineData("yearly", true)]
    [InlineData("blog", false)]
    public void Text_filter_looks_in_title_and_description_without_case(string text, bool visible)
    {
        var card = Card("Design the pricing page", "Show the yearly price first");
        Assert.Equal(visible, new CardFilter(text, new HashSet<Guid>()).Matches(card));
    }

    [Fact]
    public void Label_filter_shows_cards_with_any_chosen_label()
    {
        var filter = CardFilter.None.Toggle(Design).Toggle(Research);

        Assert.True(filter.Matches(Card("a", "", Design)));
        Assert.True(filter.Matches(Card("b", "", Research)));
        Assert.False(filter.Matches(Card("c")));
    }

    [Fact]
    public void Text_and_label_must_both_match()
    {
        var filter = new CardFilter("audit", new HashSet<Guid> { Design });

        Assert.True(filter.Matches(Card("Accessibility audit", "", Design)));
        Assert.False(filter.Matches(Card("Accessibility audit", "", Research)));
        Assert.False(filter.Matches(Card("Pricing", "", Design)));
    }

    [Fact]
    public void Toggling_a_label_twice_removes_it()
    {
        var filter = CardFilter.None.Toggle(Design);
        Assert.True(filter.IsActive);
        Assert.False(filter.Toggle(Design).IsActive);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(int days, bool overdue)
    {
        var today = new DateOnly(2026, 12, 29);
        Assert.Equal(overdue, DueDates.IsOverdue(today.AddDays(days), today));
        Assert.False(DueDates.IsOverdue(null, today));
    }

    [Theory]
    [InlineData("2027-01-11", "11 Jan")]
    [InlineData("2027-09-01", "1 Sep 2027")]
    [InlineData("2025-12-30", "30 Dec 2025")]
    public void Due_dates_name_the_year_only_when_far_away(string due, string shown) =>
        Assert.Equal(shown, DueDates.Format(DateOnly.Parse(due, null), new DateOnly(2026, 12, 29)));

    [Fact]
    public void A_card_dropped_on_a_card_takes_its_place()
    {
        CardSummaryDto a = Card("a"), b = Card("b"), c = Card("c");
        var list = List(a, b);
        var other = List(c);
        var board = Board(list, other);

        Assert.Equal(new MoveCardRequest(list.Id, b.Id), Moves.Drop(board, a.Id, list.Id, b.Id));
        Assert.Equal(new MoveCardRequest(list.Id, a.Id), Moves.Drop(board, b.Id, list.Id, a.Id));
        Assert.Equal(new MoveCardRequest(other.Id, c.Id), Moves.Drop(board, a.Id, other.Id, c.Id));
    }

    [Fact]
    public void A_card_dropped_on_a_list_goes_to_its_end()
    {
        CardSummaryDto a = Card("a"), b = Card("b");
        var list = List(a, b);
        var empty = List();
        var board = Board(list, empty);

        Assert.Equal(new MoveCardRequest(list.Id, null), Moves.Drop(board, a.Id, list.Id, null));
        Assert.Equal(new MoveCardRequest(empty.Id, null), Moves.Drop(board, a.Id, empty.Id, null));
    }

    [Fact]
    public void A_drop_that_changes_nothing_is_no_move()
    {
        CardSummaryDto a = Card("a"), b = Card("b");
        var list = List(a, b);
        var board = Board(list);

        Assert.Null(Moves.Drop(board, a.Id, list.Id, a.Id));
        Assert.Null(Moves.Drop(board, b.Id, list.Id, null));
        Assert.Null(Moves.Drop(board, a.Id, Guid.NewGuid(), null));
    }

    [Fact]
    public void One_step_skips_the_cards_a_filter_hides()
    {
        CardSummaryDto a = Card("a"), hidden = Card("hidden"), c = Card("c");
        var list = List(a, hidden, c);
        Guid[] shown = [a.Id, c.Id];

        Assert.Equal(new MoveCardRequest(list.Id, c.Id), Moves.Step(list, shown, a.Id, 1));
        Assert.Equal(new MoveCardRequest(list.Id, a.Id), Moves.Step(list, shown, c.Id, -1));
        Assert.Null(Moves.Step(list, shown, a.Id, -1));
        Assert.Null(Moves.Step(list, shown, c.Id, 1));
    }

    [Theory]
    [InlineData("/boards/42", "/boards/42")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://elsewhere.example", "/")]
    [InlineData("//elsewhere.example", "/")]
    [InlineData("/\\elsewhere.example", "/")]
    [InlineData("javascript:alert(1)", "/")]
    // Browsers drop tabs and line breaks from an address, which turns these into "//elsewhere".
    [InlineData("/\t/elsewhere.example", "/")]
    [InlineData("/\n/elsewhere.example", "/")]
    [InlineData("/\r/elsewhere.example", "/")]
    public void Sign_in_only_returns_to_a_path_on_this_site(string? returnUrl, string target) =>
        Assert.Equal(target, LocalPath.OrStart(returnUrl));
}

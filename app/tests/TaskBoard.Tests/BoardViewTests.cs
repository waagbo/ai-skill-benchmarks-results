using TaskBoard.Client.Services;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public class BoardViewTests
{
    private static readonly Guid Design = Guid.NewGuid();

    private static CardDto Card(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), 1, title, description, null, [.. labels], [], []);

    [Theory]
    [InlineData("pricing", true)]
    [InlineData("  PRICING ", true)]
    [InlineData("yearly", true)]
    [InlineData("blog", false)]
    [InlineData(null, true)]
    public void The_text_filter_looks_in_title_and_description(string? text, bool shown) =>
        Assert.Equal(shown, BoardView.Matches(Card("Design the pricing page", "Yearly price first"), text, new HashSet<Guid>()));

    [Fact]
    public void The_label_filter_shows_cards_with_any_chosen_label_that_also_match_the_text()
    {
        var card = Card("Audit", "", Design);

        Assert.True(BoardView.Matches(card, "", new HashSet<Guid> { Design, Guid.NewGuid() }));
        Assert.False(BoardView.Matches(card, "", new HashSet<Guid> { Guid.NewGuid() }));
        Assert.False(BoardView.Matches(card, "blog", new HashSet<Guid> { Design }));
    }

    [Fact]
    public void A_place_among_visible_cards_is_found_in_the_whole_list()
    {
        CardDto a = Card("a"), hidden = Card("hidden"), b = Card("b"), tail = Card("tail"), moved = Card("moved");
        List<CardDto> all = [a, hidden, b, tail];
        List<CardDto> visible = [a, b];

        Assert.Equal(a.Id, BoardView.CardToGoBefore(all, visible, moved.Id, 0));
        Assert.Equal(b.Id, BoardView.CardToGoBefore(all, visible, moved.Id, 1));
        Assert.Equal(tail.Id, BoardView.CardToGoBefore(all, visible, moved.Id, 2));
        Assert.Null(BoardView.CardToGoBefore([a], [a], moved.Id, 1));
        Assert.Null(BoardView.CardToGoBefore([hidden], [], moved.Id, 0));
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void A_card_is_overdue_from_the_day_after_its_due_date(int days, bool overdue)
    {
        var today = new DateOnly(2026, 12, 30);

        Assert.Equal(overdue, BoardView.IsOverdue(today.AddDays(days), today));
    }
}

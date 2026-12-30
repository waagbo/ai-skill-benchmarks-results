using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class RulesTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);
    private static readonly Guid Design = Guid.NewGuid(), Content = Guid.NewGuid();

    private static CardDto Card(string title, string description = "", params Guid[] labels) =>
        new(Guid.NewGuid(), Guid.NewGuid(), title, description, null, 1, [.. labels], [], []);

    [Fact]
    public void A_card_is_overdue_only_after_its_due_date()
    {
        Assert.True(Rules.IsOverdue(new DateOnly(2026, 6, 14), Today));
        Assert.False(Rules.IsOverdue(Today, Today));
        Assert.False(Rules.IsOverdue(new DateOnly(2026, 6, 16), Today));
        Assert.False(Rules.IsOverdue(null, Today));
    }

    [Fact]
    public void Checklist_progress_counts_done_items()
    {
        Assert.Equal((1, 3), Rules.Progress([new("a", true), new("b", false), new("c", false)]));
        Assert.Equal((0, 0), Rules.Progress([]));
    }

    [Theory]
    [InlineData("PRICING", true)]
    [InlineData("  yearly ", true)]
    [InlineData("blog", false)]
    [InlineData("", true)]
    [InlineData(null, true)]
    public void Text_filter_searches_title_and_description_ignoring_case(string? text, bool expected) =>
        Assert.Equal(expected, Rules.Matches(Card("Design the pricing page", "Yearly price first"), text, []));

    [Fact]
    public void Label_filter_keeps_cards_with_any_selected_label()
    {
        var card = Card("x", "", Content);
        Assert.True(Rules.Matches(card, null, [Design, Content]));
        Assert.False(Rules.Matches(card, null, [Design]));
    }

    [Fact]
    public void Text_and_label_filters_must_both_match()
    {
        var card = Card("Pricing", "", Design);
        Assert.False(Rules.Matches(card, "blog", [Design]));
        Assert.False(Rules.Matches(card, "pricing", [Content]));
        Assert.True(Rules.Matches(card, "pricing", [Design]));
    }

    [Theory]
    [InlineData("Alice Berg", "AB")]
    [InlineData("carol", "C")]
    [InlineData("Anna Maria de la Cruz", "AC")]
    [InlineData("  ", "?")]
    public void Initials_are_the_first_and_last_name(string name, string expected) =>
        Assert.Equal(expected, Rules.Initials(name));

    [Fact]
    public void Text_input_is_refused_when_empty_or_too_long()
    {
        Assert.Equal("Title is required.", Rules.CheckText("   ", "Title", 5));
        Assert.Equal("Title can be at most 5 characters.", Rules.CheckText("abcdef", "Title", 5));
        Assert.Null(Rules.CheckText(" abcde ", "Title", 5));
        Assert.Null(Rules.CheckText("", "Description", 5, required: false));
    }

    [Fact]
    public void Placing_an_item_puts_it_before_the_named_one_or_last()
    {
        Assert.Equal([1, 3, 2], Rules.Place<int>([1, 2, 3], 3, 2));
        Assert.Equal([2, 3, 1], Rules.Place<int>([1, 2, 3], 1, null));
        Assert.Equal([1, 2, 9], Rules.Place<int>([1, 2], 9, null));
        // The neighbour was moved away by someone else: the item goes last.
        Assert.Equal([1, 2, 9], Rules.Place<int>([1, 2], 9, 7));
        // Dropped on itself: nothing changes.
        Assert.Equal([1, 2, 3], Rules.Place<int>([1, 2, 3], 2, 2));
    }

    [Fact]
    public void A_dropped_card_takes_the_place_of_the_card_it_is_dropped_on()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid(), other = Guid.NewGuid();
        // Dragged down its own list: it goes after the target.
        Assert.Equal(c, Rules.DropBefore([a, b, c], a, b));
        Assert.Null(Rules.DropBefore([a, b, c], a, c));
        // Dragged up, or in from another list: it goes before the target.
        Assert.Equal(a, Rules.DropBefore([a, b, c], c, a));
        Assert.Equal(b, Rules.DropBefore([a, b, c], other, b));
    }
}

using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

/// <summary>Which cards of a board show while it is filtered by text and labels.</summary>
public class CardFilterTests
{
    [Theory]
    [InlineData("blog", true)]
    [InlineData("NEW cms", true)]
    [InlineData("redirects", true)]
    [InlineData("ÖVER", true)]
    [InlineData("pricing", false)]
    public void Text_matches_the_title_or_the_description_ignoring_case(string text, bool shows)
    {
        var card = Card("Move the Blog to the new CMS", "Set up Redirects för över 40 pages.");

        Assert.Equal(shows, new CardFilter(text, []).Matches(card));
    }

    [Theory]
    [InlineData("  blog ", true)]
    [InlineData("   ", true)]
    [InlineData("", true)]
    public void Space_around_the_text_does_not_count(string text, bool shows) =>
        Assert.Equal(shows, new CardFilter(text, []).Matches(Card("Move the blog")));

    [Fact]
    public void With_several_labels_selected_a_card_with_any_of_them_shows()
    {
        var (design, content, research) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var filter = CardFilter.None.Toggle(design).Toggle(content);

        Assert.True(filter.Matches(Card("A", labels: design)));
        Assert.True(filter.Matches(Card("B", labels: [research, content])));
        Assert.False(filter.Matches(Card("C", labels: research)));
        Assert.False(filter.Matches(Card("D")));
    }

    [Fact]
    public void A_label_pressed_again_is_not_selected_any_more()
    {
        var design = Guid.NewGuid();

        var filter = CardFilter.None.Toggle(design).Toggle(design);

        Assert.False(filter.IsActive);
        Assert.True(filter.Matches(Card("A")));
    }

    [Theory]
    [InlineData("blog", true, true)]
    [InlineData("blog", false, false)]
    [InlineData("pricing", true, false)]
    public void Text_and_labels_must_both_match(string text, bool hasTheLabel, bool shows)
    {
        var design = Guid.NewGuid();
        var card = hasTheLabel ? Card("Move the blog", labels: design) : Card("Move the blog");

        var filter = CardFilter.None.Toggle(design) with { Text = text };

        Assert.Equal(shows, filter.Matches(card));
    }

    [Fact]
    public void The_filtered_board_has_every_list_and_only_the_matching_cards_in_their_order()
    {
        var board = Board("aXbY", "cd", "Z");

        Assert.Equal("XY//Z", Shown(Capitals.Apply(board)));
        Assert.Equal("aXbY/cd/Z", Shown(CardFilter.None.Apply(board)));
    }

    [Fact]
    public void A_filter_with_text_alone_leaves_only_the_matching_cards()
    {
        var board = Board("aXbY", "cd", "Z");

        Assert.Equal("X//", Shown(new CardFilter("x", []).Apply(board)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void A_filter_of_space_alone_is_not_active(string text) => Assert.False(new CardFilter(text, []).IsActive);

    [Theory]
    // X shows first of its list, though a hidden card is above it among all cards.
    [InlineData('X', 0, null, true)]
    [InlineData('Y', 0, 'X', true)]
    [InlineData('Y', 0, null, false)]
    [InlineData('X', 0, 'Y', false)]
    [InlineData('X', 1, null, false)]
    public void A_card_put_back_where_it_shows_has_not_changed_its_place(char card, int list, char? above, bool keeps)
    {
        var board = Board("aXbY", "cd", "Z");

        Assert.Equal(keeps, Capitals.KeepsPlace(board, Id(card), board.Lists[list].Id, above is { } c ? Id(c) : null));
    }

    [Theory]
    [InlineData('X', "abYXcd")]
    [InlineData(null, "XabYcd")]
    public void A_card_dropped_in_a_filtered_list_lands_after_the_visible_card_above_it_or_first(
        char? above, string order)
    {
        // X comes from the other list. The list shows Y alone, and X is dropped below it or above it.
        var board = Board("abYcd", "X");
        var request = new MoveCardRequest(1, board.Lists[0].Id, above is null ? null : Id('Y'));

        var moved = BoardMove.Apply(board, Id('X'), request);

        Assert.Equal(order + "/", Shown(moved));
    }

    // Capital letters are titles that the filter lets through.
    private static readonly Guid Capital = Guid.NewGuid();
    private static readonly CardFilter Capitals = CardFilter.None.Toggle(Capital);

    private static Guid Id(char title) => new(title, 0, 0, new byte[8]);

    private static BoardDetails Board(params string[] lists) => new(
        Guid.NewGuid(), "A board", BoardRole.Member, [], [],
        [
            .. lists.Select((titles, place) => new ListSummary(Id((char)('0' + place)), $"List {place}",
            [
                .. titles.Select(title => Card(title.ToString(), labels: char.IsUpper(title) ? [Capital] : [])
                    with { Id = Id(title) }),
            ])),
        ]);

    private static string Shown(BoardDetails board) =>
        string.Join('/', board.Lists.Select(list => string.Concat(list.Cards.Select(card => card.Title))));

    private static CardSummary Card(string title, string description = "", params Guid[] labels) => new(
        Guid.NewGuid(), 1, title, description,
        [.. labels.Select(id => new LabelSummary(id, "A label", LabelColor.Blue))], null, null, []);
}

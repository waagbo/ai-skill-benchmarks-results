using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Tests;

/// <summary>The board that shows right after a drag, before the server has answered.</summary>
public class BoardMoveTests
{
    private static readonly Guid ToDo = Guid.NewGuid();
    private static readonly Guid Done = Guid.NewGuid();
    private static readonly Dictionary<char, Guid> Ids = "ABCXYZ".ToDictionary(title => title, _ => Guid.NewGuid());

    [Theory]
    [InlineData('A', "To do", 'C', "BCA/XY")]
    [InlineData('C', "To do", null, "CAB/XY")]
    [InlineData('B', "Done", 'X', "AC/XBY")]
    [InlineData('B', "Done", null, "AC/BXY")]
    public void The_card_shows_in_its_new_place_with_its_next_version(char card, string list, char? after, string shown)
    {
        var board = Board("ABC", "XY");

        var moved = BoardMove.Apply(board, Ids[card], Request(list, after));

        Assert.Equal(shown, Shown(moved));
        var versions = moved.Lists.SelectMany(l => l.Cards).ToDictionary(c => c.Title, c => c.Version);
        Assert.Equal(2, versions[card.ToString()]);
        Assert.All(versions.Where(v => v.Key != card.ToString()), v => Assert.Equal(1, v.Value));
    }

    [Fact]
    public void A_card_goes_into_an_empty_list() =>
        Assert.Equal("B/A", Shown(BoardMove.Apply(Board("AB", ""), Ids['A'], Request("Done", null))));

    [Theory]
    [InlineData('A', "To do", null)] // Where it is.
    [InlineData('B', "To do", 'A')] // Where it is.
    [InlineData('Z', "To do", null)] // No such card.
    [InlineData('A', "Gone", null)] // No such list.
    [InlineData('A', "Done", 'C')] // The card above is not in that list.
    [InlineData('A', "To do", 'A')]
    public void A_drop_that_moves_nothing_gives_the_same_board(char card, string list, char? after)
    {
        var board = Board("ABC", "XY");

        Assert.Same(board, BoardMove.Apply(board, Ids[card], Request(list, after)));
    }

    // A reload can bring the move before its answer is in: the move is then laid on a board that has it.
    [Fact]
    public void A_move_that_the_board_has_already_changes_nothing()
    {
        var request = Request("Done", 'X');
        var once = BoardMove.Apply(Board("ABC", "XY"), Ids['A'], request);

        Assert.Same(once, BoardMove.Apply(once, Ids['A'], request));
    }

    private static MoveCardRequest Request(string list, char? after) => new(
        1, list switch { "To do" => ToDo, "Done" => Done, _ => Guid.NewGuid() }, after is { } above ? Ids[above] : null);

    private static BoardDetails Board(string toDo, string done)
    {
        static ListSummary List(Guid id, string name, string titles) => new(
            id, name, [.. titles.Select(title => new CardSummary(Ids[title], 1, title.ToString(), "", [], null, null, []))]);

        return new(Guid.NewGuid(), "A board", BoardRole.Member, [], [], [List(ToDo, "To do", toDo), List(Done, "Done", done)]);
    }

    private static string Shown(BoardDetails board) =>
        string.Join('/', board.Lists.Select(list => string.Concat(list.Cards.Select(card => card.Title))));
}

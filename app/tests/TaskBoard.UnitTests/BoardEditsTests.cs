using TaskBoard.Shared;

namespace TaskBoard.UnitTests;

public class BoardEditsTests
{
    private static readonly CardDto First = Card("First"), Second = Card("Second"), Third = Card("Third");
    private static readonly Guid Todo = Guid.NewGuid(), Done = Guid.NewGuid();

    private static CardDto Card(string title) => new(Guid.NewGuid(), Guid.Empty, title, "", null, 3, [], [], []);

    private static BoardDto Board() => new(
        Guid.NewGuid(), "Board", true, [], [],
        [new(Todo, "To do", [First with { ListId = Todo }, Second with { ListId = Todo }]), new(Done, "Done", [Third with { ListId = Done }])]);

    private static string[] Titles(BoardDto board, int list) => board.Lists[list].Cards.Select(c => c.Title).ToArray();

    [Fact]
    public void A_move_is_shown_at_once_and_keeps_the_version_for_the_server_to_check()
    {
        var after = Board().Move(First.Id, new CardMove(Done, 1));

        Assert.Equal(["Second"], Titles(after, 0));
        Assert.Equal(["Third", "First"], Titles(after, 1));
        Assert.Equal((Done, 3), (after.Card(First.Id)!.ListId, after.Card(First.Id)!.Version));
    }

    [Fact]
    public void A_card_is_replaced_where_it_is_by_what_the_server_returns()
    {
        var after = Board().Replace(Second with { ListId = Todo, Version = 4 });

        Assert.Equal(["First", "Second"], Titles(after, 0));
        Assert.Equal(4, after.Card(Second.Id)!.Version);
    }

    [Fact]
    public void An_unknown_card_is_not_found() => Assert.Null(Board().Card(Guid.NewGuid()));
}

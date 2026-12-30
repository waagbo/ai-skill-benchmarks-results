using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class AssigneeTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static Guid Member(BoardDto board, string name) => board.Members.Single(m => m.DisplayName == name).UserId;

    [Fact]
    public async Task Members_can_be_assigned_and_unassigned()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");
        Guid[] both = [Member(board, "Bob Lind"), Member(board, "Alice Berg")];

        var assigned = await alice.SaveAsync(board, card, card.Unchanged() with { AssigneeIds = both });
        var after = (await alice.BoardAsync(board.Id)).Card(card.Title);
        var cleared = await alice.SaveAsync(board, after, after.Unchanged() with { AssigneeIds = [] });

        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        Assert.Equal(both, after.AssigneeIds);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty((await alice.BoardAsync(board.Id)).Card(card.Title).AssigneeIds);
    }

    [Theory]
    [InlineData(true)]  // a user who is not on the board
    [InlineData(false)] // nobody at all
    public async Task Only_board_members_can_be_assigned(bool existingUser)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");
        var carol = await app.QueryAsync(db => Task.FromResult(db.Users.Single(u => u.Email == "carol@example.test").Id));

        var response = await alice.SaveAsync(board, card,
            card.Unchanged() with { Title = "Changed", AssigneeIds = [existingUser ? carol : Guid.NewGuid()] });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(card.Title, (await alice.BoardAsync(board.Id)).Lists[0].Cards[0].Title);
    }
}

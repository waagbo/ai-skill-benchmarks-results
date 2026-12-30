using System.Net;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class AssigneeTests(PostgresServer postgres)
{
    private async Task<(BoardApp App, HttpClient Alice, BoardDetail Board, CardDetail Card)> StartAsync()
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        return (app, alice, board, await alice.CardAsync(board.Card("Design the pricing page").Id));
    }

    private static Guid Member(BoardDetail board, string name) => board.Members.Single(m => m.Name == name).UserId;

    [Fact]
    public async Task Members_are_assigned_in_the_order_they_were_added()
    {
        var (app, alice, board, card) = await StartAsync();
        await using var disposing = app;
        Guid[] wanted = [Member(board, "Bob Lind"), Member(board, "Alice Berg")];

        (await alice.SaveAsync(card.Id, card.Unchanged() with { AssigneeIds = wanted })).EnsureSuccessStatusCode();

        Assert.Equal(wanted, (await alice.CardAsync(card.Id)).AssigneeIds);
        Assert.Equal(wanted, (await alice.RelaunchAsync()).Card("Design the pricing page").AssigneeIds);
    }

    [Theory]
    [InlineData("not a member")]
    [InlineData("twice")]
    [InlineData("missing")]
    public async Task Only_board_members_can_be_assigned(string problem)
    {
        var (app, alice, board, card) = await StartAsync();
        await using var disposing = app;
        var carol = await (await app.SignedInAsync(Clients.Carol)).GetStringAsync("/api/auth/me", TestContext.Current.CancellationToken);
        var carolId = System.Text.Json.JsonDocument.Parse(carol).RootElement.GetProperty("id").GetGuid();
        Guid[] assignees = problem switch
        {
            "not a member" => [carolId],
            "twice" => [card.AssigneeIds[0], card.AssigneeIds[0]],
            _ => null!,
        };

        var response = await alice.SaveAsync(card.Id, card.Unchanged() with { AssigneeIds = assignees });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([Member(board, "Alice Berg")], (await alice.CardAsync(card.Id)).AssigneeIds);
    }
}

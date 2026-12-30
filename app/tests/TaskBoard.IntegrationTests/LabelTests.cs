using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class LabelTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<(BoardApp App, HttpClient Alice, BoardDetail Board)> StartAsync()
    {
        var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        return (app, alice, await alice.RelaunchAsync());
    }

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, Guid board, string name, LabelColor color) =>
        client.PostAsJsonAsync($"/api/boards/{board}/labels", new CreateLabelRequest(name, color), Ct);

    private static Task<HttpResponseMessage> RenameAsync(HttpClient client, LabelDto label, string name) =>
        client.PutAsJsonAsync($"/api/labels/{label.Id}", new RenameLabelRequest(name), Ct);

    private static LabelDto Label(BoardDetail board, string name) => board.Labels.Single(l => l.Name == name);

    [Fact]
    public async Task A_member_creates_and_renames_labels_without_touching_cards()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var bob = await app.SignedInAsync(Clients.Bob);

        (await CreateAsync(bob, board.Id, " Urgent ", LabelColor.Pink)).EnsureSuccessStatusCode();
        (await RenameAsync(bob, Label(board, "Content"), "Copy")).EnsureSuccessStatusCode();
        (await RenameAsync(bob, Label(board, "Design"), "DESIGN")).EnsureSuccessStatusCode();

        var after = await alice.RelaunchAsync();
        Assert.Equal(["Copy", "DESIGN", "Development", "Marketing", "Research", "Urgent"], after.Labels.Select(l => l.Name));
        Assert.Equal(LabelColor.Pink, Label(after, "Urgent").Color);
        Assert.All(after.Lists.SelectMany(l => l.Cards), c => Assert.Equal(1, c.Version));
    }

    [Fact]
    public async Task Names_are_unique_on_a_board_ignoring_case()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        var create = await CreateAsync(alice, board.Id, "content", LabelColor.Teal);
        var rename = await RenameAsync(alice, Label(board, "Design"), "Research");

        Assert.Equal(HttpStatusCode.Conflict, create.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, rename.StatusCode);
        Assert.Equal(5, (await alice.RelaunchAsync()).Labels.Length);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("123456789012345678901234567890123456789012345678901", 0)]
    [InlineData("Fine", 99)] // not one of the five colours
    public async Task Unusable_labels_are_refused(string name, int color)
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;

        var response = await CreateAsync(alice, board.Id, name, (LabelColor)color);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Saving_a_card_keeps_its_labels_in_the_order_they_were_added()
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var card = await alice.CardAsync(board.Card("Design the pricing page").Id);
        Guid[] wanted = [Label(board, "Research").Id, card.LabelIds[0], Label(board, "Content").Id];

        (await alice.SaveAsync(card.Id, card.Unchanged() with { LabelIds = wanted })).EnsureSuccessStatusCode();

        Assert.Equal(wanted, (await alice.CardAsync(card.Id)).LabelIds);
        Assert.Equal(wanted, (await alice.RelaunchAsync()).Card("Design the pricing page").LabelIds);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("twice")]
    [InlineData("missing")]
    public async Task A_card_takes_only_its_own_boards_labels(string problem)
    {
        var (app, alice, board) = await StartAsync();
        await using var disposing = app;
        var card = await alice.CardAsync(board.Card("Design the pricing page").Id);
        Guid[] labels = problem switch
        {
            "unknown" => [Guid.NewGuid()],
            "twice" => [card.LabelIds[0], card.LabelIds[0]],
            _ => null!,
        };

        var response = await alice.SaveAsync(card.Id, card.Unchanged() with { LabelIds = labels });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await alice.CardAsync(card.Id)).LabelIds);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_create_or_rename_labels()
    {
        var (app, _, board) = await StartAsync();
        await using var disposing = app;
        var carol = await app.SignedInAsync(Clients.Carol);

        Assert.Equal(HttpStatusCode.NotFound, (await CreateAsync(carol, board.Id, "Mine", LabelColor.Blue)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(carol, board.Labels[0], "Mine")).StatusCode);
    }
}

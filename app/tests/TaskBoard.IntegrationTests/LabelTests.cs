using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class LabelTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Client, BoardDto Board)> SignedInAsync(AppFactory app, string email = "bob@example.test")
    {
        var client = await app.SignInAsync(email);
        return (client, await client.SeededBoardAsync());
    }

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid boardId, string name, LabelColor color) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/labels", new CreateLabelRequest(name, color), Ct);

    private static Task<HttpResponseMessage> RenameAsync(HttpClient client, Guid boardId, Guid labelId, string name) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name), Ct);

    private static Guid Label(BoardDto board, string name) => board.Labels.Single(l => l.Name == name).Id;

    [Fact]
    public async Task Labels_are_put_on_a_card_on_save_in_the_order_chosen()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var card = board.Card("Design the pricing page");
        Guid[] chosen = [Label(board, "Research"), Label(board, "Design"), Label(board, "Content")];

        var response = await bob.SaveAsync(board, card, card.Unchanged() with { LabelIds = chosen });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = (await bob.BoardAsync(board.Id)).Card(card.Title);
        Assert.Equal(chosen, after.LabelIds);
        Assert.Equal(2, after.Version);
    }

    [Fact]
    public async Task A_member_adds_a_label_which_the_board_then_has()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var response = await AddAsync(bob, board.Id, "  Legal ", LabelColor.Pink);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var labels = (await bob.BoardAsync(board.Id)).Labels;
        Assert.Equal(("Legal", LabelColor.Pink), (labels[^1].Name, labels[^1].Color));
        Assert.Equal(6, labels.Length);
    }

    [Theory]
    [InlineData("design", LabelColor.Blue, HttpStatusCode.Conflict)]
    [InlineData(" DESIGN ", LabelColor.Blue, HttpStatusCode.Conflict)]
    [InlineData("   ", LabelColor.Blue, HttpStatusCode.BadRequest)]
    [InlineData("123456789012345678901234567890123456789012345678901", LabelColor.Blue, HttpStatusCode.BadRequest)]
    [InlineData("Legal", (LabelColor)99, HttpStatusCode.BadRequest)]
    public async Task A_label_needs_a_free_name_and_one_of_the_five_colours(string name, LabelColor color, HttpStatusCode expected)
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var response = await AddAsync(bob, board.Id, name, color);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(5, (await bob.BoardAsync(board.Id)).Labels.Length);
    }

    [Fact]
    public async Task Renaming_applies_to_the_board_at_once_and_is_not_a_change_to_any_card()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var card = board.Card("Design the pricing page");

        var response = await RenameAsync(bob, board.Id, Label(board, "Design"), "Visual design");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = await bob.BoardAsync(board.Id);
        Assert.Equal(["Content", "Visual design", "Development", "Marketing", "Research"], after.Labels.Select(l => l.Name));
        Assert.Equal(1, after.Card(card.Title).Version);
        var save = await bob.SaveAsync(board, card, card.Unchanged() with { Title = "Saved after the rename" });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
    }

    [Theory]
    [InlineData("DESIGN", HttpStatusCode.OK)] // only the case of its own name
    [InlineData("content", HttpStatusCode.Conflict)] // someone else's name
    [InlineData("", HttpStatusCode.BadRequest)]
    public async Task A_label_can_only_be_renamed_to_a_free_name(string name, HttpStatusCode expected)
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var response = await RenameAsync(bob, board.Id, Label(board, "Design"), name);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Labels_belong_to_one_board()
    {
        await using var app = NewApp();
        var (alice, board) = await SignedInAsync(app, "alice@example.test");
        var other = await (await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Other"), Ct))
            .Content.ReadFromJsonAsync<BoardSummary>(Ct);
        var foreign = Label(await alice.BoardAsync(other!.Id), "Design");
        var card = board.Card("Design the pricing page");

        var onCard = await alice.SaveAsync(board, card, card.Unchanged() with { LabelIds = [foreign] });
        var renamed = await RenameAsync(alice, board.Id, foreign, "Taken over");
        var sameName = await AddAsync(alice, other.Id, "Legal", LabelColor.Teal);

        Assert.Equal(HttpStatusCode.BadRequest, onCard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, renamed.StatusCode);
        Assert.Equal(HttpStatusCode.Created, sameName.StatusCode);
        Assert.Equal(card.LabelIds, (await alice.BoardAsync(board.Id)).Card(card.Title).LabelIds);
    }

    [Fact]
    public async Task Outsiders_can_neither_add_nor_rename_labels()
    {
        await using var app = NewApp();
        var (_, board) = await SignedInAsync(app, "alice@example.test");
        var carol = await app.SignInAsync("carol@example.test");

        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync(carol, board.Id, "Mine", LabelColor.Teal)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await RenameAsync(carol, board.Id, Label(board, "Design"), "Mine")).StatusCode);
    }
}

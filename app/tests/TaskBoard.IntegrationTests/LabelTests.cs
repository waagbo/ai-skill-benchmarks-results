using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class LabelTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_label_can_be_added_and_renamed_and_names_are_unique_ignoring_case()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var board = await app.CreateBoardAsync(client);

        var added = await client.PostAsJsonAsync(
            $"/api/boards/{board.Id}/labels", new AddLabelRequest(" Legal ", LabelColor.Teal), Ct);
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var legal = (await added.Content.ReadFromJsonAsync<LabelDto>(Ct))!;
        Assert.Equal(("Legal", LabelColor.Teal), (legal.Name, legal.Color));

        var duplicate = await client.PostAsJsonAsync(
            $"/api/boards/{board.Id}/labels", new AddLabelRequest("LEGAL", LabelColor.Pink), Ct);
        var clash = await client.PutAsJsonAsync($"/api/labels/{legal.Id}", new RenameLabelRequest("design"), Ct);
        var renamed = await client.PutAsJsonAsync($"/api/labels/{legal.Id}", new RenameLabelRequest("Law"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
        Assert.Contains("Law", (await BoardAsync(client, board.Id)).Labels.Select(l => l.Name));
    }

    [Fact]
    public async Task There_are_no_custom_colours()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var board = await app.CreateBoardAsync(client);

        var response = await client.PostAsync($"/api/boards/{board.Id}/labels",
            new StringContent("""{"name":"Odd","color":99}""", System.Text.Encoding.UTF8, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Labels_and_members_are_saved_with_the_card()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var card = await app.AddCardAsync(client, lists[0], "Card");
        var detail = await BoardAsync(client, board);
        var labels = detail.Labels.ToDictionary(l => l.Name, l => l.Id);
        var me = detail.Members.Single().UserId;

        var response = await SaveAsync(client, card with { LabelIds = [labels["Research"], labels["Content"]], AssigneeIds = [me] });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = (await BoardAsync(client, board)).Lists[0].Cards[0];
        Assert.Equal([labels["Research"], labels["Content"]], after.LabelIds);
        Assert.Equal([me], after.AssigneeIds);
        Assert.Equal(card.Version + 1, after.Version);
    }

    [Fact]
    public async Task Only_members_can_be_assigned_and_only_the_boards_labels_used()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        using var alice = await app.SignInAsync("alice@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(bob, "Todo");
        var card = await app.AddCardAsync(bob, lists[0], "Card");
        var (other, _) = await app.CreateBoardWithListsAsync(alice);
        var alicesBoard = await BoardAsync(alice, other);
        var aliceId = alicesBoard.Members.Single().UserId;

        var stranger = await SaveAsync(bob, card with { AssigneeIds = [aliceId] });
        var foreign = await SaveAsync(bob, card with { LabelIds = [alicesBoard.Labels[0].Id] });

        Assert.Equal(HttpStatusCode.BadRequest, stranger.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);
        var after = (await BoardAsync(bob, board)).Lists[0].Cards[0];
        Assert.Empty(after.AssigneeIds);
        Assert.Empty(after.LabelIds);
    }

    [Fact]
    public async Task Someone_who_is_not_on_the_board_cannot_touch_its_labels()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        using var carol = await app.SignInAsync("carol@example.test");
        var board = await app.CreateBoardAsync(bob);
        var label = (await BoardAsync(bob, board.Id)).Labels[0];

        var add = await carol.PostAsJsonAsync(
            $"/api/boards/{board.Id}/labels", new AddLabelRequest("Mine", LabelColor.Blue), Ct);
        var rename = await carol.PutAsJsonAsync($"/api/labels/{label.Id}", new RenameLabelRequest("Mine"), Ct);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
    }

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client, CardDto card) =>
        client.PutAsJsonAsync($"/api/cards/{card.Id}", UpdateCardRequest.From(card), Ct);

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!;
}

using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class ListTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_list_goes_last_and_can_be_renamed_and_moved()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var board = await app.CreateBoardAsync(client);
        var one = await AddListAsync(client, board.Id, "One");
        var two = await AddListAsync(client, board.Id, "Two");
        var three = await AddListAsync(client, board.Id, "Three");
        Assert.Equal(["One", "Two", "Three"], await ListNamesAsync(client, board.Id));

        var rename = await client.PutAsJsonAsync($"/api/lists/{one}", new ListNameRequest(" First "), Ct);
        Assert.Equal(HttpStatusCode.NoContent, rename.StatusCode);
        await client.PostAsJsonAsync($"/api/lists/{three}/move", new MoveListRequest(-1), Ct);
        Assert.Equal(["First", "Three", "Two"], await ListNamesAsync(client, board.Id));

        await client.PostAsJsonAsync($"/api/lists/{one}/move", new MoveListRequest(1), Ct);
        await client.PostAsJsonAsync($"/api/lists/{two}/move", new MoveListRequest(1), Ct);
        Assert.Equal(["Three", "First", "Two"], await ListNamesAsync(client, board.Id));
    }

    [Theory]
    [InlineData(0, HttpStatusCode.BadRequest)]
    [InlineData(100, HttpStatusCode.Created)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task A_list_name_has_1_to_100_characters(int length, HttpStatusCode expected)
    {
        using var client = await app.SignInAsync("bob@example.test");
        var board = await app.CreateBoardAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists", new ListNameRequest(new string('a', length)), Ct);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task A_list_with_a_card_cannot_be_removed_but_one_with_only_archived_cards_can()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var board = await app.CreateBoardAsync(client);
        var listId = await AddListAsync(client, board.Id, "Busy");
        await AddListAsync(client, board.Id, "Other");
        await using var db = await app.CreateDbContextAsync();
        var card = new Card { ListId = listId, Title = "Still here" };
        db.Cards.Add(card);
        await db.SaveChangesAsync(Ct);

        var refused = await client.DeleteAsync($"/api/lists/{listId}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(["Busy", "Other"], await ListNamesAsync(client, board.Id));

        card.ArchivedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(Ct);
        var removed = await client.DeleteAsync($"/api/lists/{listId}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(["Other"], await ListNamesAsync(client, board.Id));
        // Nothing is deleted permanently.
        var row = await db.Lists.AsNoTracking().SingleAsync(l => l.Id == listId, Ct);
        Assert.NotNull(row.RemovedAt);
    }

    [Fact]
    public async Task Someone_who_is_not_on_the_board_cannot_touch_its_lists()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        using var carol = await app.SignInAsync("carol@example.test");
        var board = await app.CreateBoardAsync(bob);
        var listId = await AddListAsync(bob, board.Id, "Private");

        HttpResponseMessage[] responses =
        [
            await carol.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Mine"), Ct),
            await carol.PutAsJsonAsync($"/api/lists/{listId}", new ListNameRequest("Mine"), Ct),
            await carol.PostAsJsonAsync($"/api/lists/{listId}/move", new MoveListRequest(1), Ct),
            await carol.DeleteAsync($"/api/lists/{listId}", Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(["Private"], await ListNamesAsync(bob, board.Id));
    }

    private static async Task<Guid> AddListAsync(HttpClient client, Guid boardId, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new ListNameRequest(name), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ListDto>(Ct))!.Id;
    }

    private static async Task<IEnumerable<string>> ListNamesAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!.Lists.Select(l => l.Name);
}

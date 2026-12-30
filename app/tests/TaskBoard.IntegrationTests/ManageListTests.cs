using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class ManageListTests(AppFixture app)
{
    [Fact]
    public async Task Lists_can_be_renamed_and_moved()
    {
        var (client, board) = await ArrangeAsync("Reorder");
        var (a, c) = (board.Lists[0].Id, board.Lists[2].Id);
        var url = $"/api/boards/{board.Id}/lists";

        (await client.PutAsJsonAsync($"{url}/{a}", new NameRequest(" A2 "))).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"{url}/{a}/position", new ShiftListRequest(1))).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"{url}/{c}/position", new ShiftListRequest(-1))).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"{url}/{a}/position", new ShiftListRequest(1))).EnsureSuccessStatusCode();

        Assert.Equal(["b", "c", "A2"], (await client.BoardAsync(board.Id)).Lists.Select(l => l.Name));
    }

    [Fact]
    public async Task A_list_with_cards_cannot_be_removed()
    {
        var (client, board) = await ArrangeAsync("Keep");
        var list = board.Lists[0].Id;
        await client.AddCardAsync(board.Id, list, "card");

        var response = await client.DeleteAsync($"/api/boards/{board.Id}/lists/{list}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(3, (await client.BoardAsync(board.Id)).Lists.Count);
    }

    [Fact]
    public async Task An_empty_list_is_removed_but_kept_in_the_database()
    {
        var (client, board) = await ArrangeAsync("Remove");
        var list = board.Lists[0].Id;
        var card = await client.AddCardAsync(board.Id, list, "archived");
        (await client.ArchiveAsync(board.Id, card)).EnsureSuccessStatusCode();

        (await client.DeleteAsync($"/api/boards/{board.Id}/lists/{list}")).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"/api/boards/{board.Id}/lists/{board.Lists[2].Id}/position", new ShiftListRequest(-1)))
            .EnsureSuccessStatusCode();

        Assert.Equal(["c", "b"], (await client.BoardAsync(board.Id)).Lists.Select(l => l.Name));
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.NotNull((await db.Lists.SingleAsync(l => l.Id == list)).RemovedAt);
    }

    [Fact]
    public async Task A_list_of_another_board_is_not_reachable()
    {
        var (client, board) = await ArrangeAsync("Mine");
        var (_, other) = await ArrangeAsync("Other one");
        var url = $"/api/boards/{board.Id}/lists/{other.Lists[0].Id}";

        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(url, new NameRequest("x"))).StatusCode);
    }

    private async Task<(HttpClient, BoardDto)> ArrangeAsync(string name)
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync(name);
        foreach (var list in new[] { "a", "b", "c" })
            await client.AddListAsync(board.Id, list);
        return (client, await client.BoardAsync(board.Id));
    }
}

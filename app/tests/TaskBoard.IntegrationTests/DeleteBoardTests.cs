using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class DeleteBoardTests(AppFixture app)
{
    [Fact]
    public async Task The_owner_deletes_the_board_for_everyone_but_the_data_is_kept()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var bob = await app.SignInAsync(AppFixture.Bob);
        var board = await alice.CreateBoardAsync("Doomed");
        var list = await alice.AddListAsync(board.Id, "Todo");
        await alice.AddCardAsync(board.Id, list, "card");
        (await alice.AddMemberAsync(board.Id, AppFixture.Bob)).EnsureSuccessStatusCode();

        (await alice.DeleteAsync($"/api/boards/{board.Id}")).EnsureSuccessStatusCode();

        foreach (var client in new[] { alice, bob })
        {
            Assert.DoesNotContain((await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards"))!, b => b.Id == board.Id);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/boards/{board.Id}")).StatusCode);
        }

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.NotNull((await db.Boards.SingleAsync(b => b.Id == board.Id)).RemovedAt);
        Assert.Equal(1, await db.Cards.CountAsync(c => c.List.BoardId == board.Id));
    }

    [Fact]
    public async Task A_member_cannot_delete_the_board()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var bob = await app.SignInAsync(AppFixture.Bob);
        var board = await alice.CreateBoardAsync("Protected");
        (await alice.AddMemberAsync(board.Id, AppFixture.Bob)).EnsureSuccessStatusCode();

        var response = await bob.DeleteAsync($"/api/boards/{board.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Protected", (await alice.BoardAsync(board.Id)).Name);
    }
}

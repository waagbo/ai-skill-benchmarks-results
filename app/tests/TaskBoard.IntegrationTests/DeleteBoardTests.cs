using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class DeleteBoardTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_deleted_board_is_gone_for_everyone_and_stays_in_the_database()
    {
        using var owner = await app.SignInAsync("bob@example.test");
        using var member = await app.SignInAsync("alice@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(owner, "Todo");
        var card = await app.AddCardAsync(owner, lists[0], "Card");
        await owner.PostAsJsonAsync($"/api/boards/{board}/members", new AddMemberRequest("alice@example.test"), Ct);

        var response = await owner.DeleteAsync($"/api/boards/{board}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        foreach (var client in new[] { owner, member })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/boards/{board}", Ct)).StatusCode);
            Assert.DoesNotContain(
                (await client.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct))!, b => b.Id == board);
        }

        var save = await member.PutAsJsonAsync($"/api/cards/{card.Id}", UpdateCardRequest.From(card), Ct);
        var add = await owner.PostAsJsonAsync($"/api/lists/{lists[0]}/cards", new AddCardRequest("x"), Ct);
        var archived = await owner.GetAsync($"/api/boards/{board}/archived-cards", Ct);
        Assert.All([save, add, archived], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));

        await using var db = await app.CreateDbContextAsync();
        Assert.NotNull((await db.Boards.AsNoTracking().SingleAsync(b => b.Id == board, Ct)).DeletedAt);
        Assert.True(await db.Cards.AnyAsync(c => c.Id == card.Id, Ct));
    }
}

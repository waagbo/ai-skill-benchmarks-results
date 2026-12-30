using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class DeleteBoardTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_the_owner_deletes_a_board_and_then_everything_on_it_is_gone_for_all()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        using var bob = await app.SignedInAsync(Api.Bob);
        var board = await alice.CreateBoardAsync("Doomed");
        var list = await alice.AddListAsync(board.Id, "List");
        var card = await alice.AddCardAsync(list, "Card");
        (await alice.PostAsJsonAsync($"/api/boards/{board.Id}/members", new AddMemberRequest(Api.Bob), Ct)).EnsureSuccessStatusCode();

        var byMember = await bob.DeleteAsync($"/api/boards/{board.Id}", Ct);
        (await alice.DeleteAsync($"/api/boards/{board.Id}", Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, byMember.StatusCode);
        foreach (var client in new[] { alice, bob })
        {
            Assert.DoesNotContain(board.Id, (await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct))!.Select(b => b.Id));
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/boards/{board.Id}", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/cards/{card}", Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"/api/lists/{list}/cards", new AddCardRequest("x"), Ct)).StatusCode);
        }
    }
}

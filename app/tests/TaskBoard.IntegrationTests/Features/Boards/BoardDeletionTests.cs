using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Members;
using TaskBoard.IntegrationTests.Infrastructure;
using TaskBoard.Server.Data;

namespace TaskBoard.IntegrationTests.Features.Boards;

public class BoardDeletionTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_deleted_board_is_hidden_from_every_member_but_its_data_is_kept()
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var bob = await app.SignInAsync(TaskBoardApp.Bob);
        var board = await CreateBoardWithBobAsync(alice);

        var response = await alice.DeleteAsync($"/api/boards/{board}", Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        foreach (var client in new[] { alice, bob })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/boards/{board}", Cancel)).StatusCode);
            Assert.DoesNotContain((await client.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Cancel))!, summary => summary.Id == board);
        }

        // The API hides a Deleted board, so only the database can show that it was not destroyed (ADR-0002).
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await database.Boards.AnyAsync(kept => kept.Id == board, Cancel));
        Assert.Equal(2, await database.Memberships.CountAsync(membership => membership.BoardId == board, Cancel));
    }

    [Theory]
    [InlineData(TaskBoardApp.Bob, HttpStatusCode.Forbidden)]
    [InlineData(TaskBoardApp.Carol, HttpStatusCode.NotFound)]
    public async Task Only_the_owner_can_delete_a_board(string email, HttpStatusCode refusal)
    {
        var alice = await app.SignInAsync(TaskBoardApp.Alice);
        var other = await app.SignInAsync(email);
        var board = await CreateBoardWithBobAsync(alice);

        var response = await other.DeleteAsync($"/api/boards/{board}", Cancel);

        Assert.Equal(refusal, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await alice.GetAsync($"/api/boards/{board}", Cancel)).StatusCode);
    }

    private static async Task<Guid> CreateBoardWithBobAsync(HttpClient owner)
    {
        var response = await owner.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Deletion {Guid.NewGuid():N}"), Cancel);
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<BoardSummary>(Cancel))!.Id;
        (await owner.PostAsJsonAsync($"/api/boards/{id}/members", new AddMemberRequest(TaskBoardApp.Bob), Cancel)).EnsureSuccessStatusCode();
        return id;
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Data;

namespace TaskBoard.Api.Tests;

public sealed class BoardDeletionTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Board_its_Owner_deletes_is_gone_for_every_Member()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync());
        var email = await app.CreateUserAsync();
        var board = await owner.CreateBoardAsync("Finished work");
        var kept = await owner.CreateBoardAsync("Ongoing work");
        var added = await owner.AddMemberAsync(board.Id, email);
        var member = await app.SignedInClientAsync(email);

        var response = await owner.DeleteBoardAsync(board.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([kept], await owner.ListBoardsAsync());
        Assert.Empty(await member.ListBoardsAsync());
        foreach (var refused in new[]
                 {
                     await owner.GetAsync($"/api/boards/{board.Id}", Ct),
                     await member.GetAsync($"/api/boards/{board.Id}", Ct),
                     await owner.PostMemberAsync(board.Id, email),
                     await owner.DeleteMemberAsync(board.Id, added.UserId),
                     await owner.DeleteBoardAsync(board.Id),
                 })
        {
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
        }
    }

    [Fact]
    public async Task A_Deleted_board_keeps_its_data()
    {
        var owner = await app.SignedInClientAsync(await app.CreateUserAsync());
        var board = await owner.CreateBoardAsync("Finished work");
        await owner.AddMemberAsync(board.Id, await app.CreateUserAsync());

        (await owner.DeleteBoardAsync(board.Id)).EnsureSuccessStatusCode();

        // Nobody can reach a Deleted board through the API, so this one has to look inside.
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await database.Boards.Include(b => b.Memberships).SingleAsync(b => b.Id == board.Id, Ct);
        Assert.Equal(("Finished work", true, 2), (stored.Name, stored.IsDeleted, stored.Memberships.Count));
    }
}

using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class DeleteBoardTests(AppFixture app)
{
    [Fact]
    public async Task A_deleted_board_is_gone_for_everyone_and_stays_in_the_database()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");

        var response = await board.Owner.SendAsync(HttpMethod.Delete, board.Url);

        response.EnsureSuccessStatusCode();
        Assert.Empty(await board.Owner.GetAsync<List<BoardSummaryDto>>("api/boards"));
        var read = await board.Owner.SendAsync(HttpMethod.Get, board.Url);
        var change = await board.Owner.SendAsync(HttpMethod.Post, $"{board.Url}/lists", new ListNameRequest("Late"));
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await read.RefusalAsync());
        Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await change.RefusalAsync());

        // No screen or request shows a deleted board, so only the database can tell that it was kept.
        await using var scope = app.Server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Lists.AnyAsync(l => l.BoardId == board.Id, TestContext.Current.CancellationToken));
    }
}

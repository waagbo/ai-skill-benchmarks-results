using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features;

/// <summary>The signed-in user's membership of the board named in the route.</summary>
public sealed record BoardContext(Guid BoardId, Guid UserId, BoardRole Role);

public static class BoardAccess
{
    private const string Key = "BoardContext";

    /// <summary>
    /// Routes under one board. Only members get through; everybody else gets the same 404 as for a
    /// board that does not exist. Endpoints must still limit lists, cards and labels to this board.
    /// </summary>
    public static RouteGroupBuilder MapBoardGroup(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/boards/{boardId:guid}");

        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.GetRouteValue("boardId")!);
            var userId = http.User.UserId();
            var db = http.RequestServices.GetRequiredService<AppDbContext>();

            var membership = await db.BoardMembers.AsNoTracking()
                .Where(m => m.BoardId == boardId && m.UserId == userId && m.Board.DeletedAt == null)
                .Select(m => new { m.Role })
                .SingleOrDefaultAsync(http.RequestAborted);

            if (membership is null)
            {
                return ApiResults.NotFound("This board does not exist, or you are not a member of it.");
            }

            http.Items[Key] = new BoardContext(boardId, userId, membership.Role);
            return await next(context);
        });

        return group;
    }

    public static BoardContext Board(this HttpContext http) => (BoardContext)http.Items[Key]!;

    /// <summary>
    /// Starts a transaction and locks the board row, so that changes to positions on one board
    /// happen one at a time.
    /// </summary>
    public static async Task<IDbContextTransaction> LockBoardAsync(this AppDbContext db, Guid boardId)
    {
        var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""");
        return transaction;
    }
}

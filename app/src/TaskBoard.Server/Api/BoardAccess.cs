using System.Data;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Api;

/// <summary>
/// The one way to a board. It answers "Board not found" to everyone who is not a member, and it makes changes to one
/// board wait for each other, so that a check and the write after it cannot be split by another request.
/// </summary>
public sealed class BoardAccess(AppDbContext db, IHttpContextAccessor http)
{
    private Guid UserId => http.HttpContext!.User.UserId();

    private static IResult Missing => Problems.NotFound("Board not found");

    /// <summary>Reads from one snapshot of the board.</summary>
    public async Task<IResult> Read(Guid boardId, Func<Board, Guid, Task<IResult>> read)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        var userId = UserId;
        var board = await db.Boards.AsNoTracking().SingleOrDefaultAsync(b =>
            b.Id == boardId && b.DeletedAt == null && b.Members.Any(m => m.UserId == userId));
        return board is null ? Missing : await read(board, userId);
    }

    /// <summary>Saves what <paramref name="change"/> did if it answers with success, and nothing otherwise.</summary>
    public async Task<IResult> Change(Guid boardId, Func<Board, Task<IResult>> change, bool ownerOnly = false)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var userId = UserId;
        var board = (await db.Boards.FromSql($"""SELECT * FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""").ToListAsync())
            .SingleOrDefault();
        if (board is not { DeletedAt: null }
            || !await db.Memberships.AnyAsync(m => m.BoardId == boardId && m.UserId == userId))
        {
            return Missing;
        }

        if (ownerOnly && board.OwnerId != userId)
        {
            return Problems.Refuse(StatusCodes.Status403Forbidden, "Only the owner of the board can do this.");
        }

        var result = await change(board);
        if (result is IStatusCodeHttpResult { StatusCode: null or < 300 })
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        return result;
    }
}

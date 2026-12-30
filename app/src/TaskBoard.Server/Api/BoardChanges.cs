using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

/// <summary>
/// The one way to change a board. It locks the board, so two changes of one board run one after the other,
/// checks that the user may do this, and commits only when the change answers with success.
/// </summary>
public class BoardChanges(BoardDb db)
{
    public async Task<IResult> Run(Guid boardId, ClaimsPrincipal user, Func<BoardDb, Task<IResult>> change,
        bool ownerOnly = false)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""");

        var userId = user.Id();
        var member = await db.Members.AsNoTracking().SingleOrDefaultAsync(
            m => m.BoardId == boardId && m.UserId == userId && m.Board.DeletedAt == null);
        // A stranger learns nothing, not even that the board exists.
        if (member is null) return Problems.NotFound("The board");
        if (ownerOnly && member.Role != BoardRole.Owner)
            return Problems.Of(403, "Only the owner of the board can do this.");

        var result = await change(db);
        if (result is IStatusCodeHttpResult { StatusCode: >= 400 }) return result;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }
}

public static class Problems
{
    public static IResult Of(int status, string message) => Results.Problem(message, statusCode: status);
    public static IResult Invalid(string message) => Of(400, message);
    public static IResult Conflict(string message) => Of(409, message);
    public static IResult NotFound(string what) => Of(404, $"{what} is not there any more, or you have no access to it.");
}

public static class UserExtensions
{
    public static Guid Id(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

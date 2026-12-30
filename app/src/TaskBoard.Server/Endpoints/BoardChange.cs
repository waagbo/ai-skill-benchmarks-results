using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class BoardChange
{
    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>
    /// The one way to change a board. It locks the board's row, so changes to a board happen one
    /// after the other, then checks that the user is a member, and commits the change as a whole.
    /// A user who is not a member gets 404, as for a board that does not exist.
    /// </summary>
    public static async Task<IResult> ChangeBoardAsync(
        this AppDbContext db, Guid boardId, ClaimsPrincipal user, Func<Board, Task<IResult>> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var board = (await db.Boards
                .FromSql($"""SELECT * FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""")
                .ToListAsync())
            .SingleOrDefault();
        var userId = user.UserId();
        if (board is null || !await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == userId))
        {
            return Results.NotFound();
        }

        var result = await change(board);
        if (result is IStatusCodeHttpResult { StatusCode: >= 400 })
        {
            return result;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }

    public static IResult Invalid(string message) =>
        Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);

    public static IResult Stale() => Results.Problem(
        "Someone else changed this card, so your change was not saved.",
        statusCode: StatusCodes.Status409Conflict);

    /// <summary>The trimmed text, or null when it is empty or too long.</summary>
    public static string? Name(string? text, int maxLength)
    {
        var trimmed = text?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > maxLength ? null : trimmed;
    }

    /// <summary>Numbers the items 0, 1, 2 in their order.</summary>
    public static void Renumber<T>(IList<T> items, Action<T, int> setPosition)
    {
        for (var i = 0; i < items.Count; i++)
        {
            setPosition(items[i], i);
        }
    }
}

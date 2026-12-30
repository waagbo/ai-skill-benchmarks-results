using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;

namespace TaskBoard.Api.Endpoints;

/// <summary>
/// Guards every endpoint below /api/boards/{boardId}: only members pass, and others learn nothing, not even
/// that the board exists. A change runs in one transaction that locks the board, so changes to a board happen
/// one at a time and a refused or failed change leaves nothing behind.
/// </summary>
public class BoardAccess(AppDbContext db) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.Id();
        var changes = !HttpMethods.IsGet(http.Request.Method);

        await using var transaction = changes ? await db.Database.BeginTransactionAsync(http.RequestAborted) : null;
        if (changes)
        {
            await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", http.RequestAborted);
        }

        if (!await db.Members.AnyAsync(m => m.BoardId == boardId && m.UserId == userId, http.RequestAborted))
        {
            return Results.NotFound();
        }

        var result = await next(context);

        if (transaction is not null && result is IStatusCodeHttpResult { StatusCode: null or < 400 })
        {
            await transaction.CommitAsync(http.RequestAborted);
        }

        return result;
    }
}

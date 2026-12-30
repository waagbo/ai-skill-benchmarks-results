using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

/// <summary>
/// The one membership check, applied to every route under /api/boards/{boardId}. Handlers behind it must
/// only touch things that belong to that board. Requests that write are run one at a time per board.
/// </summary>
public sealed class BoardAccess(AppDbContext db) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var ct = http.RequestAborted;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.Id();

        // A read takes several queries; a snapshot keeps a write in between from mixing old and new.
        var writes = !HttpMethods.IsGet(http.Request.Method);
        await using var transaction = await db.Database.BeginTransactionAsync(
            writes ? IsolationLevel.ReadCommitted : IsolationLevel.RepeatableRead, ct);

        // The row lock is what makes writes to one board wait for each other.
        if (writes)
            await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", ct);

        var isMember = await db.Boards.AnyAsync(
            b => b.Id == boardId && b.RemovedAt == null && b.Members.Any(m => m.UserId == userId), ct);
        if (!isMember)
            return TypedResults.NotFound(); // same answer for "missing" and "not yours"

        var result = await next(context);

        await transaction.CommitAsync(ct);
        return result;
    }
}

public static class PrincipalExtensions
{
    public static Guid Id(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Boards;

/// <summary>
/// The one place that decides who may see or change a board. Every endpoint under
/// /api/boards/{boardId} goes through it.
/// </summary>
public static class BoardAccess
{
    private const string RoleKey = "BoardRole";

    public static RouteGroupBuilder RequireBoardMember(this RouteGroupBuilder group)
    {
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var db = http.RequestServices.GetRequiredService<AppDbContext>();
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.UserId();
            var cancellation = http.RequestAborted;

            var changes = !HttpMethods.IsGet(http.Request.Method);
            await using var transaction = changes ? await db.Database.BeginTransactionAsync(cancellation) : null;
            if (changes)
            {
                // Lock first, then check: a member who is removed at this moment cannot slip through.
                await db.LockBoardAsync(boardId, cancellation);
            }

            var role = await db.BoardMembers
                .Where(m => m.BoardId == boardId && m.UserId == userId && m.Board.DeletedAt == null)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(cancellation);

            // "Not found" rather than "forbidden", so that nobody learns which boards exist.
            if (role is null)
            {
                return Results.NotFound();
            }

            http.Items[RoleKey] = role.Value;
            var result = await next(context);

            if (transaction is not null && result is not IStatusCodeHttpResult { StatusCode: >= 400 })
            {
                await transaction.CommitAsync(cancellation);
            }

            return result;
        });
        return group;
    }

    public static BoardRole BoardRole(this HttpContext http) => (BoardRole)http.Items[RoleKey]!;

    public static RouteHandlerBuilder RequireBoardOwner(this RouteHandlerBuilder endpoint) =>
        endpoint.AddEndpointFilter(async (context, next) =>
            context.HttpContext.BoardRole() == Contracts.BoardRole.Owner
                ? await next(context)
                : Results.StatusCode(StatusCodes.Status403Forbidden));
}

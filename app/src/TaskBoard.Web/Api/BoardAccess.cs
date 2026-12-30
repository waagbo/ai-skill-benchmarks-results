using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

/// <summary>
/// The one place that decides who may see or change a board. Every route under
/// <c>/api/boards/{boardId}</c> passes through it.
/// </summary>
public static class BoardAccess
{
    private const string MembershipKey = "BoardMembership";

    public static RouteGroupBuilder RequireBoardMember(this RouteGroupBuilder board)
    {
        board.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var cancellation = http.RequestAborted;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var db = http.RequestServices.GetRequiredService<AppDbContext>();
            var isWrite = !HttpMethods.IsGet(http.Request.Method);

            // A write holds the board until it commits, so the membership it was checked against
            // cannot change underneath it. A read sees one consistent state of the board.
            await using var transaction = await db.Database.BeginTransactionAsync(
                isWrite ? IsolationLevel.ReadCommitted : IsolationLevel.RepeatableRead, cancellation);
            if (isWrite)
            {
                await db.LockBoardAsync(boardId, cancellation);
            }

            var userId = http.User.UserId();
            var membership = await db.BoardMembers.AsNoTracking()
                .SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, cancellation);

            // "Not found" rather than "forbidden": outsiders do not learn which boards exist.
            if (membership is null)
            {
                return Results.NotFound();
            }

            http.Items[MembershipKey] = membership;
            var result = await next(context);
            await transaction.CommitAsync(cancellation);
            return result;
        });
        return board;
    }

    public static RouteHandlerBuilder RequireBoardOwner(this RouteHandlerBuilder endpoint) =>
        endpoint.AddEndpointFilter(async (context, next) =>
            context.HttpContext.Items[MembershipKey] is BoardMember { Role: BoardRole.Owner }
                ? await next(context)
                : Problems.Forbidden("Only the owner of the board can change its members."));

    public static BoardRole RoleOnBoard(this HttpContext http) => ((BoardMember)http.Items[MembershipKey]!).Role;

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

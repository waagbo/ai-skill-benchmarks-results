using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Boards;

/// <summary>
/// The one place that decides who reaches a board. Every route under <c>/api/boards/{boardId}</c> is
/// mapped on the group of <see cref="MapBoard"/>: its handlers run for members only.
/// </summary>
public static class BoardAccess
{
    public static RouteGroupBuilder MapBoard(this RouteGroupBuilder boards)
    {
        var board = boards.MapGroup("/{boardId:guid}");
        board.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.Id();
            var db = http.RequestServices.GetRequiredService<AppDbContext>();

            var membership = await db.MembershipsOf(userId)
                .AsNoTracking()
                .SingleOrDefaultAsync(m => m.BoardId == boardId, http.RequestAborted);

            // The same answer for a board that does not exist, a deleted one and someone else's.
            if (membership is null)
            {
                return Results.NotFound();
            }

            http.Features.Set(membership);
            return await next(context);
        });
        return board;
    }

    /// <summary>
    /// A part of a board group for what only the Owner may do: the others get 403.
    /// </summary>
    /// <param name="may">The rule of <see cref="BoardRoles"/> that says who that is.</param>
    public static RouteGroupBuilder MapOwnerOnly(this RouteGroupBuilder board, Func<BoardRole, bool> may)
    {
        var owned = board.MapGroup("");
        owned.AddEndpointFilter((context, next) => may(context.HttpContext.Membership().Role)
            ? next(context)
            : ValueTask.FromResult<object?>(Results.Problem(
                statusCode: StatusCodes.Status403Forbidden, detail: "Only the Owner of this board can do this.")));
        return owned;
    }

    /// <summary>The caller's membership of the board in the route. Set for handlers in the board group.</summary>
    public static BoardMember Membership(this HttpContext context) => context.Features.GetRequiredFeature<BoardMember>();
}

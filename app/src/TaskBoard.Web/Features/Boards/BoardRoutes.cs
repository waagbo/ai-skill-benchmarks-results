using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Users;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

/// <summary>The signed-in User's Membership of the Board the request is about.</summary>
public sealed record BoardAccess(Guid BoardId, Guid UserId, BoardRole Role);

/// <summary>
/// The one place that decides who may reach a Board. Every endpoint about a Board is mapped on
/// <see cref="MapBoardGroup"/>.
/// </summary>
public static class BoardRoutes
{
    /// <summary>
    /// The routes under <c>/api/boards/{boardId}</c>. All of them answer "not found" unless the signed-in User
    /// is a Member of the Board at this moment and the Board is not deleted. A handler still has to check that
    /// whatever else it is asked for belongs to this Board, and makes a change through
    /// <see cref="BoardLock.ChangeBoardAsync"/>, which checks Membership again.
    /// </summary>
    public static RouteGroupBuilder MapBoardGroup(this RouteGroupBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");
        board.AddEndpointFilter(RequireMembershipAsync);
        return board;
    }

    /// <summary>Only for endpoints mapped on <see cref="MapBoardGroup"/>.</summary>
    public static BoardAccess BoardAccess(this HttpContext context) =>
        context.Features.Get<BoardAccess>()
        ?? throw new InvalidOperationException("This endpoint is not mapped on the Board group.");

    /// <summary>What the User is on the Board as things stand now, or null if the Board isn't theirs to reach.</summary>
    public static Task<BoardRole?> RoleOnBoardAsync(
        this AppDbContext database, Guid boardId, Guid userId, CancellationToken cancellationToken) =>
        database.Memberships
            .Where(membership => membership.BoardId == boardId && membership.UserId == userId
                && !membership.Board.IsDeleted)
            .Select(membership => (BoardRole?)membership.Role)
            .SingleOrDefaultAsync(cancellationToken);

    private static async ValueTask<object?> RequireMembershipAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.GetUserId();

        var database = http.RequestServices.GetRequiredService<AppDbContext>();
        var role = await database.RoleOnBoardAsync(boardId, userId, http.RequestAborted);
        if (role is null)
        {
            return Problems.NotFound();
        }

        http.Features.Set(new BoardAccess(boardId, userId, role.Value));
        return await next(context);
    }
}

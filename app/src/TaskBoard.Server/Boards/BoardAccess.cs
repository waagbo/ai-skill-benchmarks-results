using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Security;
using TaskBoard.Shared;

namespace TaskBoard.Server.Boards;

/// <summary>
/// The one place that decides who may touch a board. Both filters read <c>boardId</c> from the route.
/// Someone who is not a member gets "not found", so the answer does not show that the board exists.
/// </summary>
public static class BoardAccess
{
    private static readonly object RoleKey = new();

    public static TBuilder RequireBoardMember<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.GetUserId();
            var db = http.RequestServices.GetRequiredService<AppDbContext>();

            var role = await db.BoardMembers
                .Where(m => m.BoardId == boardId && m.UserId == userId)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(http.RequestAborted);
            if (role is null)
            {
                return Results.NotFound();
            }

            http.Items[RoleKey] = role.Value;
            return await next(context);
        });
        return builder;
    }

    /// <summary>Use inside a group that already requires membership.</summary>
    public static TBuilder RequireBoardOwner<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.AddEndpointFilter(async (context, next) =>
            context.HttpContext.GetBoardRole() == BoardRole.Owner
                ? await next(context)
                : Results.Problem("Only the owner of the board can do this.", statusCode: StatusCodes.Status403Forbidden));
        return builder;
    }

    public static BoardRole GetBoardRole(this HttpContext context) => (BoardRole)context.Items[RoleKey]!;
}

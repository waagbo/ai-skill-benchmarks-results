using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Auth;

namespace TaskBoard.Server.Features.Boards;

public static class BoardAccess
{
    /// <summary>
    /// The group for everything on one Board, at <c>/api/boards/{boardId}</c>. Only Members get through;
    /// others, and everyone once the Board is deleted,
    /// get the same 404 as for a Board that does not exist. An endpoint in the group must still
    /// check that a List or Card it is given belongs to <c>boardId</c>.
    /// </summary>
    public static RouteGroupBuilder MapBoardGroup(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/api/boards/{boardId:guid}").AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.UserId();
            var db = http.RequestServices.GetRequiredService<AppDbContext>();

            return await db.Set<Board>().AnyAsync(b => b.Id == boardId && !b.IsDeleted && b.Members.Any(m => m.UserId == userId))
                ? await next(context)
                : Results.NotFound();
        });

    /// <summary>
    /// For an endpoint of <see cref="MapBoardGroup"/> that is reserved for the Owner. Other Members get 403.
    /// </summary>
    public static TBuilder RequireOwner<TBuilder>(this TBuilder endpoint) where TBuilder : IEndpointConventionBuilder =>
        endpoint.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.UserId();
            var db = http.RequestServices.GetRequiredService<AppDbContext>();

            return await db.Set<Board>().AnyAsync(b => b.Id == boardId && b.OwnerId == userId)
                ? await next(context)
                : Results.StatusCode(StatusCodes.Status403Forbidden);
        });
}

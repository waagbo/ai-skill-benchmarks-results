using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules.Boards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Boards;

/// <summary>
/// The one place where access to a Board is checked. Every endpoint about a Board or anything on it belongs under
/// <see cref="MapBoard"/>.
/// </summary>
public static class BoardAccessFilter
{
    /// <summary>
    /// The group <c>/boards/{boardId}</c>, open to Members of that Board only. It vouches for <c>boardId</c> and
    /// nothing else: an endpoint taking a List, Card or Label id must also check that it belongs to that Board.
    /// </summary>
    public static RouteGroupBuilder MapBoard(this IEndpointRouteBuilder api) =>
        api.MapGroup("/boards/{boardId:guid}").RequireBoardAccess(BoardAction.Use);

    /// <summary>For endpoints under <see cref="MapBoard"/> that need more than membership.</summary>
    public static TBuilder RequireBoardAccess<TBuilder>(this TBuilder builder, BoardAction action)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.UserId();
            var database = http.RequestServices.GetRequiredService<AppDbContext>();
            // A Deleted board has no role for anyone, so it answers as if it did not exist.
            var role = await database.Memberships
                .Where(membership => membership.BoardId == boardId && membership.UserId == userId)
                .Where(membership => database.Boards.Any(board => board.Id == boardId && board.DeletedAt == null))
                .Select(membership => (BoardRole?)membership.Role)
                .SingleOrDefaultAsync(http.RequestAborted);

            return BoardAccess.Check(role, action) switch
            {
                BoardAccessResult.Allowed => await next(context),
                BoardAccessResult.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
                _ => Results.NotFound(),
            };
        });
}

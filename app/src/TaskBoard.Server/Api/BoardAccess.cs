using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

public static class BoardAccess
{
    /// <summary>
    /// The group <c>/boards/{boardId}</c>, for everything on one Board; every area maps its endpoints on it. It lets
    /// in the Board's Members only. Anyone else, and everyone once the Board is deleted, gets the 404 that a Board
    /// that does not exist gets. So an endpoint here has no access to check itself, beyond what the role of
    /// <see cref="GetBoardRole"/> may not do. It does still have to check that a List, Card or the like that the
    /// path names is on this Board.
    /// </summary>
    public static RouteGroupBuilder MapBoard(this RouteGroupBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");
        board.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.GetUserId();
            var role = await http.RequestServices.GetRequiredService<AppDbContext>().BoardsOf(userId)
                .Where(b => b.Id == boardId)
                .SelectMany(b => b.Members)
                .Where(m => m.UserId == userId)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(http.RequestAborted);
            if (!BoardPermissions.CanSeeAndChange(role))
                return Results.NotFound();

            http.Items[typeof(BoardRole)] = role!.Value;
            return await next(context);
        });
        return board;
    }

    /// <summary>The signed-in User's role on the Board of the request. Only inside <see cref="MapBoard"/>.</summary>
    public static BoardRole GetBoardRole(this HttpContext http) => (BoardRole)http.Items[typeof(BoardRole)]!;
}

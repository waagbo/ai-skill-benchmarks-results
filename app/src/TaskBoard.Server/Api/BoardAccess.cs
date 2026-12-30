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
    /// that does not exist gets. A Member who may not change the Board gets a 403 for every request but a GET. So an
    /// endpoint here has no access to check itself, beyond what is for the Owner only (see
    /// <see cref="GetBoardRole"/>). It does still have to check that a List, Card or the like that the path names is
    /// on this Board.
    /// <para>
    /// A request that is not a GET runs holding the Board's lock (<see cref="AppDbContext.LockBoardAsync"/>), in a
    /// transaction that is committed unless the answer is a refusal, after which the Members are told
    /// (<see cref="LiveUpdates"/>). So the changes to one Board are made one at a time, each under the role its
    /// sender has by then, and an endpoint starts no transaction of its own.
    /// </para>
    /// </summary>
    public static RouteGroupBuilder MapBoard(this RouteGroupBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");
        board.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
            var userId = http.User.GetUserId();
            var db = http.RequestServices.GetRequiredService<AppDbContext>();
            // Here, for all of them at once: whatever is not a read changes something.
            var reads = HttpMethods.IsGet(http.Request.Method);
            // Before the role is read, so that it cannot change until this change is made.
            await using var change = reads ? null : await db.LockBoardAsync(boardId);
            var role = await db.BoardsOf(userId)
                .Where(b => b.Id == boardId)
                .SelectMany(b => b.Members)
                .Where(m => m.UserId == userId)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(http.RequestAborted);
            if (!BoardPermissions.CanSee(role))
                return Results.NotFound();
            if (!reads && !BoardPermissions.CanChange(role))
                return Refuse.Forbidden("You are a Viewer of this board, so you cannot change it.");

            http.Items[typeof(BoardRole)] = role!.Value;
            var result = await next(context);

            // A body that cannot be read sets the response's status, and no endpoint runs.
            var refused = http.Response.StatusCode >= 400 || result is IStatusCodeHttpResult { StatusCode: >= 400 };
            if (change is null || refused)
                return result; // Whatever was written is rolled back.

            await change.CommitAsync();
            await LiveUpdates.TellMembersAsync(http, boardId);
            return result;
        });
        return board;
    }

    /// <summary>The signed-in User's role on the Board of the request. Only inside <see cref="MapBoard"/>.</summary>
    public static BoardRole GetBoardRole(this HttpContext http) => (BoardRole)http.Items[typeof(BoardRole)]!;
}

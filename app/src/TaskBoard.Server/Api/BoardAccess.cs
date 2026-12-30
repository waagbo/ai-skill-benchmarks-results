using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Server.Live;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

public static class BoardAccess
{
    /// <summary>
    /// The group <c>/boards/{boardId}</c>, for everything on one Board; every area maps its endpoints on it. It lets
    /// in the Board's Members only. Anyone else, and everyone once the Board is deleted, gets the 404 that a Board
    /// that does not exist gets. A Viewer may only read: every other request of theirs gets 403 here. So an endpoint
    /// here has no access to check itself, beyond what is the Owner's alone (<see cref="GetBoardRole"/>). It does
    /// still have to check that a List, Card or the like that the path names is on this Board.
    /// <para>
    /// Every request here other than a GET is one transaction that holds the Board's lock: changes to one Board are
    /// made one at a time, each from what the one before has written. It is committed when the endpoint succeeds, and
    /// rolled back when it answers with a status of 400 or above, or throws. So an endpoint here neither locks nor
    /// opens a transaction itself.
    /// </para>
    /// <para>Once committed, the change signals the Board's Members (<see cref="BoardSignals"/>), one it
    /// removes included.</para>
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
            // Before the first read, the role's included. Disposing it uncommitted rolls it back.
            await using var change = HttpMethods.IsGet(http.Request.Method) ? null : await db.LockBoardAsync(boardId);
            var role = await db.BoardsOf(userId)
                .Where(b => b.Id == boardId)
                .SelectMany(b => b.Members)
                .Where(m => m.UserId == userId)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(http.RequestAborted);
            if (!BoardPermissions.CanSee(role))
                return Results.NotFound();
            if (change is not null && !BoardPermissions.CanChange(role))
                return Refuse.Forbidden("A Viewer cannot change anything on the board.");

            http.Items[typeof(BoardRole)] = role!.Value;
            // Read before the change as well, so that a Member it removes still hears of it.
            var membersBefore = change is null ? [] : await db.MembersToSignalAsync(boardId);
            var answer = await next(context);
            var status = (answer as IStatusCodeHttpResult)?.StatusCode ?? http.Response.StatusCode;
            if (change is not null && status < StatusCodes.Status400BadRequest)
            {
                var members = membersBefore.Union(await db.MembersToSignalAsync(boardId)).ToList();
                await change.CommitAsync();
                await http.RequestServices.GetRequiredService<IHubContext<LiveHub>>()
                    .BoardChangedAsync(boardId, members);
            }

            return answer;
        });
        return board;
    }

    /// <summary>The signed-in User's role on the Board of the request. Only inside <see cref="MapBoard"/>.</summary>
    public static BoardRole GetBoardRole(this HttpContext http) => (BoardRole)http.Items[typeof(BoardRole)]!;
}

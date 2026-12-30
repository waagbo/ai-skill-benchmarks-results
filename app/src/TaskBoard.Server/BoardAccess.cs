using Microsoft.EntityFrameworkCore;
using TaskBoard.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server;

/// <summary>
/// Who may use the endpoints of one board. Every endpoint with a board in its path is in a group with
/// <see cref="RequireMemberAsync"/>, so an endpoint only has to keep its queries to that board.
/// </summary>
internal static class BoardAccess
{
    private static readonly object RoleKey = new();

    /// <summary>
    /// Answers 404 to anyone who is not a member, as for a board that does not exist. A removed member is
    /// not a member, and a deleted board has none.
    /// </summary>
    public static async ValueTask<object?> RequireMemberAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.GetUserId();
        var db = http.RequestServices.GetRequiredService<TaskBoardDbContext>();

        var role = await db.BoardMembers
            .Where(m => m.BoardId == boardId && m.UserId == userId && m.RemovedAt == null && m.Board.DeletedAt == null)
            .Select(m => (BoardRole?)m.Role)
            .SingleOrDefaultAsync(http.RequestAborted);
        if (role is null)
        {
            return TypedResults.NotFound();
        }

        http.Items[RoleKey] = role;
        return await next(context);
    }

    /// <summary>Answers 403 to a member who is not the owner. Comes after <see cref="RequireMemberAsync"/>.</summary>
    public static ValueTask<object?> RequireOwnerAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next) =>
        context.HttpContext.Items[RoleKey] is BoardRole.Owner
            ? next(context)
            : ValueTask.FromResult<object?>(TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                detail: "Only the owner of the board can do this."));
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

/// <summary>
/// Lets only members reach a board. A request that changes the board also runs in a transaction
/// that holds a lock on the board, so two changes to one board cannot interleave.
/// </summary>
internal sealed class BoardAccessFilter(AppDbContext db) : IEndpointFilter
{
    private const string RoleKey = "TaskBoard.Role";

    public static BoardRole RoleOf(HttpContext http) => (BoardRole)http.Items[RoleKey]!;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.GetUserId();
        var cancellation = http.RequestAborted;

        if (HttpMethods.IsGet(http.Request.Method))
        {
            return await CheckMembershipAsync() ? await next(context) : NoSuchBoard();
        }

        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellation);

            if (!await CheckMembershipAsync())
            {
                return NoSuchBoard();
            }

            var result = await next(context);
            if (result is not IStatusCodeHttpResult { StatusCode: >= 400 })
            {
                await transaction.CommitAsync(cancellation);
            }

            return result;
        });

        async Task<bool> CheckMembershipAsync()
        {
            var role = await db.BoardMembers
                .Where(m => m.BoardId == boardId && m.UserId == userId)
                .Select(m => (BoardRole?)m.Role)
                .SingleOrDefaultAsync(cancellation);
            http.Items[RoleKey] = role;
            return role is not null;
        }
    }

    // The same answer for "does not exist" and "not yours", so board ids reveal nothing.
    private static object NoSuchBoard() => ApiResults.NotFound("There is no such board, or you are not a member of it.");
}

/// <summary>For what only the owner may do. Goes after <see cref="BoardAccessFilter"/>.</summary>
internal sealed class OwnerOnlyFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        BoardAccessFilter.RoleOf(context.HttpContext) == BoardRole.Owner
            ? next(context)
            : ValueTask.FromResult<object?>(ApiResults.Problem(StatusCodes.Status403Forbidden, "Only the owner of the board can do this."));
}

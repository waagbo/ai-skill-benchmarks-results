using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class BoardAccess
{
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>
    /// Endpoint filter for everything under <c>/boards/{boardId}</c>. People who are not members get
    /// "not found", so the response does not reveal whether the board exists.
    /// <para>
    /// A change (anything but GET) runs in a transaction that locks the board before membership is checked.
    /// So changes to a board happen one at a time, cannot leave duplicate or missing positions behind, and
    /// nobody can complete one after being removed from the board.
    /// </para>
    /// </summary>
    public static async ValueTask<object?> RequireMembership(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var boardId = Guid.Parse((string)http.Request.RouteValues["boardId"]!);
        var userId = http.User.GetUserId();
        var db = http.RequestServices.GetRequiredService<AppDbContext>();

        // Handlers commit; returning without doing so rolls back.
        await using var transaction = HttpMethods.IsGet(http.Request.Method)
            ? null
            : await db.LockBoardAsync(boardId, http.RequestAborted);

        var isMember = await db.BoardMembers.AnyAsync(
            m => m.BoardId == boardId && m.UserId == userId, http.RequestAborted);

        return isMember ? await next(context) : TypedResults.NotFound();
    }

    private static async Task<IDbContextTransaction> LockBoardAsync(
        this AppDbContext db, Guid boardId, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellationToken);
        return transaction;
    }

    /// <summary>Saves, commits and returns the board as it is now, which every change responds with.</summary>
    public static async Task<IResult> CommitAndReturnBoardAsync(
        this AppDbContext db, Guid boardId, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        var board = await db.ReadBoardAsync(boardId, cancellationToken);
        await db.Database.CurrentTransaction!.CommitAsync(cancellationToken);
        return TypedResults.Ok(board);
    }

    public static async Task<BoardDto> ReadBoardAsync(
        this AppDbContext db, Guid boardId, CancellationToken cancellationToken)
    {
        // The board is read with several queries; a snapshot keeps them consistent with each other.
        await using var snapshot = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken)
            : null;

        var board = await db.Boards
            .AsNoTracking()
            .AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .SingleAsync(b => b.Id == boardId, cancellationToken);

        return board.ToDto();
    }
}

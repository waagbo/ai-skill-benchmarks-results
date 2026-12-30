using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Features;

/// <summary>
/// The one way from a request to board data. Everything here is limited to boards the signed-in user
/// belongs to; anything else looks as if it does not exist.
/// </summary>
public class BoardAccess(AppDbContext db, IHttpContextAccessor http)
{
    public Guid UserId { get; } = Guid.Parse(http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public IQueryable<Board> Boards =>
        db.Boards.Where(b => b.RemovedAt == null && b.Members.Any(m => m.UserId == UserId));

    /// <summary>Lists that have not been removed.</summary>
    public IQueryable<BoardList> Lists =>
        db.Lists.Where(l => l.RemovedAt == null && Boards.Any(b => b.Id == l.BoardId));

    /// <summary>Cards, archived ones included, in lists on the user's boards.</summary>
    public IQueryable<Card> Cards => db.Cards.Where(c => Boards.Any(b => b.Id == c.List.BoardId));

    public Task<Guid?> BoardOfCardAsync(Guid cardId, CancellationToken ct) =>
        Cards.Where(c => c.Id == cardId).Select(c => (Guid?)c.List.BoardId).SingleOrDefaultAsync(ct);

    public BoardRole RoleOn(Board board) => board.OwnerId == UserId ? BoardRole.Owner : BoardRole.Member;

    /// <summary>
    /// Starts a transaction that holds the board's row, so that changes to one board's order and
    /// contents happen one at a time. Read what is to be changed only after taking it.
    /// </summary>
    public async Task<IDbContextTransaction> LockAsync(Guid boardId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", ct);
        return transaction;
    }
}

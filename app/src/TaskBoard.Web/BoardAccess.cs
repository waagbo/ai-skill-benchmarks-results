using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Web.Data;

namespace TaskBoard.Web;

/// <summary>
/// The membership rule in one place. Every lookup of a board, list or card starts here, so that
/// non-members get the same "not found" as for something that does not exist.
/// </summary>
public static class BoardAccess
{
    public static Guid Id(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static async Task<BoardRole?> FindRoleAsync(this AppDbContext db, Guid boardId, ClaimsPrincipal user, CancellationToken cancellation)
    {
        var userId = user.Id();
        return await db.BoardMembers
            .Where(m => m.BoardId == boardId && m.UserId == userId)
            .Select(m => (BoardRole?)m.Role)
            .SingleOrDefaultAsync(cancellation);
    }

    public static async Task<Guid?> FindBoardOfListAsync(this AppDbContext db, Guid listId, ClaimsPrincipal user, CancellationToken cancellation)
    {
        var userId = user.Id();
        return await db.Lists
            .Where(l => l.Id == listId && l.Board.Members.Any(m => m.UserId == userId))
            .Select(l => (Guid?)l.BoardId)
            .SingleOrDefaultAsync(cancellation);
    }

    public static async Task<Guid?> FindBoardOfCardAsync(this AppDbContext db, Guid cardId, ClaimsPrincipal user, CancellationToken cancellation)
    {
        var userId = user.Id();
        return await db.Cards
            .Where(c => c.Id == cardId && c.List.Board.Members.Any(m => m.UserId == userId))
            .Select(c => (Guid?)c.List.BoardId)
            .SingleOrDefaultAsync(cancellation);
    }

    /// <summary>
    /// Starts a transaction and locks the board row, so that concurrent changes to one board
    /// (in particular to the order of lists and cards) happen one after the other.
    /// </summary>
    public static async Task<IDbContextTransaction> LockBoardAsync(this AppDbContext db, Guid boardId, CancellationToken cancellation)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellation);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellation);
        return transaction;
    }
}

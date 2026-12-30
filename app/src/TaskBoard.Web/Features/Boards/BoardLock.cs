using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

/// <summary>
/// A transaction holding the board's row lock. Every change to a board's lists, cards, labels or
/// members runs inside one, so that two requests cannot interleave: a card cannot slip into a list
/// while it is being removed, and positions stay contiguous.
/// </summary>
internal sealed class BoardLock(IDbContextTransaction transaction, BoardRole role) : IAsyncDisposable
{
    public BoardRole Role => role;

    public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

    /// <summary>Rolls back unless committed.</summary>
    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}

internal static class BoardLocking
{
    /// <returns>Null when there is no such board for this user, which the caller answers with 404.</returns>
    public static async Task<BoardLock?> LockBoardAsync(
        this BoardDbContext db, Guid boardId, Guid userId, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellationToken);

        // Read membership after taking the lock, so it cannot change under this request.
        var role = await db.Boards
            .VisibleTo(userId)
            .Where(b => b.Id == boardId)
            .SelectMany(b => b.Members)
            .Where(m => m.UserId == userId)
            .Select(m => (BoardRole?)m.Role)
            .SingleOrDefaultAsync(cancellationToken);

        if (role is null)
        {
            await transaction.DisposeAsync();
            return null;
        }

        return new BoardLock(transaction, role.Value);
    }
}

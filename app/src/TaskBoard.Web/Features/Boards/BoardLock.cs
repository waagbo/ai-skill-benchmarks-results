using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Boards;

public static class BoardLock
{
    /// <summary>
    /// Makes one change to a Board, in a transaction. Changes to a Board take turns, as one may depend on what is
    /// already there, such as whether a name is free or what the order is. Membership is checked again when the turn
    /// comes, as the User may have been removed, or the Board deleted, while the request waited for it.
    /// </summary>
    /// <param name="change">
    /// Reads what it depends on and changes tracked entities, without saving them. Returns a failure from
    /// <c>Problems</c> to change nothing, or null.
    /// </param>
    /// <returns>The failure, or null once the change is saved.</returns>
    public static async Task<IResult?> ChangeBoardAsync(
        this AppDbContext database, BoardAccess access, Func<Task<IResult?>> change,
        CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        // Deleting a Board updates this row, so that takes its turn too.
        await database.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Boards" WHERE "Id" = {access.BoardId} FOR NO KEY UPDATE""", cancellationToken);
        if (await database.RoleOnBoardAsync(access.BoardId, access.UserId, cancellationToken) is null)
        {
            return Problems.NotFound();
        }

        if (await change() is { } refusal)
        {
            return refusal;
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }
}

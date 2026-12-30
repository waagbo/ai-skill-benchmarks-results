using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Comments;

internal static class DeleteComment
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult>> HandleAsync(
        Guid commentId, ClaimsPrincipal user, BoardDbContext db, TimeProvider time, CancellationToken ct)
    {
        var userId = user.UserId();
        // Only comments the user can see: not deleted, on a card that is on a board of theirs.
        var cards = db.Cards.VisibleTo(userId).Where(c => c.ArchivedAt == null);
        var mine = db.Comments.Where(c => c.Id == commentId && c.DeletedAt == null && cards.Any(card => card.Id == c.CardId));
        var board = await mine.SelectMany(c => cards.Where(card => card.Id == c.CardId)).Select(c => (Guid?)c.BoardId).SingleOrDefaultAsync(ct);
        if (board is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, userId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanEdit(role))
        {
            return TypedResults.Forbid();
        }

        var comment = await mine.SingleOrDefaultAsync(ct);
        if (comment is null)
        {
            return TypedResults.NotFound(); // deleted or archived while we waited
        }

        if (!BoardPermissions.CanDeleteComment(role, comment.AuthorId == userId))
        {
            return TypedResults.Forbid();
        }

        // Hidden, not removed.
        comment.DeletedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

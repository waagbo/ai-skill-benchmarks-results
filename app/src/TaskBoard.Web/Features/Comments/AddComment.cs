using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Comments;

internal static class AddComment
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem>> HandleAsync(
        Guid cardId, AddCommentRequest request, ClaimsPrincipal user, BoardDbContext db, TimeProvider time, CancellationToken ct)
    {
        var userId = user.UserId();
        var cards = db.Cards.VisibleTo(userId).Where(c => c.Id == cardId);
        if (await cards.Select(c => (Guid?)c.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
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

        if (!await cards.AnyAsync(c => c.ArchivedAt == null, ct))
        {
            return TypedResults.NotFound(); // archived: nobody sees it, so nobody comments on it
        }

        if (CommentRules.Clean(request.Text) is not { } text)
        {
            return Requests.Invalid(nameof(request.Text), $"Enter a comment of 1 to {Limits.Comment} characters.");
        }

        // The card itself is not touched: a comment never makes another person's save out of date.
        db.Comments.Add(new Comment { CardId = cardId, AuthorId = userId, Text = text, CreatedAt = time.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

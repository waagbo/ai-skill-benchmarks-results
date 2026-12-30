using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Comments;

internal static class ListComments
{
    public static async Task<Results<Ok<CommentDto[]>, NotFound>> HandleAsync(
        Guid cardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        var board = await db.Cards.VisibleTo(userId)
            .Where(c => c.Id == cardId && c.ArchivedAt == null)
            .Select(c => (Guid?)c.BoardId)
            .SingleOrDefaultAsync(ct);
        if (board is not { } boardId || await db.RoleOnAsync(boardId, userId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        var comments = await db.Comments
            .Where(c => c.CardId == cardId && c.DeletedAt == null)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.AuthorId, c.Author.DisplayName, c.Text, c.CreatedAt })
            .ToListAsync(ct);
        return TypedResults.Ok(comments
            .Select(c => new CommentDto(
                c.Id, c.DisplayName, c.Text, c.CreatedAt, BoardPermissions.CanDeleteComment(role, c.AuthorId == userId)))
            .ToArray());
    }
}

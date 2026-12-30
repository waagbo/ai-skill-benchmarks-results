using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Auth;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

public sealed class CommentEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        var comments = api.MapBoard().MapGroup("/cards/{cardId:guid}/comments");
        comments.MapGet("", GetComments);
        comments.MapPost("", AddComment);
        comments.MapDelete("/{commentId:guid}", DeleteComment);
    }

    private static async Task<IResult> GetComments(Guid boardId, Guid cardId, AppDbContext db)
    {
        if (!await db.CardsOf(boardId).AnyAsync(c => c.Id == cardId))
            return Results.NotFound();

        return Results.Ok(await ToDtos(db.CommentsOf(cardId)).ToListAsync());
    }

    /// <summary>Stores the Comment at once. The Card's version stays, so no Save is refused because of it.</summary>
    private static async Task<IResult> AddComment(
        Guid boardId, Guid cardId, AddCommentRequest request, HttpContext http, AppDbContext db)
    {
        var text = request.Text.Trim();
        if (text.Length == 0)
            return Refuse.BadRequest("Enter a comment.");
        if (text.Length > AddCommentRequest.TextMaxLength)
            return Refuse.BadRequest($"A comment has at most {AddCommentRequest.TextMaxLength} characters.");

        if (!await db.CardsOf(boardId).AnyAsync(c => c.Id == cardId))
            return Results.NotFound();

        var comment = new Comment
        {
            CardId = cardId,
            AuthorId = http.User.GetUserId(),
            Text = text,
            WrittenAt = DateTimeOffset.UtcNow,
        };
        db.Comments.Add(comment);
        await db.SaveChangesAsync();

        return Results.Created(
            $"/api/boards/{boardId}/cards/{cardId}/comments",
            await ToDtos(db.Comments.Where(c => c.Id == comment.Id)).SingleAsync());
    }

    /// <summary>
    /// Makes it a Deleted comment, which is kept but no longer read or counted (ADR-0001). The Card's version stays,
    /// as when a Comment is added.
    /// </summary>
    private static async Task<IResult> DeleteComment(
        Guid boardId, Guid cardId, Guid commentId, HttpContext http, AppDbContext db)
    {
        if (!await db.CardsOf(boardId).AnyAsync(c => c.Id == cardId))
            return Results.NotFound();
        var comment = await db.CommentsOf(cardId).SingleOrDefaultAsync(c => c.Id == commentId);
        if (comment is null)
            return Results.NotFound();
        if (!BoardPermissions.CanDeleteComment(http.GetBoardRole(), comment.AuthorId == http.User.GetUserId()))
            return Refuse.Forbidden("Only the Owner can delete the comment of someone else.");

        comment.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static IQueryable<CommentDto> ToDtos(IQueryable<Comment> comments) =>
        comments.Select(c => new CommentDto(c.Id, c.AuthorId, c.Author.DisplayName, c.Text, c.WrittenAt));
}

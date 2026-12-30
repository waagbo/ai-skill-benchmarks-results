using System.Security.Claims;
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
        var board = api.MapBoard();
        board.MapGet("/cards/{cardId:guid}/comments", ListComments);
        board.MapPost("/cards/{cardId:guid}/comments", AddComment);
        board.MapDelete("/cards/{cardId:guid}/comments/{commentId:guid}", DeleteComment);
    }

    private static async Task<IResult> ListComments(Guid boardId, Guid cardId, AppDbContext db)
    {
        if (!await db.CardsOf(boardId).AnyAsync(c => c.Id == cardId))
            return Results.NotFound();

        return Results.Ok(await ToDtos(db.CommentsOf(cardId)).ToListAsync());
    }

    /// <summary>
    /// The Card stays as it is, its version included: a Comment overwrites nothing, so it may be written from a dialog
    /// that is out of date, and does not make one so.
    /// </summary>
    private static async Task<IResult> AddComment(
        Guid boardId, Guid cardId, AddCommentRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (!await db.CardsOf(boardId).AnyAsync(c => c.Id == cardId))
            return Results.NotFound();

        var text = request.Text.Trim();
        if (text.Length == 0)
            return Refuse.BadRequest("Enter a comment.");
        if (text.Length > AddCommentRequest.TextMaxLength)
            return Refuse.BadRequest($"A comment has at most {AddCommentRequest.TextMaxLength} characters.");

        var comment = new Comment
        {
            CardId = cardId,
            AuthorId = principal.GetUserId(),
            Text = text,
            WrittenAt = DateTimeOffset.UtcNow,
        };
        db.Comments.Add(comment);
        await db.SaveChangesAsync();
        return Results.Created(
            $"/api/boards/{boardId}/cards/{cardId}/comments/{comment.Id}",
            // Read back, so that it is what every later read gives: the database keeps less of the time than .NET.
            await ToDtos(db.Comments.Where(c => c.Id == comment.Id)).SingleAsync());
    }

    /// <summary>
    /// Makes it a Deleted comment (ADR-0001), which leaves the Card as it is, its version included. One that is deleted
    /// already stays as it is, and counts as done.
    /// </summary>
    private static async Task<IResult> DeleteComment(
        Guid boardId, Guid cardId, Guid commentId, ClaimsPrincipal principal, HttpContext http, AppDbContext db)
    {
        if (!await db.CardsOf(boardId).AnyAsync(c => c.Id == cardId))
            return Results.NotFound();

        var comment = await db.Comments.SingleOrDefaultAsync(c => c.Id == commentId && c.CardId == cardId);
        if (comment is null)
            return Results.NotFound();
        if (!BoardPermissions.CanDeleteComment(http.GetBoardRole(), principal.GetUserId(), comment.AuthorId))
            return Refuse.Forbidden("Only its author or the board's owner can delete a comment.");

        comment.DeletedAt ??= DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static IQueryable<CommentDto> ToDtos(IQueryable<Comment> comments) => comments.Select(c => new CommentDto
    {
        Id = c.Id,
        AuthorId = c.AuthorId,
        AuthorName = c.Author.DisplayName,
        Text = c.Text,
        WrittenAt = c.WrittenAt,
    });
}

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

public static class CommentEndpoints
{
    public static void MapCommentEndpoints(this RouteGroupBuilder api)
    {
        var comments = api.MapGroup("/boards/{boardId:guid}/cards/{cardId:guid}/comments");
        comments.MapPost("/", AddAsync);
        comments.MapDelete("/{commentId:guid}", DeleteAsync);
    }

    // A comment leaves the card's version and placement alone, so it never stands in the way of a save or a drag.
    private static Task<IResult> AddAsync(
        Guid boardId,
        Guid cardId,
        CreateCommentRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider time,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            if (TextRules.CheckComment(request.Text) is { } problem)
            {
                return Problems.Invalid(problem);
            }

            var card = await db.Cards.SingleOrDefaultAsync(
                c => c.Id == cardId && c.BoardId == boardId, cancellation);
            if (card is null)
            {
                return CardEndpoints.CardNotFound();
            }

            if (card.ArchivedAt is not null)
            {
                return Archived();
            }

            var comment = new Comment
            {
                Id = Guid.CreateVersion7(),
                CardId = cardId,
                AuthorId = user.UserId(),
                Text = request.Text.Trim(),
                CreatedAt = time.GetUtcNow(),
            };
            db.Comments.Add(comment);
            return Results.Created((string?)null, new CreatedDto(comment.Id));
        }, cancellation);

    // A deleted comment stays in the database.
    private static Task<IResult> DeleteAsync(
        Guid boardId,
        Guid cardId,
        Guid commentId,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider time,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async board =>
        {
            var comment = await db.Comments.Include(c => c.Card).SingleOrDefaultAsync(
                c => c.Id == commentId && c.CardId == cardId && c.Card!.BoardId == boardId, cancellation);
            if (comment is null)
            {
                return Refusals.NotFound("This comment does not exist.");
            }

            // Two people who delete the same comment both get what they asked for.
            if (comment.DeletedAt is not null)
            {
                return Results.NoContent();
            }

            if (board.OwnerId != user.UserId() && comment.AuthorId != user.UserId())
            {
                return Problems.Of(StatusCodes.Status403Forbidden, ErrorCodes.NotYourComment,
                    "Only the owner of the board can delete the comments of others.");
            }

            if (comment.Card!.ArchivedAt is not null)
            {
                return Archived();
            }

            comment.DeletedAt = time.GetUtcNow();
            return Results.NoContent();
        }, cancellation);

    private static IResult Archived() => Refusals.Conflict(
        ErrorCodes.CardArchived, "This card was removed. Its comments can only be read.");

    /// <summary>The comments of a card as one of its readers sees them, oldest first.</summary>
    public static Task<List<CommentDto>> OfAsync(
        AppDbContext db, Guid cardId, Guid readerId, CancellationToken cancellation) =>
        db.Comments
            .Where(c => c.CardId == cardId && c.DeletedAt == null)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new CommentDto(
                c.Id, c.Text, c.Author!.DisplayName, c.Author.Color, c.CreatedAt, c.AuthorId == readerId))
            .ToListAsync(cancellation);
}

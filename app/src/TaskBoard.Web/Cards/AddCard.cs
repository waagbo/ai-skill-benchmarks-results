using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class AddCard
{
    public static async Task<Results<Created<CardDto>, NotFound, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid listId, CreateCardRequest request,
        ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        if (TextRules.Required(request.Title, TextLimits.CardTitle) is not { } title)
            return Problems.Invalid($"A card needs a title of at most {TextLimits.CardTitle} characters.");

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId && l.RemovedAt == null, ct))
            return TypedResults.NotFound();

        var positions = await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null)
            .Select(c => c.Position).ToListAsync(ct);
        var card = new Card
        {
            Id = Guid.CreateVersion7(),
            BoardId = boardId,
            ListId = listId,
            Title = title,
            Position = Ordering.NextPosition(positions),
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Created($"/api/boards/{boardId}/cards/{card.Id}", card.ToDto());
    }
}

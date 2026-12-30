using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Cards;

internal static class AddCard
{
    public static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid listId, AddCardRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Title, Limits.CardTitle) is not { } title)
        {
            return Requests.Invalid(nameof(request.Title), $"Enter a card title of 1 to {Limits.CardTitle} characters.");
        }

        var lists = db.Lists.VisibleTo(user.UserId()).Where(l => l.Id == listId);
        if (await lists.Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (!await lists.AnyAsync(ct))
        {
            return TypedResults.NotFound(); // removed while we waited
        }

        var last = await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position, ct);
        db.Cards.Add(new Card { BoardId = boardId, ListId = listId, Title = title, Position = (last ?? -1) + 1 });
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}

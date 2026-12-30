using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

internal static class GetCard
{
    public static async Task<Results<Ok<CardDetail>, NotFound>> HandleAsync(
        Guid cardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var card = await db.Cards
            .VisibleTo(user.UserId())
            .Where(c => c.Id == cardId && c.ArchivedAt == null)
            .Select(c => new CardDetail(
                c.Id, c.ListId, c.Title, c.Description, c.DueDate, c.Version,
                c.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done)).ToArray(),
                c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToArray(),
                c.Assignees.OrderBy(a => a.Position).Select(a => a.UserId).ToArray()))
            .SingleOrDefaultAsync(ct);

        return card is null ? TypedResults.NotFound() : TypedResults.Ok(card);
    }
}

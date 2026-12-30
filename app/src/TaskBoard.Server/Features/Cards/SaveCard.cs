using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class SaveCard
{
    // Takes part in the board's order, because it can move the card. That also makes saves of one board run one
    // at a time, which is what makes comparing versions safe.
    public static Task<IResult> HandleAsync(
        Guid boardId, Guid cardId, SaveCardRequest request,
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            var card = await db.FindCardAsync(boardId, cardId, cancel);
            if (card is null)
            {
                return Results.NotFound();
            }

            // Archiving raises the version too, so a card archived meanwhile is a conflict, not "not found".
            if (card.IsArchived || card.Version != request.Version)
            {
                return Results.Conflict();
            }

            // Nothing is stored before SaveChangesAsync, so returning early from any step changes nothing.
            if (!NameRules.IsValid(request.Title))
            {
                return Results.BadRequest();
            }

            card.Title = request.Title.Trim();
            card.Description = request.Description ?? "";
            card.DueDate = request.DueDate;

            if (request.ListId != card.ListId)
            {
                var target = await db.Lists.SingleOrDefaultAsync(
                    list => list.Id == request.ListId && list.BoardId == boardId, cancel);
                if (target is null)
                {
                    return Results.BadRequest();
                }

                if (target.IsRemoved)
                {
                    return Results.Conflict();
                }

                card.Position = await db.BottomOfListAsync(target.Id, cancel);
                card.ListId = target.Id;
            }

            if (!await db.TrySetLabelsAsync(boardId, card, request.LabelIds, cancel))
            {
                return Results.BadRequest();
            }

            if (!await db.TrySetAssigneesAsync(boardId, card, request.AssigneeIds, cancel))
            {
                return Results.BadRequest();
            }

            if (!await db.TryChangeChecklistAsync(card.Id, request.Checklist, cancel))
            {
                return Results.BadRequest();
            }

            // Saving what is already stored is not a change.
            if (db.ChangeTracker.HasChanges())
            {
                card.RaiseVersion();
            }

            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);
}

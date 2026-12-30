using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class AddCard
{
    public static Task<IResult> HandleAsync(
        Guid boardId, AddCardRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            if (!NameRules.IsValid(request.Title))
            {
                return Results.BadRequest();
            }

            if (!await db.Lists.AnyAsync(
                    list => list.Id == request.ListId && list.BoardId == boardId && !list.IsRemoved, cancel))
            {
                return Results.NotFound();
            }

            var card = new Card
            {
                Id = Guid.CreateVersion7(),
                ListId = request.ListId,
                Title = request.Title.Trim(),
                Position = await db.BottomOfListAsync(request.ListId, cancel),
            };
            db.Cards.Add(card);
            await db.SaveChangesAsync(cancel);

            return Results.Created(ApiRoutes.CardById(boardId, card.Id), null);
        }, cancel);
}

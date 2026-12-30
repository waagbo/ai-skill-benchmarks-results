using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>Dragging a Card.</summary>
public static class MoveCard
{
    public static void MapCardMoveEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapBoardGroup().MapPost("cards/{cardId:guid}/move", Move);

    private static async Task<IResult> Move(Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Moves on one Board wait for each other, so that two do not get the same rank. The Card is
        // locked before it is read, so that a Save going on meanwhile is waited for and not refused.
        await db.LockBoardAsync(boardId);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Card" WHERE "Id" = {cardId} FOR NO KEY UPDATE""");

        if (await db.FindCardAsync(boardId, cardId) is not { } card)
            return Results.NotFound();
        if (CardConflicts.DragRefusal(request, card.IsArchived, card.ListId, card.Rank) is { } refusal)
            return Refused(refusal);
        if (!await db.HoldListAsync(boardId, request.ListId))
            return Refused("That list is no longer on this board.");
        if (request.BeforeCardId == card.Id)
            return Results.NoContent();

        var cards = await db.Set<Card>()
            .Where(c => c.ListId == request.ListId && !c.IsArchived)
            .OrderBy(c => c.Rank).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.Rank })
            .ToListAsync();
        var from = cards.FindIndex(c => c.Id == card.Id);
        if (from >= 0)
            cards.RemoveAt(from);

        // A Card to drop in front of that has left the List or been archived meanwhile means the bottom.
        var index = cards.FindIndex(c => c.Id == request.BeforeCardId);
        if (index < 0)
            index = cards.Count;
        if (index == from)
            return Results.NoContent();

        // The Cards behind may need new ranks to make room. Their order is unchanged, so no Changed() for them.
        var placement = CardPlacement.At([.. cards.Select(c => c.Rank)], index);
        for (var i = 0; i < placement.Following.Count; i++)
        {
            var (id, rank) = (cards[index + i].Id, placement.Following[i]);
            await db.Set<Card>().Where(c => c.Id == id).ExecuteUpdateAsync(set => set.SetProperty(c => c.Rank, rank));
        }

        card.ListId = request.ListId;
        card.Rank = placement.Rank;
        card.Changed();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();

        static IResult Refused(string reason) => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: reason);
    }
}

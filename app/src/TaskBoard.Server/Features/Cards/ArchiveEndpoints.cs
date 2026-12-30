using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

public static class ArchiveEndpoints
{
    public static void MapArchiveEndpoints(this IEndpointRouteBuilder routes)
    {
        var cards = routes.MapBoardGroup().MapGroup("/cards");
        cards.MapGet("/archived", ListArchived);
        cards.MapPost("/{cardId:guid}/archive", Archive);
        cards.MapPost("/{cardId:guid}/restore", Restore);
    }

    private static async Task<IResult> ListArchived(Guid boardId, AppDbContext db) =>
        Results.Ok(await (
            from card in db.Set<Card>()
            join list in db.Set<BoardList>() on card.ListId equals list.Id
            where list.BoardId == boardId && card.IsArchived
            orderby card.Title, card.Id
            select new ArchivedCard(card.Id, card.Title, list.Name, list.IsRemoved)).ToListAsync());

    private static Task<IResult> Archive(Guid boardId, Guid cardId, AppDbContext db) =>
        Apply(db, boardId, cardId, card =>
        {
            if (!card.IsArchived)
                card.Archive();
            return Task.FromResult<IResult?>(null);
        });

    /// <summary>To the bottom of its old List, or of the chosen one when the old List has been removed.</summary>
    private static async Task<IResult> Restore(Guid boardId, Guid cardId, HttpRequest http, AppDbContext db)
    {
        // Read by hand: a body parameter, even an optional one, would stop a request without a body matching.
        var request = http.HasJsonContentType() ? await http.ReadFromJsonAsync<RestoreCardRequest>() : null;

        return await Apply(db, boardId, cardId, async card =>
        {
            if (!card.IsArchived)
                return null;

            if (!await db.HoldListAsync(boardId, card.ListId))
            {
                if (request?.ListId is not { } chosen)
                    return Refused("The list this card was in has been removed. Choose another list.");
                if (!await db.HoldListAsync(boardId, chosen))
                    return Refused("That list is no longer on this board.");
                card.ListId = chosen;
            }

            card.Rank = await db.BottomRankAsync(card.ListId);
            card.Restore();
            return null;

            static IResult Refused(string reason) => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: reason);
        });
    }

    /// <summary>
    /// Archiving and restoring do not depend on the version the Member saw, so a change in between is no
    /// reason to refuse them: the Card is read again and <paramref name="change"/> applied to that.
    /// </summary>
    /// <param name="change">Returns why it cannot be applied, or null.</param>
    private static async Task<IResult> Apply(AppDbContext db, Guid boardId, Guid cardId, Func<Card, Task<IResult?>> change)
    {
        while (true)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (await db.FindCardAsync(boardId, cardId) is not { } card)
                return Results.NotFound();

            if (await change(card) is { } refusal)
                return refusal;
            try
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return Results.NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
            }
        }
    }
}

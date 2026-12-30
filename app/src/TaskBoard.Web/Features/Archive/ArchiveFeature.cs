using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Lists;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Archive;

/// <summary>Removing Cards from a Board, listing the Archived cards and restoring them.</summary>
public sealed class ArchiveFeature : IFeature
{
    public void MapEndpoints(RouteGroupBuilder api)
    {
        var cards = api.MapBoardGroup().MapGroup("/cards");
        cards.MapGet("/archived", ListAsync);
        cards.MapPost("/{cardId:guid}/archive", ArchiveAsync);
        cards.MapPost("/{cardId:guid}/restore", RestoreAsync);
    }

    private static async Task<IResult> ListAsync(
        Guid boardId, AppDbContext database, CancellationToken cancellationToken) =>
        Results.Ok(await database.Cards
            .AllOfBoard(boardId).Where(card => card.IsArchived)
            .OrderBy(card => card.Title).ThenBy(card => card.Id)
            .Select(card => new ArchivedCard(card.Id, card.Title, card.ListId, card.List.Name, card.List.IsRemoved))
            .ToListAsync(cancellationToken));

    private static async Task<IResult> ArchiveAsync(
        Guid boardId, Guid cardId, HttpContext context, AppDbContext database, CancellationToken cancellationToken)
    {
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var card = await database.Cards.OfBoard(boardId)
                .SingleOrDefaultAsync(other => other.Id == cardId, cancellationToken);
            if (card is null)
            {
                return Problems.NotFound();
            }

            card.IsArchived = true;
            card.Version++;
            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }

    private static async Task<IResult> RestoreAsync(
        Guid boardId, Guid cardId, RestoreCardRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken)
    {
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var card = await database.Cards.AllOfBoard(boardId)
                .SingleOrDefaultAsync(other => other.Id == cardId && other.IsArchived, cancellationToken);
            if (card is null)
            {
                return Problems.NotFound();
            }

            var lists = await database.Lists.OfBoard(boardId).Select(list => list.Id).ToListAsync(cancellationToken);
            if (!lists.Contains(card.ListId))
            {
                if (request.ListId is not { } picked)
                {
                    return Problems.Conflict("Its old List has been removed. Pick another List.");
                }

                if (!lists.Contains(picked))
                {
                    return Problems.NotFound();
                }

                card.ListId = picked;
            }

            card.Position = await database.Cards.BottomOfListAsync(card.ListId, cancellationToken);
            card.IsArchived = false;
            card.Version++;
            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }
}

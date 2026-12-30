using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Lists;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Cards;

public sealed class CardsFeature : IFeature
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<ISeedStep, CardsSeed>();
        services.AddScoped<IBoardViewPart, CardsBoardViewPart>();
        services.AddScoped<CardReader>();
    }

    public void MapEndpoints(RouteGroupBuilder api)
    {
        var cards = api.MapBoardGroup().MapGroup("/cards");
        cards.MapPost("/", AddAsync);
        cards.MapGet("/{cardId:guid}", GetAsync);
        cards.MapPut("/{cardId:guid}", SaveAsync);
        cards.MapPost("/{cardId:guid}/move", MoveAsync);
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, AddCardRequest request, HttpContext context, AppDbContext database, CardReader reader,
        CancellationToken cancellationToken)
    {
        if (Names.Problem(request.Title, "title") is { } problem)
        {
            return Problems.Invalid(problem);
        }

        Card card = null!;
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            if (!await database.Lists.OfBoard(boardId).AnyAsync(list => list.Id == request.ListId, cancellationToken))
            {
                return Problems.NotFound();
            }

            card = new Card
            {
                ListId = request.ListId,
                Title = request.Title.Trim(),
                Position = await database.Cards.BottomOfListAsync(request.ListId, cancellationToken),
            };
            database.Cards.Add(card);
            return null;
        }, cancellationToken);
        if (refusal is not null)
        {
            return refusal;
        }

        var added = await reader.ReadAsync(database.Cards.Where(other => other.Id == card.Id), cancellationToken);
        return Results.Created($"/api/boards/{boardId}/cards/{card.Id}", added.Single());
    }

    private static async Task<IResult> GetAsync(
        Guid boardId, Guid cardId, AppDbContext database, CardReader reader, CancellationToken cancellationToken)
    {
        var found = await reader.ReadAsync(
            database.Cards.OfBoard(boardId).Where(card => card.Id == cardId), cancellationToken);
        return found.Count == 0 ? Problems.NotFound() : Results.Ok(found[0]);
    }

    // No version comes with it: a drag moves the Card as it now is.
    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid cardId, MoveCardRequest request, HttpContext context, AppDbContext database,
        CancellationToken cancellationToken)
    {
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var card = await database.Cards.OfBoard(boardId)
                .SingleOrDefaultAsync(other => other.Id == cardId, cancellationToken);
            if (card is null
                || !await database.Lists.OfBoard(boardId)
                    .AnyAsync(list => list.Id == request.ListId, cancellationToken))
            {
                return Problems.NotFound();
            }

            var inTargetList = await database.Cards.OfBoard(boardId)
                .Where(other => other.ListId == request.ListId)
                .ToListAsync(cancellationToken);
            var order = CardOrder.Move(inTargetList.Select(other => other.Id).ToList(), card.Id, request.BeforeCardId);
            if (order is null)
            {
                return Problems.Conflict("The Card you dropped this one above has left that List.");
            }

            var byId = inTargetList.Append(card).DistinctBy(other => other.Id).ToDictionary(other => other.Id);
            foreach (var (position, id) in order.Index())
            {
                byId[id].Position = position;
            }

            card.ListId = request.ListId;
            card.Version++;
            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }

    // The whole Card comes back, as it was opened and then edited. Everything is saved or nothing is.
    private static async Task<IResult> SaveAsync(
        Guid boardId, Guid cardId, CardData draft, HttpContext context, AppDbContext database,
        IEnumerable<ICardPart> parts, CancellationToken cancellationToken)
    {
        draft.Description ??= "";
        if ((Names.Problem(draft.Title, "title") ?? Descriptions.Problem(draft.Description)) is { } problem)
        {
            return Problems.Invalid(problem);
        }

        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var card = await database.Cards.OfBoard(boardId)
                .SingleOrDefaultAsync(other => other.Id == cardId, cancellationToken);
            if (card is null)
            {
                return Problems.NotFound();
            }

            if (card.Version != draft.Version)
            {
                return Problems.Conflict("Someone else changed this Card since you opened it.");
            }

            if (draft.ListId != card.ListId)
            {
                if (!await database.Lists.OfBoard(boardId).AnyAsync(list => list.Id == draft.ListId, cancellationToken))
                {
                    return Problems.NotFound();
                }

                card.Position = await database.Cards.BottomOfListAsync(draft.ListId, cancellationToken);
                card.ListId = draft.ListId;
            }

            card.Title = draft.Title.Trim();
            card.Description = draft.Description;
            card.Version++;
            foreach (var part in parts)
            {
                if (await part.SaveAsync(boardId, card, draft, cancellationToken) is { } refused)
                {
                    return refused;
                }
            }

            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }
}

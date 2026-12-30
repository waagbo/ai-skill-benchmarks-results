using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

public sealed class CardEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        var cards = api.MapBoard().MapGroup("/cards");
        cards.MapPost("", CreateAsync);
        cards.MapGet("/{cardId:guid}", ReadAsync);
        cards.MapPut("/{cardId:guid}", SaveAsync);
        cards.MapPost("/{cardId:guid}/move", MoveAsync);
    }

    private static async Task<IResult> CreateAsync(Guid boardId, CreateCardRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        var title = request.Title?.Trim() ?? "";
        if (title.Length is 0 or > CardFields.MaxTitleLength)
        {
            return InvalidTitle();
        }

        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        if (!await HasListAsync(database, boardId, request.ListId, cancellationToken))
        {
            return Results.NotFound();
        }

        var card = new Card { ListId = request.ListId, Title = title, Position = await database.BottomOfAsync(request.ListId, cancellationToken) };
        database.Cards.Add(card);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Created((string?)null, new CardSummary { Id = card.Id, ListId = card.ListId, Title = card.Title });
    }

    private static async Task<IResult> ReadAsync(Guid boardId, Guid cardId, AppDbContext database, CancellationToken cancellationToken)
    {
        var card = await database.FindCardAsync(boardId, cardId, cancellationToken);
        if (card is null || card.Archived)
        {
            return Results.NotFound();
        }

        var fields = new CardFields { ListId = card.ListId, Title = card.Title, Description = card.Description };
        foreach (var part in CardQueries.Parts)
        {
            await part.ReadAsync(database, card, fields, cancellationToken);
        }

        return Results.Ok(new CardDetail(card.Id, card.Version, fields));
    }

    private static async Task<IResult> SaveAsync(Guid boardId, Guid cardId, SaveCardRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var card = await database.FindCardAsync(boardId, cardId, cancellationToken);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (CardVersion.IsStale(request.Version, card.Version, card.Archived))
        {
            return Results.Problem("This card has changed since you opened it.", statusCode: StatusCodes.Status409Conflict);
        }

        var fields = request.Fields;
        var title = fields?.Title?.Trim() ?? "";
        if (fields is null || title.Length is 0 or > CardFields.MaxTitleLength)
        {
            return InvalidTitle();
        }

        // Browsers differ in the line breaks they send; a Save without edits must not look like one.
        var description = (fields.Description ?? "").ReplaceLineEndings("\n");
        if (description.Length > CardFields.MaxDescriptionLength)
        {
            return Invalid($"A description can have at most {CardFields.MaxDescriptionLength} characters.");
        }

        card.Title = title;
        card.Description = description;
        foreach (var part in CardQueries.Parts)
        {
            if (await part.SaveAsync(database, boardId, card, fields, cancellationToken) is { } refusal)
            {
                return Invalid(refusal);
            }
        }

        var edited = database.ChangeTracker.HasChanges();
        if (fields.ListId != card.ListId)
        {
            if (!await HasListAsync(database, boardId, fields.ListId, cancellationToken))
            {
                return Invalid("That list is no longer on the board.");
            }

            // The move moves the version on by itself.
            await database.MoveCardAsync(card, fields.ListId, null, false, cancellationToken);
        }
        else if (edited)
        {
            card.Version++;
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveAsync(Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var card = await database.FindCardAsync(boardId, cardId, cancellationToken);
        if (card is null || card.Archived || !await HasListAsync(database, boardId, request.ListId, cancellationToken))
        {
            return Results.NotFound();
        }

        await database.MoveCardAsync(card, request.ListId, request.TargetCardId, request.Below, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static Task<bool> HasListAsync(AppDbContext database, Guid boardId, Guid listId, CancellationToken cancellationToken) =>
        database.ListsOf(boardId).AnyAsync(list => list.Id == listId, cancellationToken);

    private static IResult InvalidTitle() => Invalid($"A card needs a title of at most {CardFields.MaxTitleLength} characters.");

    private static IResult Invalid(string message) => Results.Problem(message, statusCode: StatusCodes.Status400BadRequest);
}

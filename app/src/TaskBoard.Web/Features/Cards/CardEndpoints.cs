using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

public static class CardEndpoints
{
    public const int TitleLength = 200;
    public const int DescriptionLength = 10_000;

    /// <param name="board">The group behind the membership check.</param>
    public static void MapCards(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", AddAsync);
        board.MapPut("/cards/{cardId:guid}/position", MoveAsync);
        board.MapPut("/cards/{cardId:guid}", SaveAsync);
    }

    private static async Task<IResult> SaveAsync(
        Guid boardId, Guid cardId, SaveCardRequest request, AppDbContext db, CancellationToken ct)
    {
        var card = await db.FindCardAsync(boardId, cardId, ct);
        if (card is null)
            return Results.NotFound();
        if (card.Version != request.Version || card.ArchivedAt is not null)
            return Refuse.Conflict(CardPlacement.ChangedMessage);
        if (!await db.HasListAsync(boardId, request.ListId, ct))
            return Refuse.Conflict("That list is no longer on the board.");
        if (!Text.TryClean(request.Title, TitleLength, out var title))
            return Refuse.Invalid("Enter a title of 1 to 200 characters.");
        var description = request.Description ?? "";
        if (description.Length > DescriptionLength)
            return Refuse.Invalid("The description can be at most 10,000 characters.");

        if (await CardContents.ApplyAsync(db, boardId, card, request, ct) is { } refusal)
            return refusal;

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;

        var moved = (card.ListId != request.ListId || request.Position is not null)
            && await CardPlacement.MoveToAsync(db, card, request.ListId, request.Position, ct);

        // A save that changes nothing must not make other people's copies stale.
        if (moved || db.ChangeTracker.HasChanges())
            card.Version++;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db, CancellationToken ct)
    {
        var card = await db.FindCardAsync(boardId, cardId, ct);
        if (card is null)
            return Results.NotFound();
        if (card.Version != request.Version || card.ArchivedAt is not null)
            return Refuse.Conflict(CardPlacement.ChangedMessage);
        if (!await db.HasListAsync(boardId, request.ListId, ct))
            return Refuse.Conflict("That list is no longer on the board.");

        if (await CardPlacement.MoveAsync(db, card, request.ListId, request.BeforeCardId, ct))
            card.Version++;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, Guid listId, AddCardRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!await db.HasListAsync(boardId, listId, ct))
            return Results.NotFound();

        if (!Text.TryClean(request.Title, TitleLength, out var title))
            return Refuse.Invalid("Enter a title of 1 to 200 characters.");

        var position = await db.Cards.CountAsync(c => c.ListId == listId && c.ArchivedAt == null, ct);
        db.Cards.Add(new() { Id = Guid.CreateVersion7(), ListId = listId, Title = title, Position = position });
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}

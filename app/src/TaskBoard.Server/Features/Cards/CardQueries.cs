using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules;
using TaskBoard.Rules.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

public static class CardQueries
{
    public static readonly IReadOnlyList<ICardPart> Parts = [.. Implementations.Of<ICardPart>()];

    /// <summary>
    /// Every change to Cards, to the positions of Cards or Lists, or to who is a Member starts here, so that such
    /// changes to one Board happen one at a time. Read after this, then SaveChanges and commit.
    /// </summary>
    public static async Task<IDbContextTransaction> BeginCardChangeAsync(this AppDbContext database, Guid boardId, CancellationToken cancellationToken)
    {
        var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR NO KEY UPDATE""", cancellationToken);
        return transaction;
    }

    /// <summary>A Card of this Board, Archived or not; null if the Board has no such Card.</summary>
    public static Task<Card?> FindCardAsync(this AppDbContext database, Guid boardId, Guid cardId, CancellationToken cancellationToken) =>
        database.Cards.SingleOrDefaultAsync(card => card.Id == cardId && card.List.BoardId == boardId, cancellationToken);

    /// <summary>The Cards a List shows, in order.</summary>
    public static IQueryable<Card> CardsIn(this AppDbContext database, Guid listId) =>
        database.Cards.Where(card => card.ListId == listId && !card.Archived).OrderBy(card => card.Position).ThenBy(card => card.Id);

    /// <summary>The position below the last Card of a List.</summary>
    public static async Task<int> BottomOfAsync(this AppDbContext database, Guid listId, CancellationToken cancellationToken) =>
        Positions.After(await database.CardsIn(listId).Select(card => card.Position).ToListAsync(cancellationToken));

    /// <summary>
    /// Puts a Card directly above <paramref name="targetCardId"/> (or <paramref name="below"/> it) in a List of the same
    /// Board, or at the bottom.
    /// The caller has begun a card change and checked the List, and saves.
    /// </summary>
    public static async Task MoveCardAsync(this AppDbContext database, Card card, Guid listId, Guid? targetCardId, bool below, CancellationToken cancellationToken)
    {
        var cards = await database.CardsIn(listId).ToListAsync(cancellationToken);
        var order = CardOrder.Place([.. cards.Select(other => other.Id)], card.Id, targetCardId, below);

        card.Version = CardVersion.AfterMove(card.Version, card.ListId, listId);
        card.ListId = listId;

        var byId = cards.Where(other => other.Id != card.Id).Append(card).ToDictionary(other => other.Id);
        for (var position = 0; position < order.Count; position++)
        {
            byId[order[position]].Position = position;
        }
    }

    public static async Task<IReadOnlyList<CardSummary>> CardSummariesAsync(this AppDbContext database, Guid boardId, CancellationToken cancellationToken)
    {
        var cards = await database.Cards
            .Where(card => !card.Archived && card.List.BoardId == boardId && !card.List.Removed)
            .OrderBy(card => card.Position).ThenBy(card => card.Id)
            .Select(card => new CardSummary { Id = card.Id, ListId = card.ListId, Title = card.Title, Description = card.Description })
            .ToListAsync(cancellationToken);
        var byId = cards.ToDictionary(card => card.Id);
        foreach (var part in Parts)
        {
            await part.SummariseAsync(database, boardId, byId, cancellationToken);
        }

        return cards;
    }
}

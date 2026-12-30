using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Keeps the positions of the cards on the board in each list at 0, 1, 2, …</summary>
public static class CardPlacement
{
    public const string ChangedMessage = "Someone else changed this card.";

    public static Task<Card?> FindCardAsync(this AppDbContext db, Guid boardId, Guid cardId, CancellationToken ct) =>
        db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId, ct);

    public static Task<bool> HasListAsync(this AppDbContext db, Guid boardId, Guid listId, CancellationToken ct) =>
        db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId && l.RemovedAt == null, ct);

    public static Task<List<Card>> CardsInAsync(this AppDbContext db, Guid listId, CancellationToken ct) =>
        db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).OrderBy(c => c.Position).ToListAsync(ct);

    /// <summary>Puts the card before another one in a list. Returns false if it is there already.</summary>
    public static async Task<bool> MoveAsync(
        AppDbContext db, Card card, Guid listId, Guid? beforeCardId, CancellationToken ct)
    {
        var source = await db.CardsInAsync(card.ListId, ct);
        var target = card.ListId == listId ? source : await db.CardsInAsync(listId, ct);
        var from = (card.ListId, Index: source.IndexOf(card));

        source.Remove(card);
        Ordering.MoveBefore(target, card, target.FirstOrDefault(c => c.Id == beforeCardId));
        card.ListId = listId;

        Renumber(source);
        Renumber(target);
        return from != (listId, target.IndexOf(card));
    }

    /// <summary>Puts the card at a 1-based position in a list, or at the end without one.</summary>
    public static async Task<bool> MoveToAsync(
        AppDbContext db, Card card, Guid listId, int? position, CancellationToken ct)
    {
        var others = (await db.CardsInAsync(listId, ct)).Where(c => c.Id != card.Id).ToList();
        var index = position is { } p ? Math.Clamp(p - 1, 0, others.Count) : others.Count;
        var before = index < others.Count ? others[index].Id : (Guid?)null;
        return await MoveAsync(db, card, listId, before, ct);
    }

    public static void Renumber(List<Card> cards)
    {
        for (var i = 0; i < cards.Count; i++)
            cards[i].Position = i;
    }
}

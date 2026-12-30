using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class CardOrdering
{
    /// <summary>
    /// Puts <paramref name="card"/> at <paramref name="index"/> in a list and renumbers the cards around it.
    /// The caller holds the board lock and saves the card. Returns false if the card is already there.
    /// </summary>
    public static async Task<bool> PlaceAsync(this BoardDbContext db, Card card, Guid listId, int index, CancellationToken ct)
    {
        var current = await db.Cards.AsNoTracking()
            .Where(c => c.ListId == listId && c.ArchivedAt == null)
            .OrderBy(c => c.Position)
            .Select(c => new { c.Id, c.Position })
            .ToListAsync(ct);
        var order = Ordering.Insert(current.Select(c => c.Id).Where(id => id != card.Id), card.Id, index);
        if (card.ListId == listId && order.SequenceEqual(current.Select(c => c.Id)))
            return false;

        // The neighbours are written directly: changing their place is not a change to them, so their
        // version stays and a person editing one of them is not told that someone else changed it.
        var positions = current.ToDictionary(c => c.Id, c => c.Position);
        for (var position = 0; position < order.Count; position++)
        {
            var id = order[position];
            if (id != card.Id && positions[id] != position)
            {
                var newPosition = position;
                await db.Cards.Where(c => c.Id == id)
                    .ExecuteUpdateAsync(set => set.SetProperty(c => c.Position, newPosition), ct);
            }
        }

        card.ListId = listId;
        card.Position = order.IndexOf(card.Id);
        return true;
    }
}

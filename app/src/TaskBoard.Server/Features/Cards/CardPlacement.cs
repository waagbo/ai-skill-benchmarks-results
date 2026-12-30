using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Features.Cards;

public static class CardPlacement
{
    /// <summary>
    /// Puts a card at a position in a list and renumbers that list. The other cards keep their
    /// version: a new number is not a change to them. Call while holding the board's lock.
    /// </summary>
    public static async Task PlaceAsync(AppDbContext db, Card card, Guid listId, int index, CancellationToken ct)
    {
        var others = await db.Cards
            .Where(c => c.ListId == listId && c.ArchivedAt == null && c.Id != card.Id)
            .OrderBy(c => c.Position)
            .ToListAsync(ct);
        var ordered = Ordering.Place(others, card, index);

        card.ListId = listId;
        for (var position = 0; position < ordered.Count; position++)
            ordered[position].Position = position;
    }
}

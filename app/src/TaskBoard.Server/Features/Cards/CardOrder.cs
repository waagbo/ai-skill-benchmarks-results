using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

public static class CardOrder
{
    /// <summary>The position that puts a card below all others of the list. Needs the board change lock.</summary>
    public static async Task<int> BottomOfListAsync(this AppDbContext db, Guid listId, CancellationToken cancel) =>
        (await db.Cards.Where(card => card.ListId == listId).MaxAsync(card => (int?)card.Position, cancel) ?? -1) + 1;
}

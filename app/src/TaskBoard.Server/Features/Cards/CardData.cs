using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Ordering;

namespace TaskBoard.Server.Features.Cards;

public static class CardData
{
    /// <returns>
    /// The Card, or null when the Board has no such Card. Archived Cards are found too, see
    /// <see cref="Card.IsArchived"/>.
    /// </returns>
    public static Task<Card?> FindCardAsync(this AppDbContext db, Guid boardId, Guid cardId) =>
        db.Set<Card>().SingleOrDefaultAsync(c =>
            c.Id == cardId && db.Set<BoardList>().Any(l => l.Id == c.ListId && l.BoardId == boardId));

    /// <returns>The rank that puts a Card at the bottom of the List.</returns>
    public static async Task<string> BottomRankAsync(this AppDbContext db, Guid listId)
    {
        var last = await db.Set<Card>()
            .Where(c => c.ListId == listId)
            .OrderByDescending(c => c.Rank)
            .Select(c => c.Rank)
            .FirstOrDefaultAsync();
        return Rank.Between(last, null);
    }
}

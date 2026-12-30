using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

public static class ChecklistData
{
    /// <returns>The progress of each Card of the Board that has Checklist items.</returns>
    public static async Task<Dictionary<Guid, ChecklistProgress>> ChecklistProgressOfAsync(this AppDbContext db, Guid boardId)
    {
        var items = await db.Set<ChecklistItem>()
            .Where(i => db.Set<Card>().Any(c => c.Id == i.CardId
                && db.Set<BoardList>().Any(l => l.Id == c.ListId && l.BoardId == boardId)))
            .Select(i => new { i.CardId, i.Done })
            .ToListAsync();

        return items.GroupBy(i => i.CardId)
            .ToDictionary(card => card.Key, card => ChecklistProgress.Of([.. card.Select(i => i.Done)])!);
    }
}

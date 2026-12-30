using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Shared.Lists;

namespace TaskBoard.Server.Features.Lists;

public static class ListReads
{
    /// <summary>The Lists of a Board with their Cards, in order.</summary>
    public static async Task<IReadOnlyList<ListInfo>> ListsOfAsync(this AppDbContext db, Guid boardId)
    {
        var lists = await db.ListsOn(boardId)
            .OrderBy(l => l.Rank).ThenBy(l => l.Id)
            .ToListAsync();
        var cards = await db.CardsOfAsync(boardId);

        return [.. lists.Select(l => new ListInfo { Id = l.Id, Name = l.Name, Cards = [.. cards[l.Id]] })];
    }
}

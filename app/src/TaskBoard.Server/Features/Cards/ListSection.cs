using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>The List field. Another List puts the Card at its bottom.</summary>
public class ListSection : ICardSection
{
    public Task ReadAsync(AppDbContext db, Card card, CardFields fields)
    {
        fields.ListId = card.ListId;
        return Task.CompletedTask;
    }

    public async Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields)
    {
        if (fields.ListId == card.ListId)
            return null;
        if (!await db.HoldListAsync(boardId, fields.ListId))
            return new("listId", "That list is no longer on this board.");

        card.Rank = await db.BottomRankAsync(fields.ListId);
        card.ListId = fields.ListId;
        return null;
    }
}

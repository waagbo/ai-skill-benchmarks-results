using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Labels;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>The Labels on the Card.</summary>
public class LabelsSection : ICardSection
{
    public async Task ReadAsync(AppDbContext db, Card card, CardFields fields) =>
        fields.LabelIds = await db.Set<CardLabel>()
            .Where(c => c.CardId == card.Id)
            .OrderBy(c => c.Position)
            .Select(c => c.LabelId)
            .ToListAsync();

    public async Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields)
    {
        var wanted = (fields.LabelIds ?? []).Distinct().ToList();
        var onBoard = await db.Set<Label>().CountAsync(l => l.BoardId == boardId && wanted.Contains(l.Id));
        if (onBoard != wanted.Count)
            return new("labelIds", "That label is not on this board.");

        var links = await db.Set<CardLabel>().Where(c => c.CardId == card.Id).ToListAsync();
        db.RemoveRange(links.Where(c => !wanted.Contains(c.LabelId)));
        for (var position = 0; position < wanted.Count; position++)
        {
            if (links.SingleOrDefault(c => c.LabelId == wanted[position]) is { } link)
                link.Position = position;
            else
                db.Add(new CardLabel { CardId = card.Id, LabelId = wanted[position], Position = position });
        }

        return null;
    }
}

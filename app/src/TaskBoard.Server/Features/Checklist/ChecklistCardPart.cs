using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Checklist;

public sealed class ChecklistCardPart : ICardPart
{
    public async Task SummariseAsync(AppDbContext database, Guid boardId, IReadOnlyDictionary<Guid, CardSummary> cards, CancellationToken cancellationToken)
    {
        var ids = cards.Keys.ToList();
        var counts = await database.ChecklistItems
            .Where(item => ids.Contains(item.CardId))
            .GroupBy(item => item.CardId)
            .Select(items => new { CardId = items.Key, Done = items.Count(item => item.Done), Total = items.Count() })
            .ToListAsync(cancellationToken);
        foreach (var count in counts)
        {
            cards[count.CardId].ChecklistDone = count.Done;
            cards[count.CardId].ChecklistTotal = count.Total;
        }
    }

    public async Task ReadAsync(AppDbContext database, Card card, CardFields fields, CancellationToken cancellationToken) =>
        fields.Checklist = await database.ChecklistItems
            .Where(item => item.CardId == card.Id)
            .OrderBy(item => item.Position)
            .Select(item => new ChecklistItem { Id = item.Id, Text = item.Text, Done = item.Done })
            .ToListAsync(cancellationToken);

    public async Task<string?> SaveAsync(AppDbContext database, Guid boardId, Card card, CardFields fields, CancellationToken cancellationToken)
    {
        var stored = await database.ChecklistItems.Where(item => item.CardId == card.Id).ToDictionaryAsync(item => item.Id, cancellationToken);
        var position = 0;
        foreach (var sent in fields.Checklist ?? [])
        {
            var text = sent?.Text?.Trim() ?? "";
            if (sent is null || (sent.Id == Guid.Empty && text.Length == 0))
            {
                continue;
            }

            if (text.Length is 0 or > ChecklistItem.MaxTextLength)
            {
                return $"A checklist item needs text of at most {ChecklistItem.MaxTextLength} characters.";
            }

            if (sent.Id == Guid.Empty)
            {
                database.ChecklistItems.Add(new ChecklistItemEntity { CardId = card.Id, Text = text, Done = sent.Done, Position = position++ });
            }
            else if (stored.Remove(sent.Id, out var item))
            {
                (item.Text, item.Done, item.Position) = (text, sent.Done, position++);
            }
            else
            {
                return "That checklist item is not on this card.";
            }
        }

        // What was not sent back has been removed.
        database.ChecklistItems.RemoveRange(stored.Values);
        return null;
    }
}

using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Labels;

public sealed class LabelCardPart : ICardPart
{
    public async Task SummariseAsync(AppDbContext database, Guid boardId, IReadOnlyDictionary<Guid, CardSummary> cards, CancellationToken cancellationToken)
    {
        var carried = await database.CardLabels
            .Where(cardLabel => database.Labels.Any(label => label.Id == cardLabel.LabelId && label.BoardId == boardId))
            .OrderBy(cardLabel => cardLabel.Position)
            .ToListAsync(cancellationToken);
        foreach (var onCard in carried.GroupBy(cardLabel => cardLabel.CardId))
        {
            if (cards.TryGetValue(onCard.Key, out var card))
            {
                card.LabelIds = [.. onCard.Select(cardLabel => cardLabel.LabelId)];
            }
        }
    }

    public async Task ReadAsync(AppDbContext database, Card card, CardFields fields, CancellationToken cancellationToken) =>
        fields.LabelIds = await database.CardLabels
            .Where(cardLabel => cardLabel.CardId == card.Id)
            .OrderBy(cardLabel => cardLabel.Position)
            .Select(cardLabel => cardLabel.LabelId)
            .ToListAsync(cancellationToken);

    public async Task<string?> SaveAsync(AppDbContext database, Guid boardId, Card card, CardFields fields, CancellationToken cancellationToken)
    {
        var wanted = (fields.LabelIds ?? []).Distinct().ToList();
        var known = await database.Labels.CountAsync(label => label.BoardId == boardId && wanted.Contains(label.Id), cancellationToken);
        if (known != wanted.Count)
        {
            return "That label is not on this board.";
        }

        var carried = await database.CardLabels.Where(cardLabel => cardLabel.CardId == card.Id).ToListAsync(cancellationToken);
        database.CardLabels.RemoveRange(carried.Where(cardLabel => !wanted.Contains(cardLabel.LabelId)));
        var next = carried.Select(cardLabel => cardLabel.Position + 1).DefaultIfEmpty().Max();
        database.CardLabels.AddRange(wanted.Except(carried.Select(cardLabel => cardLabel.LabelId))
            .Select((labelId, index) => new CardLabel { CardId = card.Id, LabelId = labelId, Position = next + index }));
        return null;
    }
}

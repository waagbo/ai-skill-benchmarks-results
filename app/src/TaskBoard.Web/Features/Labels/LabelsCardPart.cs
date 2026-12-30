using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Labels;

public sealed class LabelsCardPart(AppDbContext database) : ICardPart
{
    public async Task ReadAsync(IReadOnlyList<CardData> cards, CancellationToken cancellationToken)
    {
        var cardIds = cards.Select(card => card.Id).ToList();
        var labelIds = (await database.CardLabels
                .Where(cardLabel => cardIds.Contains(cardLabel.CardId))
                .OrderBy(cardLabel => cardLabel.Position)
                .ToListAsync(cancellationToken))
            .ToLookup(cardLabel => cardLabel.CardId, cardLabel => cardLabel.LabelId);
        foreach (var card in cards)
        {
            card.LabelIds = [.. labelIds[card.Id]];
        }
    }

    // The draft's order is the order the Labels were put on: the dialog adds a ticked one at the end.
    public async Task<IResult?> SaveAsync(Guid boardId, Card card, CardData draft, CancellationToken cancellationToken)
    {
        List<Guid> wanted = [.. (draft.LabelIds ?? []).Distinct()];
        var known = await database.Labels.OfBoard(boardId).CountAsync(
            label => wanted.Contains(label.Id), cancellationToken);
        if (known != wanted.Count)
        {
            return Problems.NotFound();
        }

        var onCard = await database.CardLabels.Where(other => other.CardId == card.Id)
            .ToDictionaryAsync(other => other.LabelId, cancellationToken);
        database.CardLabels.RemoveRange(onCard.Values.Where(other => !wanted.Contains(other.LabelId)));
        for (var position = 0; position < wanted.Count; position++)
        {
            if (onCard.TryGetValue(wanted[position], out var kept))
            {
                kept.Position = position;
            }
            else
            {
                database.CardLabels.Add(
                    new CardLabel { CardId = card.Id, LabelId = wanted[position], Position = position });
            }
        }

        return null;
    }
}

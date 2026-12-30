using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

internal static class SaveCardLabels
{
    /// <summary>
    /// Makes the card carry exactly these labels, in this order. False, with nothing changed, when one of them
    /// is not a label of the board.
    /// </summary>
    public static async Task<bool> TrySetLabelsAsync(
        this AppDbContext db, Guid boardId, Card card, Guid[]? labelIds, CancellationToken cancel)
    {
        var wanted = labelIds?.Distinct().ToList();
        if (wanted is null
            || await db.Labels.CountAsync(label => label.BoardId == boardId && wanted.Contains(label.Id), cancel)
                != wanted.Count)
        {
            return false;
        }

        await db.Entry(card).Collection(c => c.Labels).LoadAsync(cancel);
        db.CardLabels.RemoveRange(card.Labels.Where(link => !wanted.Contains(link.LabelId)).ToArray());
        foreach (var (position, labelId) in wanted.Index())
        {
            var link = card.Labels.Find(l => l.LabelId == labelId);
            if (link is null)
            {
                db.CardLabels.Add(new CardLabel { CardId = card.Id, LabelId = labelId, Position = position });
            }
            else
            {
                link.Position = position;
            }
        }

        return true;
    }
}

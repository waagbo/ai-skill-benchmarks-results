using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Cards;

internal static class SaveCardAssignees
{
    /// <summary>
    /// Makes the card assigned to exactly these users. False, with nothing changed, when one of them is not a
    /// member of the board.
    /// </summary>
    public static async Task<bool> TrySetAssigneesAsync(
        this AppDbContext db, Guid boardId, Card card, Guid[]? userIds, CancellationToken cancel)
    {
        var wanted = userIds?.Distinct().ToList();
        if (wanted is null
            || await db.Memberships.CountAsync(m => m.BoardId == boardId && wanted.Contains(m.UserId), cancel)
                != wanted.Count)
        {
            return false;
        }

        await db.Entry(card).Collection(c => c.Assignees).LoadAsync(cancel);
        db.CardAssignees.RemoveRange(card.Assignees.Where(link => !wanted.Contains(link.UserId)).ToArray());
        db.CardAssignees.AddRange(wanted
            .Except(card.Assignees.Select(link => link.UserId))
            .Select(userId => new CardAssignee { CardId = card.Id, UserId = userId }));
        return true;
    }
}

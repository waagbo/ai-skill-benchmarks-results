using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Assignees;

public static class Unassignment
{
    /// <summary>
    /// Takes a User off every Card of a Board, Archived ones too, and moves those Cards' versions on. The caller has
    /// begun a card change, and saves.
    /// </summary>
    public static async Task UnassignAsync(this AppDbContext database, Guid boardId, Guid userId, CancellationToken cancellationToken)
    {
        var cards = await database.Cards
            .Where(card => card.List.BoardId == boardId && database.CardAssignees.Any(assignee => assignee.CardId == card.Id && assignee.UserId == userId))
            .ToListAsync(cancellationToken);
        foreach (var card in cards)
        {
            database.CardAssignees.Remove(new CardAssignee { CardId = card.Id, UserId = userId });
            card.Version++;
        }
    }
}

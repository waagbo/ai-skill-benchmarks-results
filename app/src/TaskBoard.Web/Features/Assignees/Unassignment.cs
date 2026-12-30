using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Features.Assignees;

public static class Unassignment
{
    /// <summary>
    /// Takes a User off every Card of a Board, however the Card or its List is marked, and raises the versions of
    /// the Cards they were on. Call in a transaction with the Board locked; the caller saves.
    /// </summary>
    public static async Task UnassignAsync(
        this AppDbContext database, Guid boardId, Guid userId, CancellationToken cancellationToken)
    {
        // Archived cards too: a restored one must not name someone who has gone.
        var cards = database.Cards.AllOfBoard(boardId);
        var assignments = await database.CardAssignees
            .Where(assignee => assignee.UserId == userId && cards.Any(card => card.Id == assignee.CardId))
            .Include(assignee => assignee.Card)
            .ToListAsync(cancellationToken);
        foreach (var assignment in assignments)
        {
            assignment.Card.Version++;
        }

        database.CardAssignees.RemoveRange(assignments);
    }
}

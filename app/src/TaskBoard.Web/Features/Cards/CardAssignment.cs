using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Features.Cards;

internal static class CardAssignment
{
    /// <summary>
    /// Makes the Card's Assignees the given Users, touching only the differences. False, with nothing
    /// changed, if one to be added is not a Member of the Board. The Card must be loaded with its Assignees.
    /// </summary>
    public static async Task<bool> TryAssignAsync(AppDbContext db, Guid boardId, Card card, IReadOnlyList<string> userIds)
    {
        var added = userIds.Except(card.Assignees.Select(a => a.Id)).ToList();
        var members = added.Count == 0
            ? []
            : await db.Memberships.Include(m => m.User).Where(m => m.BoardId == boardId && added.Contains(m.UserId)).ToListAsync();
        if (members.Count != added.Count)
        {
            return false;
        }

        card.Assignees.RemoveAll(a => !userIds.Contains(a.Id));
        foreach (var membership in members)
        {
            card.Assignees.Add(membership.User);
            // Rewrite the membership in the same transaction as the assignment. If the Member is being removed,
            // one of the two waits for the other: the save is refused, or the removal unassigns them.
            db.Entry(membership).Property(m => m.Role).IsModified = true;
        }

        return true;
    }
}

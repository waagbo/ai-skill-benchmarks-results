using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Assignees;

public sealed class AssigneesCardPart(AppDbContext database) : ICardPart
{
    public async Task ReadAsync(IReadOnlyList<CardData> cards, CancellationToken cancellationToken)
    {
        var cardIds = cards.Select(card => card.Id).ToList();
        var assigned = (await database.CardAssignees
                .Where(assignee => cardIds.Contains(assignee.CardId))
                .OrderBy(assignee => assignee.User.Name).ThenBy(assignee => assignee.UserId)
                .Select(assignee => new { assignee.CardId, assignee.UserId })
                .ToListAsync(cancellationToken))
            .ToLookup(assignee => assignee.CardId, assignee => assignee.UserId);
        foreach (var card in cards)
        {
            card.AssigneeIds = [.. assigned[card.Id]];
        }
    }

    public async Task<IResult?> SaveAsync(Guid boardId, Card card, CardData draft, CancellationToken cancellationToken)
    {
        var wanted = (draft.AssigneeIds ?? []).ToHashSet();
        // The save holds the Board lock, as removing a Member does, so these can't stop being Members before it ends.
        var members = await database.Memberships.CountAsync(
            membership => membership.BoardId == boardId && wanted.Contains(membership.UserId), cancellationToken);
        if (members != wanted.Count)
        {
            return Problems.Invalid("Only Members of the Board can be assigned to a Card.");
        }

        var assigned = await database.CardAssignees
            .Where(assignee => assignee.CardId == card.Id)
            .ToListAsync(cancellationToken);

        database.CardAssignees.RemoveRange(assigned.Where(assignee => !wanted.Contains(assignee.UserId)));
        database.CardAssignees.AddRange(wanted
            .Except(assigned.Select(assignee => assignee.UserId))
            .Select(userId => new CardAssignee { CardId = card.Id, UserId = userId }));
        return null;
    }
}

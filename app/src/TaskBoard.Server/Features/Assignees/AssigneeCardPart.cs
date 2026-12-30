using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules.Assignees;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Assignees;

public sealed class AssigneeCardPart : ICardPart
{
    public async Task SummariseAsync(AppDbContext database, Guid boardId, IReadOnlyDictionary<Guid, CardSummary> cards, CancellationToken cancellationToken)
    {
        var assignees = await database.CardAssignees
            .Where(assignee => database.Cards.Any(card => card.Id == assignee.CardId && card.List.BoardId == boardId))
            .ToListAsync(cancellationToken);
        foreach (var onCard in assignees.GroupBy(assignee => assignee.CardId))
        {
            if (cards.TryGetValue(onCard.Key, out var card))
            {
                card.AssigneeIds = [.. onCard.Select(assignee => assignee.UserId)];
            }
        }
    }

    public async Task ReadAsync(AppDbContext database, Card card, CardFields fields, CancellationToken cancellationToken) =>
        fields.AssigneeIds = await database.CardAssignees
            .Where(assignee => assignee.CardId == card.Id)
            .Select(assignee => assignee.UserId)
            .ToListAsync(cancellationToken);

    public async Task<string?> SaveAsync(AppDbContext database, Guid boardId, Card card, CardFields fields, CancellationToken cancellationToken)
    {
        var requested = fields.AssigneeIds ?? [];
        var members = await database.Memberships
            .Where(membership => membership.BoardId == boardId)
            .Select(membership => membership.UserId)
            .ToListAsync(cancellationToken);
        if (!Assignment.IsAllowed(requested, members))
        {
            return "Only members of the board can be assigned.";
        }

        var assignees = await database.CardAssignees.Where(assignee => assignee.CardId == card.Id).ToListAsync(cancellationToken);
        var (added, removed) = Assignment.Change([.. assignees.Select(assignee => assignee.UserId)], [.. requested]);
        database.CardAssignees.AddRange(added.Select(userId => new CardAssignee { CardId = card.Id, UserId = userId }));
        database.CardAssignees.RemoveRange(assignees.Where(assignee => removed.Contains(assignee.UserId)));
        return null;
    }
}

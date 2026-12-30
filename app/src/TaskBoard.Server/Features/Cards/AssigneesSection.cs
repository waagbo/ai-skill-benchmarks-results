using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

/// <summary>The Assignees, who are always Members of the Board.</summary>
public class AssigneesSection : ICardSection
{
    public async Task ReadAsync(AppDbContext db, Card card, CardFields fields) =>
        fields.AssigneeIds = await db.Set<CardAssignee>()
            .Where(a => a.CardId == card.Id)
            .Select(a => a.UserId)
            .ToListAsync();

    public async Task<CardError?> SaveAsync(AppDbContext db, Guid boardId, Card card, CardFields fields)
    {
        // A request can send null despite the type.
        var wanted = (fields.AssigneeIds ?? []).ToHashSet();
        var members = await db.Set<BoardMember>()
            .CountAsync(m => m.BoardId == boardId && wanted.Contains(m.UserId));
        if (members != wanted.Count)
            return new("assigneeIds", "Only members of this board can be assigned.");

        var current = await db.Set<CardAssignee>().Where(a => a.CardId == card.Id).ToListAsync();
        db.RemoveRange(current.Where(a => !wanted.Contains(a.UserId)));
        db.AddRange(wanted.Except(current.Select(a => a.UserId))
            .Select(userId => new CardAssignee { CardId = card.Id, BoardId = boardId, UserId = userId }));
        return null;
    }
}

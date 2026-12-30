using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Labels;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Server.Features.Cards;

public static class CardReads
{
    /// <summary>What the Board shows of its Cards, by List and in order. Archived Cards are left out.</summary>
    public static async Task<ILookup<Guid, CardSummary>> CardsOfAsync(this AppDbContext db, Guid boardId)
    {
        var onBoard = db.Set<Card>()
            .Where(c => !c.IsArchived)
            .Where(c => db.Set<BoardList>().Any(l => l.Id == c.ListId && l.BoardId == boardId));
        var labels = (await db.Set<CardLabel>()
                .Where(cl => onBoard.Any(c => c.Id == cl.CardId))
                .OrderBy(cl => cl.Position)
                .ToListAsync())
            .ToLookup(cl => cl.CardId, cl => cl.LabelId);
        var cards = await onBoard
            .OrderBy(c => c.Rank).ThenBy(c => c.Id)
            .ToListAsync();

        var assignees = (await db.Set<CardAssignee>().Where(a => a.BoardId == boardId).ToListAsync())
            .ToLookup(a => a.CardId, a => a.UserId);
        var checklists = await db.ChecklistProgressOfAsync(boardId);

        return cards.ToLookup(c => c.ListId, c => new CardSummary
        {
            Id = c.Id,
            Title = c.Title,
            Description = c.Description,
            Rank = c.Rank,
            DueDate = c.DueDate,
            LabelIds = [.. labels[c.Id]],
            AssigneeIds = [.. assignees[c.Id]],
            Checklist = checklists.GetValueOrDefault(c.Id),
        });
    }
}

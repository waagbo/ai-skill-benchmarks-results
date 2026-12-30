using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

public static class CardMapping
{
    public static IQueryable<Card> WithDetails(this IQueryable<Card> cards) => cards
        .Include(c => c.Labels)
        .Include(c => c.Assignees)
        .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
        .AsSplitQuery();

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId)],
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))]);
}

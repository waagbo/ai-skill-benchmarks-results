using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class CardMapping
{
    public static IQueryable<Card> WithDetails(this IQueryable<Card> cards) =>
        cards.Include(c => c.Labels).Include(c => c.Assignees).Include(c => c.Checklist).AsSplitQuery();

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToArray(),
        card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId).ToArray(),
        card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsDone)).ToArray());
}

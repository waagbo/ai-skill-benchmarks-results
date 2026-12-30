using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Api;

public static class CardDtos
{
    /// <summary>The Cards as the browser app gets them, for the Board and for one Card alike.</summary>
    public static IQueryable<CardDto> ToDtos(this IQueryable<Card> cards) => cards.Select(c => new CardDto
    {
        Id = c.Id,
        ListId = c.ListId,
        Title = c.Title,
        Description = c.Description,
        DueDate = c.DueDate,
        Checklist = new ValueList<ChecklistItemDto>(c.Checklist
            .Where(i => i.RemovedAt == null)
            .OrderBy(i => i.Position)
            .Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))
            .ToList()),
        CommentCount = c.Comments.Count(m => m.DeletedAt == null),
        Version = c.Version,
        LabelIds = new ValueList<Guid>(c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToList()),
        AssigneeIds = new ValueList<Guid>(c.Assignees.OrderBy(a => a.UserId).Select(a => a.UserId).ToList()),
    });
}

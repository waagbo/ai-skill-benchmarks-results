using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

internal static class BoardMapping
{
    public static BoardDetail ToDetail(this Board board, Guid userId) => new(
        board.Id,
        board.Name,
        board.Members.Single(m => m.UserId == userId).Role,
        [.. board.Members
            .OrderBy(m => m.Role)
            .ThenBy(m => m.User.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.Role))],
        [.. board.Labels
            .OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
            .Select(l => new LabelDto(l.Id, l.Name, l.Color))],
        [.. board.Lists
            .Where(l => l.RemovedAt == null)
            .OrderBy(l => l.Position)
            .ThenBy(l => l.Id)
            .Select(l => new ListDto(l.Id, l.Name,
                [.. l.Cards
                    .Where(c => c.ArchivedAt == null)
                    .OrderBy(c => c.Position)
                    .ThenBy(c => c.Id)
                    .Select(ToDto)]))]);

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))],
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId)]);
}

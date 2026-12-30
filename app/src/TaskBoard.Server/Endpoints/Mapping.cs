using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class Mapping
{
    public static UserDto ToDto(this AppUser user) =>
        new(user.Id, user.Email!, user.DisplayName, user.AvatarColor);

    public static IReadOnlyList<MemberDto> ToDtos(this IEnumerable<BoardMember> members) =>
    [
        .. members
            .OrderByDescending(m => m.IsOwner)
            .ThenBy(m => m.AddedAt)
            .Select(m => new MemberDto(m.User.ToDto(), m.IsOwner)),
    ];

    public static BoardDto ToDto(this Board board) => new(
        board.Id,
        board.Name,
        board.Members.ToDtos(),
        [.. board.Labels.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
        [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(
            l.Id,
            l.Name,
            [.. l.Cards.OrderBy(c => c.Position).Select(ToDto)]))]);

    private static CardDto ToDto(Card card) => new(
        card.Id,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.OrderBy(a => a.Position).Select(a => a.UserId)],
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsDone))]);
}

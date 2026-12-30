using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features;

/// <summary>From entities, which never leave the server, to contracts.</summary>
public static class Mapping
{
    public static BoardDto ToDto(this Board board, BoardRole role) => new(
        board.Id,
        board.Name,
        role,
        [.. board.Members.OrderBy(m => m.User.Name).Select(m => m.ToDto(board.OwnerId))],
        [.. board.Labels.OrderBy(l => l.NormalizedName).Select(ToDto)],
        [.. board.Lists.OrderBy(l => l.Position).Select(l =>
            new ListDto(l.Id, l.Name, [.. l.Cards.OrderBy(c => c.Position).Select(ToDto)]))]);

    public static MemberDto ToDto(this BoardMember member, Guid ownerId) =>
        new(member.UserId, member.User.Name, member.User.Email!, member.UserId == ownerId);

    public static LabelDto ToDto(this Label label) => new(label.Id, label.Name, label.Color);

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.ListId,
        card.Title,
        card.Description,
        card.DueDate,
        card.Version,
        [.. card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
        [.. card.Assignees.OrderBy(u => u.Name).Select(u => u.Id)],
        [.. card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.Done))]);
}

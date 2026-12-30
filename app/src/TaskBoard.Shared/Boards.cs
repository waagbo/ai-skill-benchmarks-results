namespace TaskBoard.Shared;

public enum BoardRole { Member, Owner }

public static class BoardPermissions
{
    public static bool CanManageMembers(BoardRole role) => role == BoardRole.Owner;

    public static bool CanDeleteBoard(BoardRole role) => role == BoardRole.Owner;

    /// <summary>A board has exactly one owner, who stays.</summary>
    public static bool CanBeRemoved(BoardRole role) => role != BoardRole.Owner;
}

/// <summary>The five colours of the reference design.</summary>
public enum LabelColor { Purple, Orange, Blue, Pink, Teal }

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record CreateBoardRequest(string Name);

public sealed record BoardSummaryDto(Guid Id, string Name);

public sealed record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);

public sealed record ChecklistItemDto(Guid Id, string Text, bool Done);

public sealed record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<ListDto> Lists);

public sealed record AddMemberRequest(string Email);

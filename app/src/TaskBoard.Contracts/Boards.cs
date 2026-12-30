using TaskBoard.Domain;

namespace TaskBoard.Contracts.Boards;

public sealed record CreateBoardRequest(string? Name);

/// <summary>A Board as listed on the overview.</summary>
public sealed record BoardSummary(Guid Id, string Name, BoardRole Role);

/// <summary>Everything on an open Board. Lists and Cards are in order; Archived Cards are not included.</summary>
/// <param name="Role">The signed-in User's role.</param>
public sealed record BoardDetails(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record MemberDto(string UserId, string Name, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColour Colour);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

public sealed record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<string> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist);

public sealed record ChecklistItemDto(Guid Id, string Text, bool IsDone);

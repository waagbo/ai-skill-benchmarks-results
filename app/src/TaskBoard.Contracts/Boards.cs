namespace TaskBoard.Contracts;

public sealed record BoardSummaryDto(Guid Id, string Name, BoardRole Role);

public sealed record DeletedBoardDto(Guid Id, string Name, DateTimeOffset DeletedAt);

public sealed record MemberDto(Guid Id, string Name, string Email, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record CardSummaryDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardSummaryDto> Cards);

public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record CreateBoardRequest(string Name);

public sealed record AddMemberRequest(string Email);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

/// <param name="Position">Zero-based position among the lists of the board.</param>
public sealed record MoveListRequest(int Position);

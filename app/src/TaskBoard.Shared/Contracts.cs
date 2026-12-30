namespace TaskBoard.Shared;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Name, PersonColor Color);

public sealed record MemberDto(Guid Id, string Name, string Email, PersonColor Color, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record ChecklistItemDto(Guid Id, string Text, bool IsDone);

public sealed record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    IReadOnlyList<Guid> AssigneeIds);

public sealed record ListDto(Guid Id, string Name, List<CardDto> Cards);

public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    List<ListDto> Lists);

public sealed record BoardSummaryDto(Guid Id, string Name, BoardRole Role, IReadOnlyList<MemberDto> Members);

public sealed record CreateBoardRequest(string Name);

public sealed record AddMemberRequest(string Email);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

public sealed record MoveListRequest(int Position);

public sealed record CreateCardRequest(string Title);

/// <param name="Id">The id of an existing item, or null for a new one.</param>
public sealed record ChecklistItemInput(Guid? Id, string Text, bool IsDone);

/// <param name="MoveToListId">Set only when the user chose another list. The card goes to the end of it.</param>
/// <param name="Version">The version the user was editing. The update fails if the card has changed since.</param>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemInput> Checklist,
    Guid? MoveToListId,
    int Version);

/// <param name="BeforeCardId">The card to insert in front of, or null for the end of the list.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

public sealed record CreatedBoardDto(Guid Id);

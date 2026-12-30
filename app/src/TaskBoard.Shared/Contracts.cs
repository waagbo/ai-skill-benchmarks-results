namespace TaskBoard.Shared;

public enum BoardRole
{
    Member,
    Owner,
}

/// <summary>The label colours of the reference design. There are no custom colours.</summary>
public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string Name);

public sealed record MemberDto(Guid Id, string Name, string Email, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record BoardSummaryDto(Guid Id, string Name, int CardCount, IReadOnlyList<MemberDto> Members);

public sealed record CreatedDto(Guid Id);

public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardSummaryDto> Cards);

public sealed record CardSummaryDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    int ChecklistDone,
    int ChecklistTotal);

public sealed record ChecklistItemDto(string Text, bool Done);

public sealed record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

public sealed record CreateBoardRequest(string Name);

public sealed record AddMemberRequest(string Email);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

/// <param name="Position">Zero-based index of the list on the board after the move.</param>
public sealed record MoveListRequest(int Position);

public sealed record CreateCardRequest(string Title);

/// <summary>Saves every field of the card dialog at once.</summary>
/// <param name="ListId">The list to move the card to, or null to leave it where it is.</param>
/// <param name="Version">The version the user started editing from. A stale version is rejected.</param>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    Guid? ListId,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

/// <param name="BeforeCardId">The card to insert in front of, or null for the end of the list.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

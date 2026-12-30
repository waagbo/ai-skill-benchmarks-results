using System.Text.Json.Serialization;

namespace TaskBoard.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    Member,
    Owner,
}

[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

public sealed record BoardSummaryDto(Guid Id, string Name, IReadOnlyList<UserDto> Members);

public sealed record BoardDto(
    Guid Id,
    string Name,
    bool IsOwner,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record MemberDto(Guid Id, string Email, string Name, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

/// <param name="LabelIds">In the order the labels were put on the card.</param>
/// <param name="AssigneeIds">In the order the members were assigned.</param>
/// <param name="Version">Changes when the content of the card is edited. Moving a card leaves it alone.</param>
/// <param name="MoveCount">Goes up each time the card itself is moved, within its list or to another.</param>
public sealed record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version,
    int MoveCount);

/// <param name="Id">Null for an item that has not been saved yet.</param>
public sealed record ChecklistItemDto(Guid? Id, string Text, bool Done);

public sealed record CreateBoardRequest(string Name);

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

/// <param name="Position">Zero-based index the list should end up at.</param>
public sealed record MoveListRequest(int Position);

public sealed record CreateCardRequest(string Title);

/// <param name="MoveToListId">Set only when the user picked another list; the card goes to the end of it.</param>
/// <param name="Version">The <see cref="CardDto.Version"/> the edit started from.</param>
/// <param name="MoveCount">The <see cref="CardDto.MoveCount"/> the edit started from; matters only for a move.</param>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    Guid? MoveToListId,
    int Version,
    int MoveCount);

/// <param name="BeforeCardId">The card to insert in front of, or null for the end of the list.</param>
/// <param name="MoveCount">The <see cref="CardDto.MoveCount"/> the user saw. If the card has been moved since, nothing happens.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId, int MoveCount);

/// <param name="Version">The <see cref="CardDto.Version"/> the user was looking at.</param>
/// <param name="MoveCount">The <see cref="CardDto.MoveCount"/> the user was looking at.</param>
public sealed record ArchiveCardRequest(int Version, int MoveCount);

public sealed record ArchivedCardDto(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt, IReadOnlyList<Guid> LabelIds);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

public sealed record AddMemberRequest(string Email);

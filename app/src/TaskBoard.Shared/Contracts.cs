using System.Text.Json.Serialization;

namespace TaskBoard.Shared;

[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    Member,
    Owner,
}

/// <summary>The label colours of the reference design. No other colours can be chosen.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColour>))]
public enum LabelColour
{
    Purple,
    Orange,
    Blue,
    Pink,
    Teal,
}

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string DisplayName);

public sealed record BoardSummaryDto(Guid Id, string Name, BoardRole Role);

/// <summary>A board with everything the board screen shows. <see cref="Role"/> is the role of the caller.</summary>
public sealed record BoardDto(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record MemberDto(Guid UserId, string Email, string DisplayName, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColour Colour);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

public sealed record CardDto(
    Guid Id,
    string Title,
    string Description,
    DateOnly? DueDate,
    int ChecklistDone,
    int ChecklistTotal,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds);

/// <summary>A card as the card dialog edits it. <see cref="Version"/> detects a concurrent edit.</summary>
public sealed record CardDetailsDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

public sealed record ChecklistItemDto(string Text, bool IsDone);

public sealed record NameRequest(string Name);

public sealed record MoveListRequest(int Index);

public sealed record CreateCardRequest(string Title);

/// <param name="MoveToListId">Set only when the user chose another list, so a save never undoes someone else's move.</param>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    Guid? MoveToListId,
    int Version);

/// <param name="BeforeCardId">The card to land in front of, or null for the end of the list.</param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId);

public sealed record CreateLabelRequest(string Name, LabelColour Colour);

public sealed record AddMemberRequest(string Email);

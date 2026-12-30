using System.Text.Json.Serialization;

namespace TaskBoard.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<BoardRole>))]
public enum BoardRole
{
    Owner,
    Member,
}

/// <summary>The five label colours in the reference. There are no custom colours.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LabelColor>))]
public enum LabelColor
{
    Purple,
    Amber,
    Blue,
    Pink,
    Teal,
}

public sealed record BoardSummary(Guid Id, string Name);

public sealed record BoardDetail(
    Guid Id,
    string Name,
    BoardRole Role,
    IReadOnlyList<MemberDto> Members,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<ListDto> Lists);

public sealed record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);

public sealed record LabelDto(Guid Id, string Name, LabelColor Color);

public sealed record ListDto(Guid Id, string Name, IReadOnlyList<CardDto> Cards);

/// <param name="LabelIds">In the order the labels were added to the card.</param>
public sealed record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    IReadOnlyList<ChecklistItemDto> Checklist,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds);

public sealed record ChecklistItemDto(Guid Id, string Text, bool Done);

public sealed record CreateBoardRequest(string Name);

public sealed record ListNameRequest(string Name);

/// <param name="Offset">-1 moves the list one step left, 1 one step right.</param>
public sealed record MoveListRequest(int Offset);

public sealed record AddCardRequest(string Title);

/// <summary>The whole card as the dialog holds it.</summary>
/// <param name="Version">The version the edit started from.</param>
public sealed record UpdateCardRequest(
    int Version,
    string Title,
    string Description,
    Guid ListId,
    DateOnly? DueDate,
    IReadOnlyList<ChecklistItemInput> Checklist,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds)
{
    public static UpdateCardRequest From(CardDto card) => new(
        card.Version,
        card.Title,
        card.Description,
        card.ListId,
        card.DueDate,
        [.. card.Checklist.Select(i => new ChecklistItemInput(i.Id, i.Text, i.Done))],
        card.LabelIds,
        card.AssigneeIds);
}

/// <param name="Id">Null for a new item.</param>
public sealed record ChecklistItemInput(Guid? Id, string Text, bool Done);

public sealed record AddLabelRequest(string Name, LabelColor Color);

public sealed record RenameLabelRequest(string Name);

/// <param name="BeforeCardId">
/// The card to land in front of, or null for last. A position relative to a card stays right when a
/// filter hides some of the cards.
/// </param>
public sealed record MoveCardRequest(Guid ListId, Guid? BeforeCardId, int Version);

public sealed record AddMemberRequest(string Email);

/// <param name="Version">The version of the card the action started from.</param>
public sealed record CardVersionRequest(int Version);

/// <param name="ListName">The list the card was in when it was removed.</param>
public sealed record ArchivedCardDto(Guid Id, string Title, IReadOnlyList<Guid> LabelIds, string ListName, int Version);

/// <param name="ListName">The list the card is in now.</param>
/// <param name="FormerListRemoved">True when it went to the first list because its own is gone.</param>
public sealed record RestoreOutcome(string ListName, bool FormerListRemoved);

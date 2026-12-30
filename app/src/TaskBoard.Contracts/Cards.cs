namespace TaskBoard.Contracts;

/// <param name="Id">Null for an item that does not exist yet.</param>
public sealed record ChecklistItemDto(Guid? Id, string Text, bool IsDone);

public sealed record CardDetailDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    int Version);

public sealed record CreateCardRequest(string Title);

/// <param name="MoveToListId">Null leaves the card in its list.</param>
/// <param name="Version">The version that was edited. The server rejects the change when the card has a newer one.</param>
public sealed record UpdateCardRequest(
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<ChecklistItemDto> Checklist,
    Guid? MoveToListId,
    int Version);

/// <param name="OnCardId">
/// The card whose place the moved card takes, or null for the end of the list. A card and not a
/// number, because the sender's copy of the list may be out of date.
/// </param>
public sealed record MoveCardRequest(Guid ListId, Guid? OnCardId);

public sealed record ArchivedCardDto(Guid Id, string Title, string ListName, DateTimeOffset ArchivedAt);

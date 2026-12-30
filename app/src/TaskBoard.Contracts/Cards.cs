namespace TaskBoard.Contracts;

public sealed record AddCardRequest(string Title);

/// <param name="Version">The version of the card the user was looking at.</param>
/// <param name="BeforeCardId">The card to land before; null for the end of the list.</param>
public sealed record MoveCardRequest(int Version, Guid ListId, Guid? BeforeCardId);

/// <summary>Everything the card dialog can change, stored together.</summary>
/// <param name="Version">The version of the card the user was looking at.</param>
/// <param name="Position">1 for the top of the list; null to stay, or for the bottom of another list.</param>
public sealed record SaveCardRequest(
    int Version,
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid ListId,
    int? Position,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds,
    IReadOnlyList<SaveChecklistItem> Checklist);

/// <param name="Id">Null for an item that is new.</param>
public sealed record SaveChecklistItem(Guid? Id, string Text, bool Done);

public sealed record CreateLabelRequest(string Name, LabelColor Color);

public sealed record ArchiveCardRequest(int Version);

/// <param name="ListId">Only used when the list the card came from has been removed.</param>
public sealed record RestoreCardRequest(int Version, Guid? ListId);

public sealed record ArchivedCardDto(CardDto Card, string ListName, bool ListRemoved, DateTimeOffset ArchivedAt);

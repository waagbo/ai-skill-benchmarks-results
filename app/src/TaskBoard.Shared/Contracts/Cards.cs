namespace TaskBoard.Shared;

public sealed record CardDto(
    Guid Id,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    int Version,
    Guid[] LabelIds,
    Guid[] AssigneeIds,
    ChecklistItemDto[] Checklist);

public sealed record ChecklistItemDto(Guid Id, string Text, bool IsDone);

public sealed record CreateCardRequest(string Title);

/// <summary>Everything the card dialog can change, saved together.</summary>
/// <param name="Version">The version of the card the person was looking at.</param>
public sealed record UpdateCardRequest(
    int Version,
    string Title,
    string Description,
    DateOnly? DueDate,
    Guid ListId,
    ChecklistItemInput[] Checklist,
    Guid[] LabelIds,
    Guid[] AssigneeIds);

/// <param name="Id">Null for an item that is new.</param>
public sealed record ChecklistItemInput(Guid? Id, string Text, bool IsDone);

/// <param name="Version">The version of the card the person was looking at.</param>
public sealed record MoveCardRequest(Guid ListId, int Index, int Version);

public sealed record ArchiveCardRequest(int Version);

/// <param name="ListId">Needed only when the list the card came from has been removed.</param>
public sealed record RestoreCardRequest(Guid? ListId);

public sealed record ArchivedCardDto(CardDto Card, string ListName, bool ListRemoved);

public static class CardMessages
{
    public const string ChangedByOther = "Someone else changed this card, so nothing was written.";
    public const string Archived = "This card has been archived, so nothing was written.";
    public const string NotArchived = "This card is already on the board.";
    public const string ListRemoved = "That list has been removed, so nothing was written.";
    public const string ChooseList = "The list this card came from has been removed. Choose another list.";
}

namespace TaskBoard.Shared;

/// <param name="Version">The version of the card when it was opened.</param>
public sealed record SaveCardRequest(
    int Version,
    Guid ListId,
    string Title,
    string Description,
    DateOnly? DueDate,
    IReadOnlyList<ChecklistItemDto> Checklist,
    IReadOnlyList<Guid> LabelIds,
    IReadOnlyList<Guid> AssigneeIds)
{
    public const int MaximumChecklistItems = 100;

    public static SaveCardRequest From(CardDto card) =>
        new(card.Version, card.ListId, card.Title, card.Description, card.DueDate, card.Checklist, card.LabelIds, card.AssigneeIds);
}

public sealed record LabelRequest(string Name, LabelColor Color);

public sealed record ArchiveCardRequest(int Version);

public sealed record ArchivedCardDto(Guid Id, string Title, string ListName, IReadOnlyList<Guid> LabelIds);

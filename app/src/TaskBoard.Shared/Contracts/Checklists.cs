namespace TaskBoard.Shared.Contracts;

/// <summary>A Checklist item as it is on its Card.</summary>
public sealed record ChecklistItemDto(Guid Id, string Text, bool Done);

/// <summary>
/// A Checklist item as the card dialog holds and saves it. A class, so that two items with the same text stay two.
/// </summary>
public sealed class ChecklistItemDraft
{
    public const int TextMaxLength = 200;

    /// <summary>Null for an item added in this dialog.</summary>
    public Guid? Id { get; init; }

    public required string Text { get; set; }

    public required bool Done { get; set; }
}

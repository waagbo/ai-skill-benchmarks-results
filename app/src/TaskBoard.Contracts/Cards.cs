namespace TaskBoard.Contracts.Boards;

/// <summary>A new Card goes to the bottom of its List.</summary>
public sealed record AddCardRequest(string? Title);

/// <summary>
/// The whole Card as edited in the Card dialog. Refused with 409, changing nothing, if the Card's version
/// is no longer <see cref="Version"/>. One property per field of the dialog.
/// </summary>
public sealed record SaveCardRequest
{
    /// <summary>The version the Card was read at.</summary>
    public required int Version { get; init; }

    /// <summary>A different List puts the Card at the bottom of it; the same List keeps its position.</summary>
    public required Guid ListId { get; init; }

    public required string? Title { get; init; }

    public required string? Description { get; init; }

    /// <summary>Null clears it.</summary>
    public required DateOnly? DueDate { get; init; }

    /// <summary>All the Labels the Card is to have, each one of its Board's.</summary>
    public required IReadOnlyList<Guid>? LabelIds { get; init; }

    /// <summary>The whole Checklist, in order. Items of the Card that are not listed are removed.</summary>
    public required IReadOnlyList<SaveChecklistItem>? Checklist { get; init; }

    /// <summary>The User ids of everyone assigned. Only Members of the Board can be.</summary>
    public required IReadOnlyList<string>? AssigneeIds { get; init; }
}

/// <param name="Id">The item as read with the Card, or null for a new item.</param>
public sealed record SaveChecklistItem(Guid? Id, string? Text, bool IsDone);

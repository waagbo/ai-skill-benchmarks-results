namespace TaskBoard.Contracts.Cards;

/// <summary>A card as the dialog opens it: every field, and the version a save must name.</summary>
public sealed partial record CardDetails
{
    public required Guid Id { get; init; }

    public required int Version { get; init; }

    public required Guid ListId { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }

    public DateOnly? DueDate { get; init; }

    /// <summary>In the order the labels were added. See <c>BoardDetails.Labels</c>.</summary>
    public required Guid[] LabelIds { get; init; }

    /// <summary>In no particular order. See <c>BoardDetails.Members</c>.</summary>
    public required Guid[] AssigneeIds { get; init; }

    /// <summary>Without removed items, from top to bottom.</summary>
    public required ChecklistItemDetails[] Checklist { get; init; }
}

public sealed record ChecklistItemDetails(Guid Id, string Text, bool IsTicked);

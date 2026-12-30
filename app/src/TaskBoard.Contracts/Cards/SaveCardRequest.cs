namespace TaskBoard.Contracts.Cards;

/// <summary>
/// Everything the card dialog saves, applied completely or not at all. The dialog edits an instance of this,
/// so a new part of a card is a property here, a line in <see cref="CardDetails.ToSaveRequest"/>, and a step
/// in the server's <c>SaveCard</c>.
/// </summary>
public sealed partial record SaveCardRequest
{
    /// <summary>The version that was opened. The save is refused if the card has another by now.</summary>
    public required int Version { get; init; }

    public required string Title { get; set; }

    public required string Description { get; set; }

    public DateOnly? DueDate { get; set; }

    /// <summary>A different list moves the card to its bottom.</summary>
    public required Guid ListId { get; set; }

    /// <summary>In the order they were added: one put on in the dialog goes at the end.</summary>
    public required Guid[] LabelIds { get; set; }

    /// <summary>Members of the board only, in no particular order.</summary>
    public required Guid[] AssigneeIds { get; set; }
}

public sealed partial record CardDetails
{
    /// <summary>The save that would change nothing.</summary>
    public SaveCardRequest ToSaveRequest() => new()
    {
        Version = Version,
        Title = Title,
        Description = Description,
        DueDate = DueDate,
        ListId = ListId,
        LabelIds = LabelIds,
        AssigneeIds = AssigneeIds,
        Checklist = [.. Checklist.Select(i => new ChecklistItemDraft { Id = i.Id, Text = i.Text, IsTicked = i.IsTicked })],
    };
}

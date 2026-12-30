namespace TaskBoard.Shared.Cards;

/// <summary>
/// Everything the card dialog shows and saves: the answer to opening a Card and the body of a Save.
/// A Save replaces every field. Give a new field a default value and a place of its own below.
/// Collections compare by reference, so <c>Equals</c> of two answers is not meaningful for them.
/// </summary>
public record CardFields
{
    /// <summary>The version of the Card that was opened. A Save of an older one is refused with 409.</summary>
    public int Version { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public Guid ListId { get; set; }

    // Due date
    public DateOnly? DueDate { get; set; }

    // Labels
    /// <summary>The Labels of the Card, in the order they are shown.</summary>
    public List<Guid> LabelIds { get; set; } = [];

    // Checklist
    public List<ChecklistItemFields> Checklist { get; set; } = [];

    // Assignees
    public List<Guid> AssigneeIds { get; set; } = [];

    /// <summary>Drops Assignees who have left the Board: the server would refuse to save them.</summary>
    public void KeepAssignees(IEnumerable<Guid> memberIds) => AssigneeIds = [.. AssigneeIds.Intersect(memberIds)];
}

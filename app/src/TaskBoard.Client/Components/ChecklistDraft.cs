namespace TaskBoard.Client.Components;

/// <summary>A checklist item while the card dialog is open.</summary>
public sealed class ChecklistDraft
{
    /// <summary>Null until the item has been saved.</summary>
    public Guid? Id { get; init; }

    /// <summary>Identifies the row on screen, saved or not.</summary>
    public Guid Key { get; } = Guid.NewGuid();

    public required string Text { get; set; }

    public bool Done { get; set; }
}

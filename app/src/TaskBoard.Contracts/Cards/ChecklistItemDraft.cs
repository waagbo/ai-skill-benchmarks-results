namespace TaskBoard.Contracts.Cards;

/// <summary>A checklist item as the dialog edits it and a save sends it.</summary>
public sealed class ChecklistItemDraft
{
    /// <summary>Null for an item that has not been saved yet.</summary>
    public Guid? Id { get; init; }

    public required string Text { get; set; }

    public bool IsTicked { get; set; }
}

public sealed partial record SaveCardRequest
{
    /// <summary>
    /// The whole checklist. A saved item that is left out is removed. New items go to the bottom, in the order
    /// given; saved items keep their order.
    /// </summary>
    public required List<ChecklistItemDraft> Checklist { get; set; }
}

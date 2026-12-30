namespace TaskBoard.Contracts;

public sealed partial record CardData
{
    /// <summary>The Card's Checklist, top to bottom. A save replaces it: an item left out is removed for good.</summary>
    public List<ChecklistItemData> Checklist { get; set; } = [];
}

/// <summary>
/// One Checklist item. A class, not a record: the dialog tells its rows apart by the object, and two items may well
/// read the same.
/// </summary>
public sealed class ChecklistItemData
{
    /// <summary>Null for an item that is new in this save.</summary>
    public Guid? Id { get; set; }

    public string Text { get; set; } = "";

    public bool Ticked { get; set; }
}

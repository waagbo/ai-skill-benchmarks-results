namespace TaskBoard.Shared.Cards;

/// <summary>A Checklist item as the card dialog edits it. The order in the list is the order of the Checklist.</summary>
public record ChecklistItemFields
{
    public const int MaxLength = 500;

    public string Text { get; set; } = "";

    public bool Done { get; set; }
}

namespace TaskBoard.Data.Entities;

/// <summary>One line of a card's checklist. A card has one checklist.</summary>
public class ChecklistItem
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool IsDone { get; set; }

    /// <summary>Order in the checklist, ascending.</summary>
    public int Position { get; set; }

    /// <summary>Set when the item is removed. The row is kept.</summary>
    public DateTimeOffset? RemovedAt { get; set; }

    public Card Card { get; set; } = null!;
}

namespace TaskBoard.Data.Entities;

public class Card
{
    public Guid Id { get; set; }

    /// <summary>The board of <see cref="List"/>. A card never changes board.</summary>
    public Guid BoardId { get; set; }

    public Guid ListId { get; set; }

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    public DateOnly? DueDate { get; set; }

    /// <summary>Order in the list, ascending.</summary>
    public int Position { get; set; }

    /// <summary>Set when the card is removed from the board, and cleared when it is restored.</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    /// <summary>
    /// Counts the changes to what the card dialog shows. A save that was made from an older number is refused,
    /// so that it does not overwrite someone else's change. A new order within a list does not count.
    /// </summary>
    public int Version { get; set; }

    public BoardList List { get; set; } = null!;

    public List<CardLabel> Labels { get; } = [];

    public List<CardAssignee> Assignees { get; } = [];

    public List<ChecklistItem> Checklist { get; } = [];
}

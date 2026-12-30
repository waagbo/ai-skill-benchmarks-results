namespace TaskBoard.Web.Data;

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Goes up when this card is changed, not when other cards shift its position.</summary>
    public int Version { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }
    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
    public List<ChecklistItem> Checklist { get; } = [];
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public int Position { get; set; }
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
}

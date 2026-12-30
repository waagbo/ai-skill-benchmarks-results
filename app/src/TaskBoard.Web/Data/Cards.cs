namespace TaskBoard.Web.Data;

public sealed class CardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }

    /// <summary>Set instead of deleting.</summary>
    public DateTimeOffset? RemovedAt { get; set; }

    public List<Card> Cards { get; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public CardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Rises on every change that someone editing the card must not overwrite.</summary>
    public int Version { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    public List<ChecklistItem> Checklist { get; } = [];
    public List<CardLabel> Labels { get; } = [];
    public List<Assignment> Assignees { get; } = [];
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public int Position { get; set; }
}

public sealed class Assignment
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public int Position { get; set; }
}

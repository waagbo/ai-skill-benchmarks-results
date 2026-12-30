namespace TaskBoard.Web.Data.Entities;

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }

    /// <summary>Sort key within the List. Ascending; gaps are allowed.</summary>
    public int Position { get; set; }

    /// <summary>
    /// Raised by the code that changes the Card's content, List or archived state, never for a mere
    /// shift in <see cref="Position"/>. Also the database concurrency token.
    /// </summary>
    public int Version { get; set; } = 1;

    public bool IsArchived { get; set; }

    public List<Label> Labels { get; } = [];
    public List<AppUser> Assignees { get; } = [];
    public List<ChecklistItem> Checklist { get; } = [];
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

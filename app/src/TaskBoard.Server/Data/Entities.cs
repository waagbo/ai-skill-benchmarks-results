namespace TaskBoard.Server.Data;

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public List<Board> Boards { get; set; } = [];
    public List<Card> AssignedCards { get; set; } = [];
}

public sealed class Board
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<User> Members { get; set; } = [];
    public List<TaskList> Lists { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
}

public sealed class TaskList
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public List<Card> Cards { get; set; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ListId { get; set; }
    public TaskList List { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<Label> Labels { get; set; } = [];
    public List<User> Assignees { get; set; } = [];
    public List<ChecklistItem> Checklist { get; set; } = [];
}

public sealed class Label
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public List<Card> Cards { get; set; } = [];
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

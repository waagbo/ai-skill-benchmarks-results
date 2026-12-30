using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

public class User : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";
}

public enum BoardRole { Owner, Member }

public class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    /// <summary>Set when the owner deletes the board. Rows are never removed.</summary>
    public DateTimeOffset? ArchivedAt { get; set; }
    public List<BoardMember> Members { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public BoardRole Role { get; set; }
    public User User { get; set; } = null!;
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public List<Card> Cards { get; set; } = [];
}

public class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    /// <summary>Counts content edits, so that one user cannot silently overwrite another's.</summary>
    public int Version { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public List<ChecklistItem> Checklist { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
    public List<User> Assignees { get; set; } = [];
}

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public string Text { get; set; } = "";
    public bool Done { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";
    public LabelColour Colour { get; set; }
}

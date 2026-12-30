using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Web.Data;

public class AppUser : IdentityUser
{
    public required string Name { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string OwnerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>Set when the owner has deleted the board. It is hidden from everyone but can be restored.</summary>
    public DateTime? DeletedAt { get; set; }
    public List<BoardMember> Members { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public required string UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public required string Color { get; set; }
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public List<Card> Cards { get; set; } = [];
}

public class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    /// <summary>Changes when the card's content is edited (not when it moves), to detect conflicting edits.</summary>
    public int Version { get; set; }
    /// <summary>Set when the card has been removed from the board. It can be restored.</summary>
    public DateTime? ArchivedAt { get; set; }
    public List<Label> Labels { get; set; } = [];
    public List<CardAssignee> Assignees { get; set; } = [];
    public List<ChecklistItem> Checklist { get; set; } = [];
}

public class CardAssignee
{
    public Guid CardId { get; set; }
    public required string UserId { get; set; }
}

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
    /// <summary>Set when the item has been removed from the checklist. The row is kept.</summary>
    public DateTime? ArchivedAt { get; set; }
}

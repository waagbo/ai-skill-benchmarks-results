using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Data;

public class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<BoardMember> Members { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public bool IsOwner { get; set; }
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
    /// <summary>Counts edits of the content. Moving a card does not change it.</summary>
    public int Version { get; set; }
    public List<CardLabel> Labels { get; set; } = [];
    public List<CardAssignee> Assignees { get; set; } = [];
    public List<ChecklistItem> Checklist { get; set; } = [];
}

public class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public int Position { get; set; }
}

public class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
}

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

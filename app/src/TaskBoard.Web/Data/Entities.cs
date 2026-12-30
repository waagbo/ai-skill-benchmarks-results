using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}

public sealed class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set when the owner deletes the board. The data is kept, but nobody gets to see it.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }
    public BoardRole Role { get; set; }
    public DateTimeOffset AddedAt { get; set; }
}

public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board? Board { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public List<Card> Cards { get; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList? List { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    public int Version { get; set; }
    public int MoveCount { get; set; }

    /// <summary>Set while the card is in the archive instead of on the board.</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<ChecklistItem> Checklist { get; } = [];
    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public LabelColor Color { get; set; }
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public Label? Label { get; set; }
    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }
    public int Position { get; set; }
}

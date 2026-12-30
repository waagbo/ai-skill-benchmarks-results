using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

internal sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}

internal sealed class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set when the owner deletes the board. The rows stay.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

/// <summary>Everyone on a board, the owner included.</summary>
internal sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public DateTimeOffset AddedAt { get; set; }
}

internal sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }

    /// <summary>Set when the list is removed. The row stays.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}

internal sealed class Card
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Increases on every change to the card itself, so that a stale save is refused.</summary>
    public int Version { get; set; } = 1;

    /// <summary>Set when the card is removed from the board. The row stays.</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
    public List<ChecklistItem> Checklist { get; } = [];
}

internal sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>Upper-cased name, unique on the board.</summary>
    public string NormalizedName { get; set; } = "";

    public LabelColor Color { get; set; }
    public int Position { get; set; }

    public void Rename(string name)
    {
        Name = name;
        NormalizedName = name.ToUpperInvariant();
    }
}

internal sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public Label Label { get; set; } = null!;
    public int Position { get; set; }
}

internal sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int Position { get; set; }
}

internal sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

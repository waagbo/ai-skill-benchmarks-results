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

    /// <summary>Deleted boards are hidden, never removed.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>Goes up with every change to the board, so that open boards can tell there is one.</summary>
    public long Revision { get; set; }

    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public BoardRole Role { get; set; }
}

public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public required string Name { get; set; }
    public int Position { get; set; }

    /// <summary>Removed lists are hidden, never removed.</summary>
    public DateTimeOffset? RemovedAt { get; set; }

    public List<Card> Cards { get; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Goes up with every change to this card, but not when neighbours are reordered.</summary>
    public int Version { get; set; } = 1;

    public DateTimeOffset? ArchivedAt { get; set; }

    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
    public List<ChecklistItem> Checklist { get; } = [];
    public List<Comment> Comments { get; } = [];
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>Upper-cased name; unique per board, so names differ by more than case.</summary>
    public required string NormalizedName { get; set; }

    public LabelColor Color { get; set; }
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public Label Label { get; set; } = null!;

    /// <summary>Order in which the labels were added to the card.</summary>
    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int Position { get; set; }
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

public sealed class Comment
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public Guid AuthorId { get; set; }
    public AppUser Author { get; set; } = null!;
    public required string Text { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Deleted comments are hidden, never removed.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
}

/// <summary>A signed-in session. The browser only holds its id.</summary>
public sealed class UserSession
{
    public required string Id { get; set; }
    public required byte[] Ticket { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
}

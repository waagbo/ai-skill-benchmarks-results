using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }

    /// <summary>Which of the avatar colours the user has.</summary>
    public int Color { get; set; }
}

/// <summary>One sign-in in one browser. The cookie only counts while its row is here and in time.</summary>
public sealed class Session
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
}

public sealed class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>Rises with every change to the board, so that an open one knows when to load again.</summary>
    public long Revision { get; set; }

    /// <summary>Everyone on the board, the owner too.</summary>
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser? User { get; set; }

    /// <summary>A member who only reads. The owner is never one.</summary>
    public bool IsViewer { get; set; }
}

public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public List<Card> Cards { get; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Guid ListId { get; set; }
    public BoardList? List { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? Due { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }

    /// <summary>Counts every change to the card. A save from an older version is refused.</summary>
    public int Version { get; set; }

    /// <summary>Counts moves and archiving only. A drag from an older placement is refused.</summary>
    public int Placement { get; set; }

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
    public DateTimeOffset? RemovedAt { get; set; }
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>The name in one letter case, which makes it unique on its board.</summary>
    public required string NormalizedName { get; set; }
    public LabelColor Color { get; set; }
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
}

/// <summary>Cannot be edited. A deleted one stays stored.</summary>
public sealed class Comment
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public Card? Card { get; set; }
    public Guid AuthorId { get; set; }
    public AppUser? Author { get; set; }
    public required string Text { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}

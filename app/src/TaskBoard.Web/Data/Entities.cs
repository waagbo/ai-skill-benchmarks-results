using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public class AppUser : IdentityUser<Guid>
{
    public required string Name { get; set; }
}

/// <summary>A sign-in. The cookie only names it; it is valid for as long as this row says so.</summary>
public class Session
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }
}

public class Board
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public Guid OwnerId { get; set; }

    /// <summary>Set while the board is deleted. The row and everything on it stays.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
}

public class BoardMember
{
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;
}

public class BoardList
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>The order from left to right.</summary>
    public int Position { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }
}

public class Card
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public Guid ListId { get; set; }

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    public DateOnly? DueDate { get; set; }

    /// <summary>The order from top to bottom.</summary>
    public int Position { get; set; }

    /// <summary>Goes up with every change to this card, so that a save over someone else's change is refused.</summary>
    public int Version { get; set; }

    /// <summary>The last save or move by a client, to recognise it when it is sent again.</summary>
    public Guid? LastChangeId { get; set; }

    /// <summary>Set while the card is archived.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}

public class Label
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>The name in one case, so that the database keeps names unique on a board.</summary>
    public required string NormalizedName { get; set; }

    public LabelColor Color { get; set; }
}

public class ChecklistItem
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool Done { get; set; }

    public int Position { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }
}

public class CardLabel
{
    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }
}

public class CardAssignee
{
    public Guid CardId { get; set; }

    public Guid UserId { get; set; }
}

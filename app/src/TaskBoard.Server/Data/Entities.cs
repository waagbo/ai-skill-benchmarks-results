using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class User : IdentityUser<Guid>
{
    public required string Name { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }

    /// <summary>A deleted board keeps everything on it. It is only hidden.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<Membership> Members { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
}

public class Membership
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public List<Card> Cards { get; set; } = [];
}

public class Card
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Guid ListId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Goes up when the card is edited or changes list. A save must name the current one.</summary>
    public int Version { get; set; }

    /// <summary>Goes up whenever the card moves, also within its list. A drag must name the current one.</summary>
    public int PlaceVersion { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    public List<ChecklistItem> Checklist { get; set; } = [];
    public List<CardLabel> Labels { get; set; } = [];
    public List<CardAssignee> Assignees { get; set; } = [];
}

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>The name in one case, so that the database keeps names unique on a board.</summary>
    public required string Key { get; set; }

    public LabelColor Color { get; set; }

    public static string KeyOf(string name) => name.ToUpperInvariant();
}

/// <summary>A label on a card. <c>Position</c> keeps the order in which labels were put on.</summary>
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
    public int Position { get; set; }
}

/// <summary>A signed-in browser. Removing the row ends the session, whoever holds the cookie.</summary>
public class Session
{
    public Guid Id { get; set; }
    public required byte[] Ticket { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

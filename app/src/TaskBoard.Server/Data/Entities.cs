using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Data;

public class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";

    /// <summary>Name of the avatar colour used by the client's stylesheet.</summary>
    public string AvatarColor { get; set; } = "grey";
}

public class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }

    public List<BoardMember> Members { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public bool IsOwner { get; set; }
    public DateTimeOffset AddedAt { get; set; }

    public AppUser User { get; set; } = null!;
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Zero-based, contiguous within the board.</summary>
    public int Position { get; set; }

    public List<Card> Cards { get; set; } = [];
}

public class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }

    /// <summary>Zero-based, contiguous within the list.</summary>
    public int Position { get; set; }

    /// <summary>Incremented when the content changes (not when the card only moves).</summary>
    public int Version { get; set; }

    public BoardList List { get; set; } = null!;
    public List<ChecklistItem> Checklist { get; set; } = [];
    public List<CardLabel> Labels { get; set; } = [];
    public List<CardAssignee> Assignees { get; set; } = [];
}

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public string Text { get; set; } = "";
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "grey";
}

public class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }

    /// <summary>Keeps labels in the order they were put on the card.</summary>
    public int Position { get; set; }
}

public class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public int Position { get; set; }
}

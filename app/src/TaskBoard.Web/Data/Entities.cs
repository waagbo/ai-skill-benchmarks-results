using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public string Name { get; set; } = "";
}

public sealed class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set when the owner deletes the board. The data is kept.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<BoardMember> Members { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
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
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public List<Card> Cards { get; set; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Set when the card is removed from the board. Archived cards can be restored.</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    /// <summary>Counts content edits, so that two people cannot silently overwrite each other.</summary>
    public int Version { get; set; }

    public List<CardLabel> Labels { get; set; } = [];
    public List<CardAssignee> Assignees { get; set; } = [];
    public List<ChecklistItem> Checklist { get; set; } = [];
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public string Name { get; set; } = "";
    public LabelColor Color { get; set; }
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;
    public Guid LabelId { get; set; }
    public Label Label { get; set; } = null!;

    /// <summary>Labels are shown in the order they were put on the card.</summary>
    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;
    public string Text { get; set; } = "";
    public bool Done { get; set; }
    public int Position { get; set; }

    /// <summary>Set when the item is taken off the checklist. The row is kept.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}

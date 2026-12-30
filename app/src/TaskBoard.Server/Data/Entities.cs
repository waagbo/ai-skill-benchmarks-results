using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }

    /// <summary>Everyone with access, the owner included.</summary>
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public required string Name { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }

    public List<Card> Cards { get; } = [];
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

    /// <summary>Rises when this card changes, so that an outdated save can be refused.</summary>
    public int Version { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<CardLabel> Labels { get; } = [];
    public List<AppUser> Assignees { get; } = [];
    public List<ChecklistItem> Checklist { get; } = [];
}

public class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public Label Label { get; set; } = null!;

    /// <summary>The order in which labels were put on the card.</summary>
    public int Position { get; set; }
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

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>Upper case, for uniqueness within a board.</summary>
    public required string NormalizedName { get; set; }
    public LabelColor Color { get; set; }
}

using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public class AppUser : IdentityUser<Guid>
{
    public string Name { get; set; } = "";
}

public class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    /// <summary>A deleted board is hidden from everyone. Its rows stay.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
    public List<BoardMember> Members { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public BoardRole Role { get; set; }
    public Board Board { get; set; } = null!;
    public AppUser User { get; set; } = null!;
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public Board Board { get; set; } = null!;
    public List<Card> Cards { get; set; } = [];
}

public class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    /// <summary>Grows with every change of the content, so a save based on old content is refused.</summary>
    public int Version { get; set; } = 1;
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
    public bool Done { get; set; }
    public int Position { get; set; }
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";
    public LabelColour Colour { get; set; }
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

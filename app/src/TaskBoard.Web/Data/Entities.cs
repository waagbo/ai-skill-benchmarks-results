using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

public class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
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

/// <summary>A list on a board. Named to stay clear of <see cref="List{T}"/>.</summary>
public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public Board Board { get; set; } = null!;
    public List<Card> Cards { get; set; } = [];
}

public class Card
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Goes up on every save from the card dialog, so an older copy cannot overwrite a newer one.</summary>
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
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public LabelColor Color { get; set; }
}

public class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public int Position { get; set; }
    public Label Label { get; set; } = null!;
}

public class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

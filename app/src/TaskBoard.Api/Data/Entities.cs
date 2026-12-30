using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Api.Data;

public class AppUser : IdentityUser<Guid>
{
    public required string Name { get; set; }
    /// <summary>Which avatar colour the client uses.</summary>
    public int Tone { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<BoardMember> Members { get; set; } = [];
    public List<Label> Labels { get; set; } = [];
    public List<BoardList> Lists { get; set; } = [];
}

/// <summary>The owner has a row here too. <see cref="Board.OwnerId"/> tells the roles apart.</summary>
public class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public LabelColour Colour { get; set; }
}

public class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public List<Card> Cards { get; set; } = [];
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
    /// <summary>Goes up with every change a person could overwrite. A change must name the version it is based on.</summary>
    public int Version { get; set; } = 1;
    /// <summary>A removed card stays in the database, so that it can be restored.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
    public List<CardLabel> Labels { get; set; } = [];
    public List<CardAssignee> Assignees { get; set; } = [];
    public List<ChecklistItem> Checklist { get; set; } = [];
}

public class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    /// <summary>Keeps the labels of a card in the order they were added.</summary>
    public int Position { get; set; }
    public Label Label { get; set; } = null!;
}

public class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
}

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

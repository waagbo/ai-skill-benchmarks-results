using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }

    public PersonColor Color { get; set; }
}

public sealed class Board
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<BoardMember> Members { get; } = [];

    public List<Label> Labels { get; } = [];

    public List<BoardList> Lists { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public BoardRole Role { get; set; }
}

public sealed class Label
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    public LabelColor Color { get; set; }
}

public sealed class BoardList
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    public int Position { get; set; }

    public List<Card> Cards { get; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ListId { get; set; }

    public BoardList List { get; set; } = null!;

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    public DateOnly? DueDate { get; set; }

    public int Position { get; set; }

    /// <summary>Counts edits of the card's content, so that a stale dialog cannot overwrite a newer edit.</summary>
    public int Version { get; set; }

    public List<CardLabel> Labels { get; } = [];

    public List<ChecklistItem> Checklist { get; } = [];

    public List<CardAssignee> Assignees { get; } = [];
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }

    public Label Label { get; set; } = null!;

    public int Position { get; set; }
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool IsDone { get; set; }

    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;
}

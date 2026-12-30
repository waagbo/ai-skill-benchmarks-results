using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";
}

public sealed class Board
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public enum BoardRole
{
    Member,
    Owner,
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
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public List<Card> Cards { get; } = [];
}

public sealed class Card
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>
    /// Counts edits of the card's content, so that saving an outdated dialog is rejected instead of
    /// silently overwriting someone else's changes. Moving a card does not count.
    /// </summary>
    public int Version { get; set; }

    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
    public List<ChecklistItem> Checklist { get; } = [];
}

public sealed class Label
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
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
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CardId { get; set; }
    public Card Card { get; set; } = null!;
    public string Text { get; set; } = "";
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

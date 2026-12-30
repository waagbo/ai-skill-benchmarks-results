using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

// Boards, lists and cards are never deleted: they get a timestamp instead.

public interface IPositioned
{
    int Position { get; set; }
}

public sealed class Board
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public BoardRole Role { get; set; }
    public AppUser User { get; set; } = null!;
}

public sealed class BoardList : IPositioned
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public required string Name { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public List<Card> Cards { get; } = [];
}

public sealed class Card : IPositioned
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ListId { get; set; }
    public BoardList List { get; set; } = null!;
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public int Position { get; set; }

    /// <summary>Goes up on every change to this card, so that an old copy cannot overwrite a newer one.</summary>
    public int Version { get; set; } = 1;

    public DateTimeOffset? ArchivedAt { get; set; }
    public List<ChecklistItem> Checklist { get; } = [];
    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool Done { get; set; }
    public int Position { get; set; }
}

public sealed class Label
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>Upper case, for the rule that names are unique ignoring case.</summary>
    public required string NormalizedName { get; set; }

    public LabelColor Color { get; set; }
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }
    public int Position { get; set; }
    public Label Label { get; set; } = null!;
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
    public int Position { get; set; }
    public AppUser User { get; set; } = null!;
}

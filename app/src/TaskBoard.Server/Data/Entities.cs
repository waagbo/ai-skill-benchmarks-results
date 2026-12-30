using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Data;

public class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}

/// <summary>Something with a place among its siblings: a list, a card or a checklist item.</summary>
public interface IPositioned
{
    int Position { get; set; }
}

public class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set when the owner deletes the board. The data stays, and the owner can restore it.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public BoardRole Role { get; set; }
    public Board Board { get; set; } = null!;
    public AppUser User { get; set; } = null!;
}

public class BoardList : IPositioned
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public Board Board { get; set; } = null!;
    public List<Card> Cards { get; } = [];
}

public class Card : IPositioned
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";
    public DateOnly? DueDate { get; set; }

    /// <summary>Place among the cards of the list that are not archived. An archived card keeps its last place.</summary>
    public int Position { get; set; }

    public DateTimeOffset? ArchivedAt { get; set; }

    /// <summary>Goes up when the content changes, so that an edit of an old version can be refused.</summary>
    public int Version { get; set; }

    public BoardList List { get; set; } = null!;
    public List<ChecklistItem> Checklist { get; } = [];
    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
}

public class ChecklistItem : IPositioned
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public required string Text { get; set; }
    public bool IsDone { get; set; }
    public int Position { get; set; }

    /// <summary>Set when a user removes the item. Nothing is deleted.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>Upper case name, unique per board: two labels must not differ in colour only.</summary>
    public required string NormalizedName { get; set; }

    public LabelColor Color { get; set; }
}

public class CardLabel : IPositioned
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }

    /// <summary>Cards show their labels in the order they were added.</summary>
    public int Position { get; set; }
}

public class CardAssignee
{
    public Guid CardId { get; set; }

    /// <summary>
    /// The row stays when the user is removed from the board, and is ignored until
    /// they are a member again.
    /// </summary>
    public Guid UserId { get; set; }
}

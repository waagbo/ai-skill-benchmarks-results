using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;

namespace TaskBoard.Server.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = "";
}

public sealed class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public BoardRole Role { get; set; }
}

public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public List<Card> Cards { get; } = [];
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

    /// <summary>Goes up when the content changes, not when the card moves.</summary>
    public int Version { get; set; }

    public List<ChecklistItem> Checklist { get; } = [];
    public List<CardLabel> Labels { get; } = [];
    public List<CardAssignee> Assignees { get; } = [];
}

public sealed class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public string Text { get; set; } = "";
    public bool IsDone { get; set; }
    public int Position { get; set; }
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; private set; } = "";

    /// <summary>Upper case copy of the name, for the unique index.</summary>
    public string NormalizedName { get; private set; } = "";

    public LabelColour Colour { get; set; }

    public void Rename(string name)
    {
        Name = name;
        NormalizedName = name.ToUpperInvariant();
    }
}

public sealed class CardLabel
{
    public Guid CardId { get; set; }
    public Guid LabelId { get; set; }

    /// <summary>Cards show their labels in the order they were added.</summary>
    public int Position { get; set; }
}

public sealed class CardAssignee
{
    public Guid CardId { get; set; }
    public Guid UserId { get; set; }
}

/// <summary>A session that was signed out. Its cookie is refused from then on, also a copy of it.</summary>
public sealed class EndedSession
{
    public Guid Id { get; set; }

    /// <summary>After this time every cookie of the session has expired, and the row can go.</summary>
    public DateTimeOffset ForgetAt { get; set; }
}

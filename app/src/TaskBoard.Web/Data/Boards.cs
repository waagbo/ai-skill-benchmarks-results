using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public sealed class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set instead of deleting: nothing is removed from the database.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<Membership> Members { get; } = [];
    public List<Label> Labels { get; } = [];
    public List<CardList> Lists { get; } = [];
}

public sealed class Membership
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public BoardRole Role { get; set; }
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }

    /// <summary>Upper case, so that names are unique on a board ignoring case.</summary>
    public required string NormalizedName { get; set; }

    public LabelColor Color { get; set; }

    public static Label Create(string name, LabelColor color) =>
        new() { Name = name, NormalizedName = name.ToUpperInvariant(), Color = color };

    public static Label[] Starters() =>
    [
        Create("Content", LabelColor.Purple),
        Create("Design", LabelColor.Orange),
        Create("Development", LabelColor.Blue),
        Create("Marketing", LabelColor.Pink),
        Create("Research", LabelColor.Teal),
    ];
}

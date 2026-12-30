using TaskBoard.Domain;

namespace TaskBoard.Web.Data.Entities;

public sealed class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }

    /// <summary>Boards are never removed from the database, only hidden.</summary>
    public bool IsDeleted { get; set; }

    public List<Membership> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

public sealed class Membership
{
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public AppUser User { get; set; } = null!;
    public BoardRole Role { get; set; }
}

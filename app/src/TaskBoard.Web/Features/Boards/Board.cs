namespace TaskBoard.Web.Features.Boards;

/// <summary>A Board is never erased. A Deleted board keeps everything and is only marked.</summary>
public sealed class Board
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public bool IsDeleted { get; set; }

    public List<Membership> Memberships { get; } = [];
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Shared.Boards;

namespace TaskBoard.Server.Features.Boards;

public class Board
{
    public Guid Id { get; init; }
    public required string Name { get; set; }

    /// <summary>The one Member who is the Owner. The Owner also has a <see cref="BoardMember"/>.</summary>
    public required Guid OwnerId { get; set; }

    /// <summary>A deleted Board is kept, and hidden from everyone.</summary>
    public bool IsDeleted { get; set; }

    public List<BoardMember> Members { get; } = [];
}

/// <summary>A User's membership of a Board.</summary>
public class BoardMember
{
    public Guid BoardId { get; init; }
    public required Guid UserId { get; init; }
}

public class BoardConfiguration : IEntityTypeConfiguration<Board>, IEntityTypeConfiguration<BoardMember>
{
    public void Configure(EntityTypeBuilder<Board> board)
    {
        board.Property(b => b.Name).HasMaxLength(BoardName.MaxLength);
        board.HasOne<AppUser>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        board.HasMany(b => b.Members).WithOne().HasForeignKey(m => m.BoardId);
    }

    public void Configure(EntityTypeBuilder<BoardMember> member)
    {
        member.HasKey(m => new { m.BoardId, m.UserId });
        member.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId);
    }
}

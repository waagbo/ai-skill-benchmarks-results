using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

public class Board
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public Guid OwnerId { get; set; }

    /// <summary>A deleted board is kept, but no member sees it (ADR 0001).</summary>
    public bool IsDeleted { get; set; }

    /// <summary>Everyone who belongs to the board, the owner included.</summary>
    public List<Membership> Memberships { get; } = [];

    public List<CardList> Lists { get; } = [];

    public List<Label> Labels { get; } = [];
}

public partial class AppDbContext
{
    public DbSet<Board> Boards => Set<Board>();
}

internal sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> board) =>
        // Never cascade: nothing is permanently deleted (ADR 0001).
        board.HasOne<User>().WithMany().HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
}

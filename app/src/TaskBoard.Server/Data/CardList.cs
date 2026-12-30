using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A list of a board. Named so that it does not collide with <see cref="List{T}"/>.</summary>
public class CardList
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>Lists are shown from the lowest to the highest. Gaps are allowed.</summary>
    public int Position { get; set; }

    /// <summary>A removed list is kept, but not shown (ADR 0001).</summary>
    public bool IsRemoved { get; set; }

    public List<Card> Cards { get; } = [];
}

public partial class AppDbContext
{
    public DbSet<CardList> Lists => Set<CardList>();
}

internal sealed class CardListConfiguration : IEntityTypeConfiguration<CardList>
{
    public void Configure(EntityTypeBuilder<CardList> list) =>
        list.HasOne<Board>().WithMany(b => b.Lists).HasForeignKey(l => l.BoardId).OnDelete(DeleteBehavior.Restrict);
}

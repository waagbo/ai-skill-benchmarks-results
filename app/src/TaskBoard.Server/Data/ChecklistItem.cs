using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

public class ChecklistItem
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool IsTicked { get; set; }

    /// <summary>Items are shown from the lowest to the highest.</summary>
    public int Position { get; set; }

    /// <summary>A removed item is kept, but not shown or counted (ADR 0001).</summary>
    public bool IsRemoved { get; set; }
}

public partial class AppDbContext
{
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
}

internal sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> item) =>
        item.HasOne<Card>().WithMany(c => c.ChecklistItems).HasForeignKey(i => i.CardId).OnDelete(DeleteBehavior.Restrict);
}

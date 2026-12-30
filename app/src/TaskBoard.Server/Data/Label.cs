using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Contracts.Labels;

namespace TaskBoard.Server.Data;

public class Label
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name
    {
        get;
        set
        {
            field = value;
            NormalizedName = value.ToUpperInvariant();
        }
    }

    /// <summary>Follows <see cref="Name"/>. Unique on the board, so that names differ by more than case.</summary>
    public string NormalizedName { get; private set; } = "";

    public LabelColor Color { get; set; }
}

public partial class AppDbContext
{
    public DbSet<Label> Labels => Set<Label>();
}

internal sealed class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> label)
    {
        label.Property(l => l.Color).HasConversion<string>();
        label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
        label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId).OnDelete(DeleteBehavior.Restrict);
    }
}

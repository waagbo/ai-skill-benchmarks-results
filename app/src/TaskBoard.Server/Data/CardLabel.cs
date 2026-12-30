using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A Label put on a Card. Taking it off removes the row, which undoes a link (ADR-0001).</summary>
public sealed class CardLabel
{
    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }

    /// <summary>Its place among the Card's Labels: they are in the order they were put on it.</summary>
    public int Position { get; set; }
}

internal sealed class CardLabelConfiguration : IEntityTypeConfiguration<CardLabel>
{
    public void Configure(EntityTypeBuilder<CardLabel> cardLabel)
    {
        cardLabel.HasKey(l => new { l.CardId, l.LabelId });
        cardLabel.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(l => l.CardId);
        cardLabel.HasOne<Label>().WithMany().HasForeignKey(l => l.LabelId);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
}

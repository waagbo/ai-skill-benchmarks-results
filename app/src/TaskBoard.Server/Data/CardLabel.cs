using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A label on a card. Taking it off removes the row.</summary>
public class CardLabel
{
    public Guid CardId { get; set; }

    public Guid LabelId { get; set; }

    /// <summary>Keeps the order in which the labels were added: a new one gets a higher number.</summary>
    public int Position { get; set; }
}

public partial class AppDbContext
{
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
}

internal sealed class CardLabelConfiguration : IEntityTypeConfiguration<CardLabel>
{
    public void Configure(EntityTypeBuilder<CardLabel> link)
    {
        link.HasKey(l => new { l.CardId, l.LabelId });
        link.HasOne<Card>().WithMany(c => c.Labels).HasForeignKey(l => l.CardId).OnDelete(DeleteBehavior.Restrict);
        link.HasOne<Label>().WithMany().HasForeignKey(l => l.LabelId).OnDelete(DeleteBehavior.Restrict);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Labels;

/// <summary>A Label on a Card.</summary>
public class CardLabel
{
    public required Guid CardId { get; init; }
    public required Guid LabelId { get; init; }

    /// <summary>The order in which the Card shows its Labels.</summary>
    public required int Position { get; set; }
}

public class CardLabelConfiguration : IEntityTypeConfiguration<CardLabel>
{
    public void Configure(EntityTypeBuilder<CardLabel> cardLabel)
    {
        cardLabel.HasKey(c => new { c.CardId, c.LabelId });
        cardLabel.HasOne<Card>().WithMany().HasForeignKey(c => c.CardId);
        cardLabel.HasOne<Label>().WithMany().HasForeignKey(c => c.LabelId);
    }
}

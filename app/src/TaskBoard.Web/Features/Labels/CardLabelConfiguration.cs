using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Features.Labels;

public sealed class CardLabelConfiguration : IEntityTypeConfiguration<CardLabel>
{
    public void Configure(EntityTypeBuilder<CardLabel> builder)
    {
        builder.HasKey(put => new { put.CardId, put.LabelId });
        builder.HasOne<Card>().WithMany().HasForeignKey(put => put.CardId);
        builder.HasOne<Label>().WithMany().HasForeignKey(put => put.LabelId);
    }
}

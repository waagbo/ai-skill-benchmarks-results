using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Rules;

namespace TaskBoard.Web.Features.Cards;

public sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.Property(card => card.Title).HasMaxLength(Names.MaxLength);
        builder.Property(card => card.Description).HasMaxLength(Descriptions.MaxLength);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Rules;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Features.Checklists;

public sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> builder)
    {
        builder.Property(item => item.Text).HasMaxLength(Names.MaxLength);
        builder.HasOne<Card>().WithMany().HasForeignKey(item => item.CardId);
    }
}

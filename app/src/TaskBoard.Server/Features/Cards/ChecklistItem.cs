using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Features.Cards;

/// <summary>One step of a Card's Checklist. A Card's items are its Checklist.</summary>
public class ChecklistItem
{
    public required Guid CardId { get; init; }

    /// <summary>Place in the Checklist, counted from 0.</summary>
    public required int Position { get; init; }

    public required string Text { get; set; }
    public bool Done { get; set; }
}

public class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> item)
    {
        item.HasKey(i => new { i.CardId, i.Position });
        item.Property(i => i.Position).ValueGeneratedNever();
        item.Property(i => i.Text).HasMaxLength(Shared.Cards.ChecklistItemFields.MaxLength);
        item.HasOne<Card>().WithMany().HasForeignKey(i => i.CardId);
    }
}

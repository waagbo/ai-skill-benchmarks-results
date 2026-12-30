using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

/// <summary>A step in a Card's Checklist.</summary>
public sealed class ChecklistItem
{
    public Guid Id { get; set; }

    public Guid CardId { get; set; }

    public required string Text { get; set; }

    public bool Done { get; set; }

    /// <summary>Its place in the Checklist: a lower one is further up.</summary>
    public int Position { get; set; }

    /// <summary>Set when the item is taken off the Checklist. It stays stored (ADR-0001), but nobody sees it.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
}

internal sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> item)
    {
        item.Property(i => i.Text).HasMaxLength(ChecklistItemDraft.TextMaxLength);
        item.HasOne<Card>().WithMany(c => c.Checklist).HasForeignKey(i => i.CardId);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
}

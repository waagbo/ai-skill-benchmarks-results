using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A card. Its board is the board of its list.</summary>
public class Card
{
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    public DateOnly? DueDate { get; set; }

    /// <summary>Cards of a list are shown from the lowest to the highest. Gaps are allowed.</summary>
    public int Position { get; set; }

    /// <summary>An archived card is off its board, but kept (ADR 0001). <see cref="ListId"/> stays.</summary>
    public bool IsArchived { get; set; }

    /// <summary>
    /// Goes up when the card's content, assignees, labels, checklist, list or archived state changes, but not
    /// when cards are only reordered. Whoever changes a card must call <see cref="RaiseVersion"/>.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Makes a save or removal of the card as it was opened before this change be refused.</summary>
    public void RaiseVersion() => Version++;

    public List<CardLabel> Labels { get; } = [];

    public List<CardAssignee> Assignees { get; } = [];

    public List<ChecklistItem> ChecklistItems { get; } = [];
}

public partial class AppDbContext
{
    public DbSet<Card> Cards => Set<Card>();
}

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> card) =>
        card.HasOne<CardList>().WithMany(l => l.Cards).HasForeignKey(c => c.ListId).OnDelete(DeleteBehavior.Restrict);
}

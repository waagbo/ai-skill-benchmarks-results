using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Lists;

namespace TaskBoard.Server.Features.Cards;

public class Card
{
    public Guid Id { get; init; }
    public required Guid ListId { get; set; }
    public required string Title { get; set; }

    /// <summary>Position in the List, see <see cref="Shared.Ordering.Rank"/>.</summary>
    public required string Rank { get; set; }

    public string Description { get; set; } = "";

    public DateOnly? DueDate { get; set; }

    /// <summary>Counts the changes that make an open card dialog out of date. See <see cref="Changed"/>.</summary>
    public int Version { get; private set; }

    /// <summary>
    /// Call on every edit, move, archive, restore or loss of an Assignee, in the same
    /// <c>SaveChanges</c> as the change. A Card changed by someone else meanwhile then fails to save.
    /// </summary>
    public void Changed() => Version++;

    /// <summary>
    /// An Archived Card is off the Board until it is restored. It keeps its List and its fields. It cannot
    /// be saved or moved: check this wherever a Card is changed.
    /// </summary>
    public bool IsArchived { get; private set; }

    public void Archive()
    {
        IsArchived = true;
        Changed();
    }

    /// <summary>The caller also gives the Card its new <see cref="Rank"/>.</summary>
    public void Restore()
    {
        IsArchived = false;
        Changed();
    }
}

public class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> card)
    {
        card.Property(c => c.Rank).UseCollation("C");
        card.Property(c => c.Version).IsConcurrencyToken();
        card.HasOne<BoardList>().WithMany().HasForeignKey(c => c.ListId);
    }
}

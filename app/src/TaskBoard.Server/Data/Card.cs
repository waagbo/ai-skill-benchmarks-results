using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

public sealed class Card
{
    public Guid Id { get; set; }

    public Guid ListId { get; set; }

    public required string Title { get; set; }

    public string Description { get; set; } = "";

    /// <summary>A calendar day, without a time or time zone.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Its place in the List: a lower one is further up.</summary>
    public int Position { get; set; }

    /// <summary>
    /// Goes up with every change to the Card, but not when it only changes place within its List. A save made from an
    /// older version is refused.
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>Set while the Card is an Archived card: off its Board, but kept (ADR-0001).</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<CardLabel> Labels { get; } = [];

    public List<Assignee> Assignees { get; } = [];

    /// <summary>Removed items too, which <see cref="ChecklistItem.RemovedAt"/> tells apart.</summary>
    public List<ChecklistItem> Checklist { get; } = [];

    /// <summary>Deleted comments too, which <see cref="Comment.DeletedAt"/> tells apart.</summary>
    public List<Comment> Comments { get; } = [];
}

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> card)
    {
        card.Property(c => c.Title).HasMaxLength(AddCardRequest.TitleMaxLength);
        card.Property(c => c.Description).HasMaxLength(SaveCardRequest.DescriptionMaxLength);
        // So that of two changes made from the same version only the first is written.
        card.Property(c => c.Version).IsConcurrencyToken();
        card.HasOne<BoardList>().WithMany().HasForeignKey(c => c.ListId);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<Card> Cards => Set<Card>();

    /// <summary>The Cards on the Board, so not the Archived ones. Those of one List are in their order.</summary>
    public IQueryable<Card> CardsOf(Guid boardId) =>
        Cards.Where(c => c.ArchivedAt == null && Lists.Any(l => l.Id == c.ListId && l.BoardId == boardId))
            .OrderBy(c => c.Position).ThenBy(c => c.Id);

    /// <summary>The Archived cards of the Board, the one archived last first.</summary>
    public IQueryable<Card> ArchivedCardsOf(Guid boardId) =>
        Cards.Where(c => c.ArchivedAt != null && Lists.Any(l => l.Id == c.ListId && l.BoardId == boardId))
            .OrderByDescending(c => c.ArchivedAt).ThenBy(c => c.Id);

    /// <summary>The position of a Card put at the bottom of the List.</summary>
    public async Task<int> BottomOfAsync(Guid listId) =>
        CardPlacement.Bottom(await Cards.Where(c => c.ListId == listId).Select(c => c.Position).ToListAsync());
}

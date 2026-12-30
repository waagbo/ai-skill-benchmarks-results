using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>
/// A Member put on a Card as responsible for it. Unassigning removes the row, which undoes a link (ADR-0001). It
/// points at the Membership, so the database holds no Assignee who is not a Member of the Board.
/// </summary>
public sealed class Assignee
{
    public Guid CardId { get; set; }

    /// <summary>That of the Card's List. A Card never changes Board.</summary>
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }
}

internal sealed class AssigneeConfiguration : IEntityTypeConfiguration<Assignee>
{
    public void Configure(EntityTypeBuilder<Assignee> assignee)
    {
        assignee.HasKey(a => new { a.CardId, a.UserId });
        assignee.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId);
        // Not cascading: a Member is unassigned explicitly, so that the Cards' versions go up.
        assignee.HasOne<Membership>().WithMany().HasForeignKey(a => new { a.BoardId, a.UserId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<Assignee> Assignees => Set<Assignee>();

    /// <summary>
    /// Takes the User off every Card of the Board, Archived cards too, and raises those Cards' versions. Call it
    /// inside a transaction, as every change on <c>MapBoard</c> is, so that neither happens without the other.
    /// </summary>
    public async Task UnassignAsync(Guid boardId, Guid userId)
    {
        var theirs = Assignees.Where(a => a.BoardId == boardId && a.UserId == userId);
        var cardIds = await theirs.Select(a => a.CardId).ToListAsync();
        await theirs.ExecuteDeleteAsync();
        await Cards.Where(c => cardIds.Contains(c.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Version, c => c.Version + 1));
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A member assigned to a card. Unassigning removes the row.</summary>
public class CardAssignee
{
    public Guid CardId { get; set; }

    public Guid UserId { get; set; }
}

public partial class AppDbContext
{
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();
}

internal sealed class CardAssigneeConfiguration : IEntityTypeConfiguration<CardAssignee>
{
    public void Configure(EntityTypeBuilder<CardAssignee> link)
    {
        link.HasKey(a => new { a.CardId, a.UserId });
        link.HasOne<Card>().WithMany(c => c.Assignees).HasForeignKey(a => a.CardId).OnDelete(DeleteBehavior.Restrict);
        link.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

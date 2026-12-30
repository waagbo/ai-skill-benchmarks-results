using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaskBoard.Server.Data;

/// <summary>A link between a board and a user. Removing a member removes the row.</summary>
public class Membership
{
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;
}

public partial class AppDbContext
{
    public DbSet<Membership> Memberships => Set<Membership>();
}

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> membership)
    {
        membership.HasKey(m => new { m.BoardId, m.UserId });
        membership.HasOne<Board>().WithMany(b => b.Memberships).HasForeignKey(m => m.BoardId).OnDelete(DeleteBehavior.Restrict);
        membership.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

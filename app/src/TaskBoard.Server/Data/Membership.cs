using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

/// <summary>A User's place on a Board.</summary>
public sealed class Membership
{
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }

    public BoardRole Role { get; set; }

    public AppUser User { get; set; } = null!;
}

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> membership)
    {
        membership.HasKey(m => new { m.BoardId, m.UserId });
        membership.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);
        membership.HasOne<Board>().WithMany(b => b.Members).HasForeignKey(m => m.BoardId);
        membership.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId);
        // A Board has exactly one Owner: creating a Board gives it one, and this stops a second.
        membership.HasIndex(m => m.BoardId).IsUnique().HasFilter($"\"Role\" = '{nameof(BoardRole.Owner)}'");
    }
}

public sealed partial class AppDbContext
{
    public DbSet<Membership> Memberships => Set<Membership>();
}

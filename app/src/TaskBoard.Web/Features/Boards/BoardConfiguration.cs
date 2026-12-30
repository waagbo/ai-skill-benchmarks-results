using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Rules;

namespace TaskBoard.Web.Features.Boards;

public sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> builder) =>
        builder.Property(board => board.Name).HasMaxLength(Names.MaxLength);
}

public sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.HasKey(membership => new { membership.BoardId, membership.UserId });
        builder.Property(membership => membership.Role).HasConversion<string>().HasMaxLength(20);

        // A Board never has a second Owner.
        builder.HasIndex(membership => membership.BoardId, "IX_Memberships_OneOwner")
            .IsUnique()
            .HasFilter($"\"Role\" = '{nameof(BoardRole.Owner)}'");
    }
}

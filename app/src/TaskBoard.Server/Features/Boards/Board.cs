using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Contracts.Boards;
using TaskBoard.Rules.Boards;
using TaskBoard.Server.Features.Auth;

namespace TaskBoard.Server.Features.Boards
{
    public sealed class Board
    {
        public Guid Id { get; set; }

        public required string Name { get; set; }

        /// <summary>Set on a Deleted board, which is kept but shown to nobody (ADR-0002).</summary>
        public DateTimeOffset? DeletedAt { get; set; }

        public List<Membership> Memberships { get; } = [];
    }

    /// <summary>A User's place as a Member of a Board.</summary>
    public sealed class Membership
    {
        public Guid BoardId { get; set; }

        public Guid UserId { get; set; }

        public AppUser User { get; set; } = null!;

        public BoardRole Role { get; set; }
    }

    public sealed class BoardConfiguration : IEntityTypeConfiguration<Board>
    {
        public void Configure(EntityTypeBuilder<Board> builder) =>
            builder.Property(board => board.Name).HasMaxLength(CreateBoardRequest.MaxNameLength);
    }

    public sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
    {
        public void Configure(EntityTypeBuilder<Membership> builder)
        {
            builder.HasKey(membership => new { membership.BoardId, membership.UserId });
            // Exactly one Owner per Board.
            builder.HasIndex(membership => membership.BoardId).IsUnique().HasFilter($"\"Role\" = {(int)BoardRole.Owner}");
        }
    }
}

namespace TaskBoard.Server.Data
{
    public partial class AppDbContext
    {
        public DbSet<Features.Boards.Board> Boards => Set<Features.Boards.Board>();

        public DbSet<Features.Boards.Membership> Memberships => Set<Features.Boards.Membership>();
    }
}

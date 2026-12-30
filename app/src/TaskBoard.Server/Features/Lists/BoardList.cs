using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Contracts.Lists;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;

namespace TaskBoard.Server.Features.Lists
{
    /// <summary>A List. Named so as not to clash with <see cref="System.Collections.Generic.List{T}"/>.</summary>
    public sealed class BoardList
    {
        public Guid Id { get; set; }

        public Guid BoardId { get; set; }

        public Board Board { get; set; } = null!;

        public required string Name { get; set; }

        public int Position { get; set; }

        /// <summary>Removed Lists are kept but hidden (ADR-0002): leave them out of every query for a Board.</summary>
        public bool Removed { get; set; }

        public List<Card> Cards { get; } = [];
    }

    public sealed class BoardListConfiguration : IEntityTypeConfiguration<BoardList>
    {
        public void Configure(EntityTypeBuilder<BoardList> builder) =>
            builder.Property(list => list.Name).HasMaxLength(ListSummary.MaxNameLength);
    }
}

namespace TaskBoard.Server.Data
{
    public partial class AppDbContext
    {
        public DbSet<Features.Lists.BoardList> Lists => Set<Features.Lists.BoardList>();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Data;

/// <summary>A List of a Board. Not called <c>List</c>, which would read as <see cref="List{T}"/>.</summary>
public sealed class BoardList
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>Its place among the Board's Lists: a lower one is further left.</summary>
    public int Position { get; set; }

    /// <summary>
    /// Set when the List is removed: off its Board, but kept (ADR-0001). Ask <c>ListsOf</c> which Lists a Board
    /// shows, not this.
    /// </summary>
    public DateTimeOffset? RemovedAt { get; set; }
}

internal sealed class BoardListConfiguration : IEntityTypeConfiguration<BoardList>
{
    public void Configure(EntityTypeBuilder<BoardList> list)
    {
        list.Property(l => l.Name).HasMaxLength(AddListRequest.NameMaxLength);
        list.HasOne<Board>().WithMany().HasForeignKey(l => l.BoardId);
    }
}

public sealed partial class AppDbContext
{
    public DbSet<BoardList> Lists => Set<BoardList>();

    /// <summary>The Lists on the Board, so not the Removed ones, in their order.</summary>
    /// <remarks>
    /// A List that holds a Card other than an Archived card is never a Removed one. A Card can be put into a List in
    /// the same moment as the List is removed, both having looked before either wrote; the List then stays in sight,
    /// and the Card with it.
    /// </remarks>
    public IQueryable<BoardList> ListsOf(Guid boardId) =>
        Lists.Where(l => l.BoardId == boardId
                && (l.RemovedAt == null || Cards.Any(c => c.ListId == l.Id && c.ArchivedAt == null)))
            .OrderBy(l => l.Position).ThenBy(l => l.Id);
}

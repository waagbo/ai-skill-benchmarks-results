using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Boards;

namespace TaskBoard.Server.Features.Lists;

/// <summary>A List of a Board.</summary>
public class BoardList
{
    public Guid Id { get; init; }
    public required Guid BoardId { get; init; }
    public required string Name { get; set; }

    /// <summary>Position on the Board, see <see cref="Shared.Ordering.Rank"/>.</summary>
    public required string Rank { get; set; }

    /// <summary>
    /// A removed List is kept, hidden, for the Archived Cards that were in it. It is never brought back.
    /// Read the Lists of a Board through <see cref="ListData.ListsOn"/>, which leaves it out.
    /// </summary>
    public bool IsRemoved { get; set; }
}

public class BoardListConfiguration : IEntityTypeConfiguration<BoardList>
{
    public void Configure(EntityTypeBuilder<BoardList> list)
    {
        list.ToTable("Lists");
        list.Property(l => l.Rank).UseCollation("C");
        list.HasOne<Board>().WithMany().HasForeignKey(l => l.BoardId);
    }
}

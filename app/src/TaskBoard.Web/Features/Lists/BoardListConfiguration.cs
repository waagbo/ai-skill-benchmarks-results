using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Rules;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Lists;

public sealed class BoardListConfiguration : IEntityTypeConfiguration<BoardList>
{
    public void Configure(EntityTypeBuilder<BoardList> builder)
    {
        builder.ToTable("Lists");
        builder.Property(list => list.Name).HasMaxLength(Names.MaxLength);
        builder.HasOne<Board>().WithMany().HasForeignKey(list => list.BoardId);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Rules;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Labels;

public sealed class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> builder)
    {
        builder.Property(label => label.Name).HasMaxLength(Names.MaxLength);
        builder.HasOne<Board>().WithMany().HasForeignKey(label => label.BoardId);
    }
}

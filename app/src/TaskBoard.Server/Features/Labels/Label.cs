using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Shared.Labels;

namespace TaskBoard.Server.Features.Labels;

public class Label
{
    public Guid Id { get; init; }
    public required Guid BoardId { get; init; }
    public required string Name { get; set; }
    public required LabelColor Color { get; init; }
}

public class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> label)
    {
        label.Property(l => l.Color).HasConversion<string>();
        label.HasIndex(l => new { l.BoardId, l.Name }).IsUnique();
        label.HasOne<Board>().WithMany().HasForeignKey(l => l.BoardId);
    }
}

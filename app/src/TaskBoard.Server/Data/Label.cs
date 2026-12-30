using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

public sealed class Label
{
    private string name = "";

    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name
    {
        get => name;
        set
        {
            name = value;
            NormalizedName = LabelNames.Normalize(value);
        }
    }

    /// <summary>Follows <see cref="Name"/>. No two Labels of a Board share it.</summary>
    public string NormalizedName { get; private set; } = "";

    public required LabelColor Color { get; init; }

    /// <summary>Those a new Board starts with.</summary>
    public static IEnumerable<Label> StartingSet() =>
    [
        new() { Name = "Content", Color = LabelColor.Purple },
        new() { Name = "Design", Color = LabelColor.Orange },
        new() { Name = "Development", Color = LabelColor.Blue },
        new() { Name = "Marketing", Color = LabelColor.Pink },
        new() { Name = "Research", Color = LabelColor.Teal },
    ];
}

internal sealed class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> label)
    {
        label.Property(l => l.Name).HasMaxLength(LabelDto.NameMaxLength);
        label.Property(l => l.NormalizedName).HasMaxLength(LabelDto.NameMaxLength);
        label.Property(l => l.Color).HasConversion<string>().HasMaxLength(20);
        label.HasOne<Board>().WithMany(b => b.Labels).HasForeignKey(l => l.BoardId);
        // So that the names stay unique even for two requests at once.
        label.HasIndex(l => new { l.BoardId, l.NormalizedName }).IsUnique();
    }
}

public sealed partial class AppDbContext
{
    public DbSet<Label> Labels => Set<Label>();

    /// <summary>The Labels of the Board, in alphabetical order.</summary>
    public IQueryable<Label> LabelsOf(Guid boardId) =>
        Labels.Where(l => l.BoardId == boardId).OrderBy(l => l.NormalizedName);
}

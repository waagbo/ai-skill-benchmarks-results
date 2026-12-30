using TaskBoard.Shared;

namespace TaskBoard.Data.Entities;

/// <summary>A label of one board. The name is unique on the board, so colour never has to tell labels apart.</summary>
public class Label
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    public LabelColor Color { get; set; }

    public Board Board { get; set; } = null!;

    /// <summary>The labels a new board starts with.</summary>
    public static List<Label> CreateDefaults() =>
    [
        new() { Name = "Content", Color = LabelColor.Purple },
        new() { Name = "Design", Color = LabelColor.Orange },
        new() { Name = "Development", Color = LabelColor.Blue },
        new() { Name = "Marketing", Color = LabelColor.Pink },
        new() { Name = "Research", Color = LabelColor.Teal },
    ];
}

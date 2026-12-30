using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

public sealed class Label
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    public LabelColor Color { get; set; }

    /// <summary>The five labels that a new board has.</summary>
    public static Label[] ForNewBoard() =>
    [
        new() { Name = "Content", Color = LabelColor.Purple },
        new() { Name = "Design", Color = LabelColor.Orange },
        new() { Name = "Development", Color = LabelColor.Blue },
        new() { Name = "Marketing", Color = LabelColor.Pink },
        new() { Name = "Research", Color = LabelColor.Teal },
    ];
}

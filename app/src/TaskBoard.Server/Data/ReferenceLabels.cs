using TaskBoard.Contracts.Labels;

namespace TaskBoard.Server.Data;

public static class ReferenceLabels
{
    /// <summary>A fresh set of the labels of the reference design, which every board starts with, by name.</summary>
    public static Label[] Create() =>
    [
        new() { Name = "Content", Color = LabelColor.Purple },
        new() { Name = "Design", Color = LabelColor.Orange },
        new() { Name = "Development", Color = LabelColor.Blue },
        new() { Name = "Marketing", Color = LabelColor.Pink },
        new() { Name = "Research", Color = LabelColor.Teal },
    ];
}

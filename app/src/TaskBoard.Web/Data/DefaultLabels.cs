using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

/// <summary>The labels every new board starts with.</summary>
public static class DefaultLabels
{
    public static IEnumerable<Label> Create() =>
    [
        new() { Name = "Content", Color = LabelColor.Purple },
        new() { Name = "Design", Color = LabelColor.Amber },
        new() { Name = "Development", Color = LabelColor.Blue },
        new() { Name = "Marketing", Color = LabelColor.Pink },
        new() { Name = "Research", Color = LabelColor.Teal },
    ];
}

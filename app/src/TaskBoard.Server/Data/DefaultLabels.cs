namespace TaskBoard.Server.Data;

public static class DefaultLabels
{
    /// <summary>Every board gets these. The colour is a key that the client has a style for.</summary>
    public static List<Label> Create() =>
    [
        new() { Name = "Content", Color = "purple" },
        new() { Name = "Design", Color = "orange" },
        new() { Name = "Development", Color = "blue" },
        new() { Name = "Marketing", Color = "pink" },
        new() { Name = "Research", Color = "teal" },
    ];
}

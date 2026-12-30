namespace TaskBoard.Server.Data;

public static class DefaultLabels
{
    public static List<Label> For(Guid boardId) =>
    [
        Create(boardId, "Content", "purple"),
        Create(boardId, "Design", "amber"),
        Create(boardId, "Development", "blue"),
        Create(boardId, "Marketing", "pink"),
        Create(boardId, "Research", "teal"),
    ];

    private static Label Create(Guid boardId, string name, string color) =>
        new() { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Color = color };
}

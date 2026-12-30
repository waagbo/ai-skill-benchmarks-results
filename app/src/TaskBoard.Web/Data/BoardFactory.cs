using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public static class BoardFactory
{
    private static readonly (string Name, LabelColor Color)[] DefaultLabels =
    [
        ("Content", LabelColor.Purple),
        ("Design", LabelColor.Amber),
        ("Development", LabelColor.Blue),
        ("Marketing", LabelColor.Pink),
        ("Research", LabelColor.Teal),
    ];

    /// <summary>A new board with its owner and the starting labels, but no lists.</summary>
    public static Board Create(string name, Guid ownerId) => new()
    {
        Name = name,
        CreatedAt = DateTimeOffset.UtcNow,
        Members = [new BoardMember { UserId = ownerId, Role = BoardRole.Owner }],
        Labels = [.. DefaultLabels.Select(l => new Label { Name = l.Name, Color = l.Color })],
    };
}

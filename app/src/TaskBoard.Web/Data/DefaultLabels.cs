using TaskBoard.Shared;

namespace TaskBoard.Web.Data;

public static class DefaultLabels
{
    /// <summary>The labels every new board starts with.</summary>
    public static readonly IReadOnlyList<(string Name, LabelColor Color)> All =
    [
        ("Content", LabelColor.Purple),
        ("Design", LabelColor.Yellow),
        ("Development", LabelColor.Blue),
        ("Marketing", LabelColor.Pink),
        ("Research", LabelColor.Teal),
    ];
}

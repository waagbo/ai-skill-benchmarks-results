namespace TaskBoard.Shared;

public enum LabelColor { Purple, Orange, Blue, Pink, Teal }

/// <summary>The labels every new board starts with.</summary>
public static class DefaultLabels
{
    public static readonly IReadOnlyList<(string Name, LabelColor Color)> All =
    [
        ("Content", LabelColor.Purple),
        ("Design", LabelColor.Orange),
        ("Development", LabelColor.Blue),
        ("Marketing", LabelColor.Pink),
        ("Research", LabelColor.Teal),
    ];
}

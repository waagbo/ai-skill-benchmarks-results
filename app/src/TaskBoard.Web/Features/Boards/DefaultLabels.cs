using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

public static class DefaultLabels
{
    /// <summary>The five labels in the reference, which every new board starts with.</summary>
    public static IEnumerable<Label> Create() =>
    [
        Create("Content", LabelColor.Purple),
        Create("Design", LabelColor.Amber),
        Create("Development", LabelColor.Blue),
        Create("Marketing", LabelColor.Pink),
        Create("Research", LabelColor.Teal),
    ];

    private static Label Create(string name, LabelColor color) =>
        new() { Name = name, NormalizedName = name.ToUpperInvariant(), Color = color };
}

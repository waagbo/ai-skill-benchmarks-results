using TaskBoard.Rules;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Labels;

/// <summary>A Label of a Board. It can be renamed; it keeps its colour and is never deleted.</summary>
public sealed class Label : IUniquelyNamed
{
    private static readonly (string Name, LabelColour Colour)[] Starting =
    [
        ("Content", LabelColour.Purple),
        ("Design", LabelColour.Amber),
        ("Development", LabelColour.Blue),
        ("Marketing", LabelColour.Pink),
        ("Research", LabelColour.Teal),
    ];

    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    public LabelColour Colour { get; set; }

    /// <summary>The Labels every Board starts with.</summary>
    public static IEnumerable<Label> StartingSet(Guid boardId) =>
        Starting.Select(label => new Label { BoardId = boardId, Name = label.Name, Colour = label.Colour });
}

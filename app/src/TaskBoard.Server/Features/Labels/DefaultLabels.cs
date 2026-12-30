using TaskBoard.Rules.Labels;

namespace TaskBoard.Server.Features.Labels;

/// <summary>The Labels every new Board starts with.</summary>
public static class DefaultLabels
{
    public static IEnumerable<Label> For(Guid boardId) =>
        new (string Name, LabelColour Colour)[]
        {
            ("Content", LabelColour.Purple),
            ("Design", LabelColour.Amber),
            ("Development", LabelColour.Blue),
            ("Marketing", LabelColour.Pink),
            ("Research", LabelColour.Teal),
        }.Select(label => new Label { BoardId = boardId, Name = label.Name, Colour = label.Colour });
}

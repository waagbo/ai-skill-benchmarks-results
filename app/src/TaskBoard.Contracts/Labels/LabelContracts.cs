using TaskBoard.Rules;

namespace TaskBoard.Contracts;

public sealed record AddLabelRequest(string Name, LabelColour Colour);

public sealed record RenameLabelRequest(string Name);

/// <summary>A Label of a Board.</summary>
public sealed record LabelView(Guid Id, string Name, LabelColour Colour);

public sealed partial record BoardView
{
    /// <summary>All the Board's Labels, in name order.</summary>
    public IReadOnlyList<LabelView> Labels { get; init; } = [];
}

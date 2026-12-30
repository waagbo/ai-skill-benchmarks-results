namespace TaskBoard.Contracts;

/// <summary>
/// Everything the Board page shows. Partial, so that a feature adds its own properties from its own folder;
/// the server fills them with an <c>IBoardViewPart</c>.
/// </summary>
public sealed partial record BoardView
{
    public Guid Id { get; init; }

    public string Name { get; init; } = "";

    /// <summary>The Owner first, then by name.</summary>
    public IReadOnlyList<BoardMember> Members { get; init; } = [];
}

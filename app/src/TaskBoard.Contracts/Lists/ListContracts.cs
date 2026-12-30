using TaskBoard.Rules;

namespace TaskBoard.Contracts;

public sealed record AddListRequest(string Name);

public sealed record RenameListRequest(string Name);

public sealed record MoveListRequest(ListDirection Direction);

/// <summary>A List as the Board page shows it.</summary>
public sealed record ListView
{
    public Guid Id { get; init; }

    public string Name { get; init; } = "";
}

public sealed partial record BoardView
{
    /// <summary>Left to right.</summary>
    public IReadOnlyList<ListView> Lists { get; init; } = [];
}

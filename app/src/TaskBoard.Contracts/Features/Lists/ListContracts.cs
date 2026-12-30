using TaskBoard.Rules.Lists;

namespace TaskBoard.Contracts.Lists;

/// <summary>A List as shown on its Board. A Board's Lists come in their order.</summary>
public sealed record ListSummary(Guid Id, string Name)
{
    public const int MaxNameLength = 100;
}

public sealed record CreateListRequest(string Name);

public sealed record RenameListRequest(string Name);

public sealed record MoveListRequest(MoveDirection Direction);

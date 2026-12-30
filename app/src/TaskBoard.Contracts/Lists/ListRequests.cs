namespace TaskBoard.Contracts.Lists;

/// <summary>A new list, which goes on the right. Answered with its <see cref="ListDetails"/>.</summary>
public sealed record AddListRequest(string Name);

public sealed record RenameListRequest(string Name);

public enum ListDirection
{
    Left,
    Right,
}

/// <summary>Swaps a list with its neighbour on that side. At the edge of the board nothing happens.</summary>
public sealed record MoveListRequest(ListDirection Direction);

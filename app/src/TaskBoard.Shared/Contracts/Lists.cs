namespace TaskBoard.Shared;

public sealed record ListNameRequest(string Name);

/// <param name="Offset">-1 to move the list left, 1 to move it right.</param>
public sealed record MoveListRequest(int Offset);

public static class ListMessages
{
    public const string HasCards = "Move or remove the cards on this list before removing it.";
}

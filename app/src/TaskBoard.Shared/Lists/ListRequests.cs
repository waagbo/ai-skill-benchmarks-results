namespace TaskBoard.Shared.Lists;

/// <summary>Adds a List, or renames one.</summary>
public record ListNameRequest(string Name);

/// <summary>Moves a List one place.</summary>
public record MoveListRequest(ListDirection Direction);

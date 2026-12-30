namespace TaskBoard.Contracts;

/// <param name="Offset">-1 to move left, 1 to move right.</param>
public sealed record ShiftListRequest(int Offset);

namespace TaskBoard.Contracts;

/// <summary>Body of every refused request that has something to tell the user.</summary>
public sealed record ApiError(string Message);

namespace TaskBoard.Contracts;

/// <summary>Sent back in the header named here on every request that changes something.</summary>
public sealed record AntiforgeryToken(string HeaderName, string Token);

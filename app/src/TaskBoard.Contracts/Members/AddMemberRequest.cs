namespace TaskBoard.Contracts.Members;

/// <summary>Adds the user with this email address to the board.</summary>
public sealed record AddMemberRequest(string? Email);

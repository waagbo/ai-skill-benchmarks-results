namespace TaskBoard.Contracts;

/// <summary>Adds the User with this email address to a Board.</summary>
public sealed record AddMemberRequest(string Email);

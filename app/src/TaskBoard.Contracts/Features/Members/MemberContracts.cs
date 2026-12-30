namespace TaskBoard.Contracts.Members;

/// <summary>Makes the existing User with this email address a Member of the Board.</summary>
public sealed record AddMemberRequest(string Email);

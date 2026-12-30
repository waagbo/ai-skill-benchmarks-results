namespace TaskBoard.Contracts.Boards;

/// <summary>Puts the User with this email address on the Board. Refused with 400 if there is none. Owner only.</summary>
public sealed record AddMemberRequest(string? Email);

using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Contracts;

public sealed record MemberDto(Guid UserId, string Email, string Name, BoardRole Role);

/// <summary>Adds the User with this email to a Board, as a Member.</summary>
public sealed record AddMemberRequest(string Email);

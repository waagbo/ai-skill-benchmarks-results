using TaskBoard.Shared.Rules;

namespace TaskBoard.Shared.Contracts;

public sealed record MemberDto(Guid UserId, string Email, string Name, BoardRole Role);

/// <summary>Adds the User with this email to a Board, as an Editor or a Viewer.</summary>
public sealed record AddMemberRequest(string Email, BoardRole Role);

/// <summary>Makes a Member who is not the Owner an Editor or a Viewer.</summary>
public sealed record ChangeRoleRequest(BoardRole Role);

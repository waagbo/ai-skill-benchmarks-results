namespace TaskBoard.Contracts;

/// <summary>The role is nullable so that a request without one is refused instead of meaning something.</summary>
public sealed record AddMemberRequest(string Email, BoardRole? Role);

public sealed record ChangeRoleRequest(BoardRole? Role);

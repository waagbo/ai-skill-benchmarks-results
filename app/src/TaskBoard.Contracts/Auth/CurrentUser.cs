namespace TaskBoard.Contracts.Auth;

public sealed record CurrentUser(Guid Id, string Email, string DisplayName);

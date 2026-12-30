namespace TaskBoard.Shared.Contracts;

public sealed record SignInRequest(string Email, string Password);

/// <summary>A User as other Users see them.</summary>
public sealed record UserDto(Guid Id, string Email, string Name);

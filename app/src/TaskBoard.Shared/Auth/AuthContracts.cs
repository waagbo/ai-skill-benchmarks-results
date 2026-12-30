namespace TaskBoard.Shared.Auth;

public record SignInRequest(string Email, string Password);

/// <summary>The signed-in User.</summary>
public record UserInfo(Guid Id, string Email, string Name);

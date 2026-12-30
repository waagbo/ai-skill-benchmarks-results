namespace TaskBoard.Contracts.Auth;

public sealed record SignInRequest(string Email, string Password);

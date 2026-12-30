namespace TaskBoard.Contracts.Auth;

public sealed record SignInRequest(string Email, string Password);

public sealed record CurrentUser(Guid Id, string Email, string Name);

public sealed record AntiforgeryTokenResponse(string Token);

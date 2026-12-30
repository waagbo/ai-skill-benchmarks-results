namespace TaskBoard.Contracts.Auth;

public sealed record LoginRequest(string? Email, string? Password);

public sealed record CurrentUser(string Id, string Email, string Name);

public sealed record AntiforgeryToken(string Token)
{
    public const string HeaderName = "X-XSRF-TOKEN";
}

namespace TaskBoard.Contracts;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Name, string Email);

public static class ApiHeaders
{
    /// <summary>Required on state-changing requests; a cross-site page cannot set it without CORS.</summary>
    public const string Csrf = "X-TaskBoard-Request";
}

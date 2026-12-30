namespace TaskBoard.Contracts;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Email, string Name);

public static class ApiHeaders
{
    /// <summary>
    /// Required on every state-changing request. A page on another origin cannot add a custom header
    /// without a CORS preflight, which the server never grants, so this blocks cross-site request forgery.
    /// </summary>
    public const string Csrf = "X-TaskBoard";
}

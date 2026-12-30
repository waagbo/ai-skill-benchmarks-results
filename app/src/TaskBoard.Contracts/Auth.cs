namespace TaskBoard.Contracts;

public sealed record LoginRequest(string Email, string Password);

public sealed record CurrentUser(Guid Id, string Email, string Name);

public static class ApiHeaders
{
    /// <summary>
    /// Every write must carry this header. Another origin cannot send it without a CORS
    /// preflight, and the server allows none.
    /// </summary>
    public const string Csrf = "X-TaskBoard-Csrf";
}

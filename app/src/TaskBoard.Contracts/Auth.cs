namespace TaskBoard.Contracts;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(Guid Id, string Name, string Email);

public static class ApiHeaders
{
    /// <summary>Required on state-changing requests; a cross-site page cannot set it without CORS.</summary>
    public const string Csrf = "X-TaskBoard-Request";

    /// <summary>
    /// Marks a request the page makes by itself. It does not count as use of the session, so an open board
    /// still signs out. Leaving it off only treats a request as use, as every request used to be.
    /// </summary>
    public const string Background = "X-TaskBoard-Background";
}

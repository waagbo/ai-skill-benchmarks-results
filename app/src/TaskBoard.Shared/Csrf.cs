namespace TaskBoard.Shared;

/// <summary>
/// Protection against cross-site request forgery: every API request that changes state must carry
/// this header. A page on another origin cannot add it without a CORS preflight, which the server never grants.
/// </summary>
public static class Csrf
{
    public const string HeaderName = "X-TaskBoard-Csrf";
}

namespace TaskBoard.Shared;

/// <summary>
/// Anti-forgery protection: every request that changes data must carry this header. Another site cannot
/// add it, because a cross-origin request with a custom header needs a CORS permission the server never gives.
/// </summary>
public static class ApiHeaders
{
    public const string AntiForgery = "X-TaskBoard-Request";
    public const string AntiForgeryValue = "1";
}

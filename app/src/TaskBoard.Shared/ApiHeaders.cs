namespace TaskBoard.Shared;

public static class ApiHeaders
{
    /// <summary>A request that changes data must carry this header. See the server's CSRF protection.</summary>
    public const string Csrf = "X-TaskBoard-Csrf";
}

namespace TaskBoard.Web.Domain;

public static class SessionPolicy
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(8);
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(24);

    /// <summary>How stale "last seen" may get before it is written again.</summary>
    public static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(1);

    public static bool IsExpired(DateTimeOffset createdAt, DateTimeOffset lastSeenAt, DateTimeOffset now) =>
        now - lastSeenAt >= IdleTimeout || now - createdAt >= AbsoluteLifetime;
}

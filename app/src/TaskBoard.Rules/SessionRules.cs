namespace TaskBoard.Rules;

/// <summary>How long a sign-in lasts.</summary>
public static class SessionRules
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Counted from sign-in, however busy the session is.</summary>
    public static readonly TimeSpan MaxLifetime = TimeSpan.FromHours(8);

    public static bool HasExpired(DateTimeOffset signedInAt, DateTimeOffset lastSeenAt, DateTimeOffset now) =>
        now - lastSeenAt >= IdleTimeout || now - signedInAt >= MaxLifetime;
}

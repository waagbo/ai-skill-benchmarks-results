namespace TaskBoard.Server.Data;

/// <summary>One signed-in browser. The row is removed at sign-out, so its cookie stops working.</summary>
public sealed class UserSession
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    /// <summary>Moves forward while the session is used.</summary>
    public DateTimeOffset ExpiresAt { get; set; }
}

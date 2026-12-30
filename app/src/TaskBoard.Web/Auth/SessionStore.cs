using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public class SessionTimeouts
{
    /// <summary>A sign-in ends after this time without a request.</summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>A sign-in ends this long after it started.</summary>
    public TimeSpan AbsoluteTimeout { get; set; } = TimeSpan.FromHours(4);
}

/// <summary>Sign-ins live in the database, so that the server can end them.</summary>
public class SessionStore(AppDbContext db, TimeProvider clock, IOptions<SessionTimeouts> timeouts)
{
    public async Task<Guid> StartAsync(Guid userId)
    {
        var now = clock.GetUtcNow();
        var idle = now - timeouts.Value.IdleTimeout;
        var absolute = now - timeouts.Value.AbsoluteTimeout;
        await db.Sessions.Where(s => s.UserId == userId && (s.LastSeenAt <= idle || s.CreatedAt <= absolute)).ExecuteDeleteAsync();
        var session = new Session { Id = Guid.NewGuid(), UserId = userId, CreatedAt = now, LastSeenAt = now };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id;
    }

    /// <summary>Checks and renews the sign-in in one statement.</summary>
    public async Task<bool> UseAsync(Guid sessionId, CancellationToken cancel)
    {
        var now = clock.GetUtcNow();
        var idle = now - timeouts.Value.IdleTimeout;
        var absolute = now - timeouts.Value.AbsoluteTimeout;
        return await db.Sessions
            .Where(s => s.Id == sessionId && s.LastSeenAt > idle && s.CreatedAt > absolute)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastSeenAt, now), cancel) == 1;
    }

    public Task EndAsync(Guid sessionId) => db.Sessions.Where(s => s.Id == sessionId).ExecuteDeleteAsync();
}

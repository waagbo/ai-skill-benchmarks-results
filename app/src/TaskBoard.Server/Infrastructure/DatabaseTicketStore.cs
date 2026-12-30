using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Infrastructure;

/// <summary>Keeps sessions in the database, so signing out ends one for every copy of its cookie.</summary>
public sealed class DatabaseTicketStore(IServiceScopeFactory scopes) : ITicketStore
{
    public Task<string> StoreAsync(AuthenticationTicket ticket) => WithSessionsAsync(async db =>
    {
        var now = DateTimeOffset.UtcNow;
        var session = new Session
        {
            Id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            Ticket = TicketSerializer.Default.Serialize(ticket),
            SignedInAt = now,
            LastSeenAt = now,
        };
        // Sessions nobody signed out of are cleared here, so that they do not pile up.
        var idleSince = now - SessionRules.IdleTimeout;
        var signedInBefore = now - SessionRules.MaxLifetime;
        await db.Sessions.Where(s => s.LastSeenAt <= idleSince || s.SignedInAt <= signedInBefore).ExecuteDeleteAsync();
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id;
    });

    public Task<AuthenticationTicket?> RetrieveAsync(string key) => WithSessionsAsync(async db =>
    {
        var session = await db.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == key);
        var now = DateTimeOffset.UtcNow;
        if (session is null || SessionRules.HasExpired(session.SignedInAt, session.LastSeenAt, now))
        {
            return null;
        }

        // Every request that arrives with the cookie counts as activity.
        await db.Sessions.Where(s => s.Id == key).ExecuteUpdateAsync(set => set.SetProperty(s => s.LastSeenAt, now));
        return TicketSerializer.Default.Deserialize(session.Ticket);
    });

    // An update, never an insert: a renewal that races a sign-out must not bring the session back.
    public Task RenewAsync(string key, AuthenticationTicket ticket) => WithSessionsAsync(db =>
    {
        var bytes = TicketSerializer.Default.Serialize(ticket);
        return db.Sessions.Where(s => s.Id == key)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.Ticket, bytes));
    });

    public Task RemoveAsync(string key) =>
        WithSessionsAsync(db => db.Sessions.Where(s => s.Id == key).ExecuteDeleteAsync());

    // A context of its own: saving a session must not save whatever the request is tracking.
    private async Task<T> WithSessionsAsync<T>(Func<AppDbContext, Task<T>> work)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}

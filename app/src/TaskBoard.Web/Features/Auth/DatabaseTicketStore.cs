using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Auth;

internal sealed class DatabaseTicketStore(IServiceScopeFactory scopes, TimeProvider time) : ITicketStore
{
    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var now = time.GetUtcNow();

        var oldest = now - SessionPolicy.AbsoluteLifetime;
        await db.Sessions.Where(s => s.CreatedAt < oldest).ExecuteDeleteAsync();

        var session = new UserSession
        {
            Id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            Ticket = TicketSerializer.Default.Serialize(ticket),
            CreatedAt = now,
            LastSeenAt = now,
        };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id;
    }

    /// <summary>Under this key a sign-in request finds the id of the session the browser came with.</summary>
    public const string PreviousSession = "previous-session";

    /// <summary>
    /// A sign-in request never continues the session the browser already had. The cookie handler reuses
    /// the id of any session it can read, which would let an old copy of the cookie act as the new user.
    /// The old session ends once the sign-in succeeds.
    /// </summary>
    public Task<AuthenticationTicket?> RetrieveAsync(string key, HttpContext httpContext, CancellationToken cancellationToken)
    {
        if (httpContext.GetEndpoint()?.Metadata.GetMetadata<StartsNewSession>() is null)
        {
            return RetrieveAsync(key, use: !httpContext.Request.Headers.ContainsKey(ApiHeaders.Background));
        }

        httpContext.Items[PreviousSession] = key;
        return Task.FromResult<AuthenticationTicket?>(null);
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key) => RetrieveAsync(key, use: true);

    private async Task<AuthenticationTicket?> RetrieveAsync(string key, bool use)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var session = await db.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == key);
        if (session is null)
        {
            return null;
        }

        var now = time.GetUtcNow();
        if (SessionPolicy.IsExpired(session.CreatedAt, session.LastSeenAt, now))
        {
            await RemoveAsync(key);
            return null;
        }

        if (use && now - session.LastSeenAt >= SessionPolicy.TouchInterval)
        {
            await db.Sessions.Where(s => s.Id == key).ExecuteUpdateAsync(set => set.SetProperty(s => s.LastSeenAt, now));
        }

        return TicketSerializer.Default.Deserialize(session.Ticket);
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var bytes = TicketSerializer.Default.Serialize(ticket);
        await db.Sessions.Where(s => s.Id == key).ExecuteUpdateAsync(set => set.SetProperty(s => s.Ticket, bytes));
    }

    public async Task RemoveAsync(string key)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        await db.Sessions.Where(s => s.Id == key).ExecuteDeleteAsync();
    }
}

/// <summary>Marks the endpoint that signs a user in.</summary>
internal sealed class StartsNewSession;

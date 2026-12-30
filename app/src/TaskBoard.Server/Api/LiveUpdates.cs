using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Api;

/// <summary>The live-update connection. It has no methods, so a client can send nothing on it (ADR-0002).</summary>
[Authorize]
public sealed class LiveHub : Hub;

/// <summary>
/// Keeps open Boards up to date: after each change that <see cref="BoardAccess.MapBoard"/> has made, the Board's
/// Members are told its id. An endpoint has nothing to do for this, unless it takes a Member off the Board.
/// </summary>
public static class LiveUpdates
{
    private static readonly object Removed = new();

    /// <summary>For the request that takes this User off the Board: they are told of it too, this once.</summary>
    public static void TellAsRemoved(this HttpContext http, Guid userId) => http.Items[Removed] = userId;

    /// <summary>Call once the change is committed, so that whoever reads the Board on hearing of it finds it.</summary>
    public static async Task TellMembersAsync(HttpContext http, Guid boardId)
    {
        var db = http.RequestServices.GetRequiredService<AppDbContext>();
        // The change is made, so it is told even if the one who asked has gone.
        var told = await db.Memberships.Where(m => m.BoardId == boardId)
            .Select(m => m.UserId)
            .ToListAsync(CancellationToken.None);
        if (http.Items[Removed] is Guid removed)
            told.Add(removed);
        await http.RequestServices.GetRequiredService<IHubContext<LiveHub>>().Clients
            .Users(told.Select(id => id.ToString()))
            .SendAsync(LiveUpdatesContract.BoardChanged, boardId, CancellationToken.None);
    }
}

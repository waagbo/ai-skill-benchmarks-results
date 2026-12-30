using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Live;

/// <summary>
/// The live connection of each signed-in browser. It has no methods for the browser to call: it only carries signals.
/// </summary>
public sealed class LiveHub : Hub;

/// <summary>
/// Tells the Members of a Board that it has changed. A signal names the Board and holds nothing else: the browser reads
/// the Board again through the API, which decides what it may see. Only <c>MapBoard</c> sends them.
/// </summary>
public static class BoardSignals
{
    /// <summary>Who is on the Board, as a signal addresses them.</summary>
    public static async Task<IReadOnlyList<string>> MembersToSignalAsync(this AppDbContext db, Guid boardId) =>
        [.. (await db.Memberships.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync())
            .Select(id => id.ToString())];

    public static Task BoardChangedAsync(
        this IHubContext<LiveHub> hub, Guid boardId, IEnumerable<string> members) =>
        hub.Clients.Users([.. members]).SendAsync(LiveContract.BoardChanged, boardId);
}

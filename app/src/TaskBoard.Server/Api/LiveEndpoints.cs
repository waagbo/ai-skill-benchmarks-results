using TaskBoard.Server.Live;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Api;

/// <summary>The live connection, at <see cref="LiveContract.Path"/>.</summary>
public sealed class LiveEndpoints : IApiArea
{
    // Mapped here so that, like the rest of the API, it needs sign-in.
    public void Map(RouteGroupBuilder api) => api.MapHub<LiveHub>(LiveContract.Path["/api".Length..]);
}

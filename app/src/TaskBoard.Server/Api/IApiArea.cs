namespace TaskBoard.Server.Api;

/// <summary>
/// The endpoints of one area, one file each. Implementations are found automatically.
/// <paramref name="api"/> is the <c>/api</c> group, where every endpoint requires a signed-in User.
/// </summary>
public interface IApiArea
{
    void Map(RouteGroupBuilder api);
}

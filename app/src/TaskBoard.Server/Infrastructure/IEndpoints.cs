namespace TaskBoard.Server.Infrastructure;

/// <summary>
/// The endpoints of one feature. Every implementation is mapped at startup under <c>/api</c>, where a signed-in
/// User is required and state-changing requests need the anti-forgery token.
/// </summary>
public interface IEndpoints
{
    void Map(IEndpointRouteBuilder api);
}

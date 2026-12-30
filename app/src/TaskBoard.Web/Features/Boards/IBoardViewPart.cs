using TaskBoard.Contracts;

namespace TaskBoard.Web.Features.Boards;

/// <summary>
/// One feature's share of the Board page's data, registered by its <c>IFeature</c> as a scoped service:
/// return <c>view with { ... }</c>. Membership has already been checked.
/// </summary>
public interface IBoardViewPart
{
    Task<BoardView> AddToAsync(BoardView view, CancellationToken cancellationToken);
}

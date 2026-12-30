using TaskBoard.Shared.Boards;

namespace TaskBoard.Client.Features.Boards;

/// <summary>
/// The open Board, cascaded to everything on the Board page and in the card dialog. A component that has
/// changed something calls <see cref="ReloadAsync"/> to show what the server now has; <see cref="Board"/>
/// of the same instance is then the new one.
/// </summary>
public class BoardState(BoardDetails board, Func<Task> reload)
{
    public BoardDetails Board { get; set; } = board;

    public Task ReloadAsync() => reload();
}

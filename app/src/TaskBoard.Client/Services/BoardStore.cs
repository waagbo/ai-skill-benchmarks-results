using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>The open board, shared by the board page and its dialogs.</summary>
public sealed class BoardStore(ApiClient api, Guid boardId)
{
    private int _generation;

    public Guid BoardId => boardId;

    public BoardDto? Board { get; private set; }

    public event Action? Changed;

    public async Task ReloadAsync()
    {
        var generation = ++_generation;
        var board = await api.GetBoardAsync(boardId);

        // An older, slower answer must not overwrite what a newer request or a local move shows.
        if (generation == _generation)
        {
            Board = board;
            Changed?.Invoke();
        }
    }

    /// <summary>Shows a move right away, before the server has confirmed it.</summary>
    public void Apply(IReadOnlyList<ListDto> lists)
    {
        if (Board is not null)
        {
            _generation++;
            Board = Board with { Lists = lists };
            Changed?.Invoke();
        }
    }
}

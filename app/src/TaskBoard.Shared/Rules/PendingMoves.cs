using TaskBoard.Shared.Api;

namespace TaskBoard.Shared.Rules;

/// <summary>
/// The moves that a board shows although the board as loaded may not have them. They are sent one after another.
/// When one fails, those waiting behind it are dropped unsent: they were made on a board that showed it done.
/// A move that was made stays on show until another board is loaded, so a load that fails or that a later one
/// overtakes does not take it away.
/// </summary>
/// <param name="loaded">The board as it was last loaded.</param>
/// <param name="reload">Loads the board again.</param>
/// <param name="send">
/// Sends one move and says whether it was made. Once the server has answered, it calls the load it is given.
/// </param>
/// <param name="changed">A move has its answer: what shows may be different now.</param>
public sealed class PendingMoves(
    Func<BoardDetails?> loaded, Func<Task> reload, Func<PendingMove, Func<Task>, Task<bool>> send, Action changed)
{
    private readonly List<PendingMove> _moves = [];
    private Task _sending = Task.CompletedTask;
    private int _failures;

    /// <summary>Whether a move waits for the server's answer.</summary>
    public bool IsWaiting => _moves.Exists(move => !move.IsAnswered);

    /// <summary>The board to show: the loaded one with the moves that it may not have.</summary>
    public BoardDetails Shown(BoardDetails board)
    {
        // A board that was loaded after a move's answer has the move.
        _moves.RemoveAll(move => move.IsAnswered && !ReferenceEquals(move.AnsweredOn, board));
        return _moves.Aggregate(board, (laid, move) => BoardMove.Apply(laid, move.CardId, move.Request));
    }

    /// <summary>
    /// Moves a card of the board as it shows, to a place in a list after the card named, or first. A move that
    /// changes nothing there is not sent.
    /// </summary>
    public void Add(Guid cardId, Guid listId, Guid? afterCardId)
    {
        if (loaded() is not { } board)
        {
            return;
        }

        var shown = Shown(board);
        var card = shown.Lists.SelectMany(list => list.Cards).FirstOrDefault(c => c.Id == cardId);
        if (card is null)
        {
            return;
        }

        var request = new MoveCardRequest(card.Version, listId, afterCardId);
        if (ReferenceEquals(shown, BoardMove.Apply(shown, cardId, request)))
        {
            return;
        }

        var move = new PendingMove(board.Id, cardId, card.Title, request);
        _moves.Add(move);
        _sending = SendAsync(_sending, move);
    }

    /// <summary>Completes once every move has its answer: false when one of those waited for was not made.</summary>
    public async Task<bool> AnsweredAsync()
    {
        var failures = _failures;
        while (!_sending.IsCompleted)
        {
            await _sending;
        }

        return failures == _failures;
    }

    private async Task SendAsync(Task before, PendingMove move)
    {
        await before;
        if (!_moves.Contains(move))
        {
            return;
        }

        var made = await send(move, () =>
        {
            // The load that starts here overtakes every earlier one, so the next board has the move.
            move.IsAnswered = true;
            move.AnsweredOn = loaded();
            // Nothing may be waiting any more, however long the load takes.
            changed();
            return reload();
        });
        if (!made)
        {
            _failures++;
            _moves.RemoveAll(other => other == move || !other.IsAnswered);
        }

        changed();
    }
}

/// <summary>One move of a card on its way to the server. A class, so that two moves are never taken for one.</summary>
public sealed class PendingMove(Guid boardId, Guid cardId, string title, MoveCardRequest request)
{
    public Guid BoardId => boardId;

    public Guid CardId => cardId;

    /// <summary>What the card is called, for a notice about the move.</summary>
    public string Title => title;

    public MoveCardRequest Request => request;

    internal bool IsAnswered { get; set; }

    /// <summary>The board as loaded when the answer came: it may lack the move.</summary>
    internal BoardDetails? AnsweredOn { get; set; }
}

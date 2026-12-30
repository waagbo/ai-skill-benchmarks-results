namespace TaskBoard.Shared;

/// <summary>
/// Which version a card move is sent with. It is the one the person saw when they made the move, not
/// whatever the page holds when the move's turn comes: a re-read in between may have brought in someone
/// else's change, which the move must not override. Only the page's own earlier moves advance it.
/// </summary>
public sealed class MoveVersions
{
    private readonly Dictionary<Guid, int> _produced = [];

    public int ToSend(Guid cardId, int seen) => Math.Max(seen, _produced.GetValueOrDefault(cardId));

    public void Moved(Guid cardId, int newVersion) => _produced[cardId] = newVersion;
}

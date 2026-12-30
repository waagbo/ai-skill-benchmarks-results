using TaskBoard.Contracts;

namespace TaskBoard.Client.Logic;

/// <summary>Turns a gesture into the move to ask the server for.</summary>
public static class Moves
{
    /// <summary>
    /// A card dropped on another card takes its place. Dropped elsewhere in a list, it goes
    /// to the end. Null when nothing would change.
    /// </summary>
    public static MoveCardRequest? Drop(BoardDto board, Guid cardId, Guid targetListId, Guid? targetCardId)
    {
        var target = board.Lists.SingleOrDefault(l => l.Id == targetListId);
        if (target is null || cardId == targetCardId)
        {
            return null;
        }

        var isLast = target.Cards.Count > 0 && target.Cards[^1].Id == cardId;
        return targetCardId is null && isLast ? null : new MoveCardRequest(targetListId, targetCardId);
    }

    /// <summary>
    /// One step up (-1) or down (+1) past the next card that is shown. Null at the end of the list.
    /// </summary>
    public static MoveCardRequest? Step(ListDto list, IReadOnlyList<Guid> shown, Guid cardId, int step)
    {
        var at = shown.ToList().IndexOf(cardId);
        var next = at + step;
        return at < 0 || next < 0 || next >= shown.Count ? null : new MoveCardRequest(list.Id, shown[next]);
    }
}

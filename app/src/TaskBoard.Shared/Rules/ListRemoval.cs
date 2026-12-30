using TaskBoard.Shared.Contracts;

namespace TaskBoard.Shared.Rules;

/// <summary>When "Remove" in a List's menu may take it off the Board, and what goes with it then.</summary>
public static class ListRemoval
{
    /// <summary>A List can be removed when it holds no Cards other than Archived cards.</summary>
    /// <param name="cards">How many Cards the List holds, not counting Archived cards.</param>
    public static bool CanRemove(int cards) => cards == 0;

    /// <summary>
    /// Whether a removed List has taken a Card off the Board with it: it held Archived cards only, so the Card was
    /// archived first.
    /// </summary>
    /// <param name="board">As it now is.</param>
    /// <param name="listId">The List that the Card was last seen in.</param>
    public static bool HasTaken(BoardDto board, Guid cardId, Guid listId) =>
        board.Cards.All(card => card.Id != cardId) && board.Lists.All(list => list.Id != listId);
}

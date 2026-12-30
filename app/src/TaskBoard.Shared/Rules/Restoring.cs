namespace TaskBoard.Shared.Rules;

/// <summary>Bringing a removed card back to its board.</summary>
public static class Restoring
{
    /// <summary>
    /// The list that the card goes to the bottom of: its own, or the first one when that was removed. Null
    /// while the board has no list.
    /// </summary>
    /// <param name="lists">The lists of the board, in their order.</param>
    public static Guid? ListFor(Guid ownListId, IReadOnlyList<Guid> lists) =>
        lists.Contains(ownListId) ? ownListId : lists.Count > 0 ? lists[0] : null;
}

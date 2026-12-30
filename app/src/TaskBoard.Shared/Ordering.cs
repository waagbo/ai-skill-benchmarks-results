namespace TaskBoard.Shared;

/// <summary>The ordering rules of lists and cards, shared so the client shows a move the way the server stores it.</summary>
public static class Ordering
{
    public static void MoveToIndex<T>(IList<T> items, T item, int index)
    {
        items.Remove(item);
        items.Insert(Math.Clamp(index, 0, items.Count), item);
    }

    /// <summary>
    /// Finds where a card lands when it is dropped on another card. A card that moves down its own list
    /// goes after the target, because going before it would leave the card where it already is.
    /// </summary>
    /// <returns>The card to insert in front of, or null for the end of the list.</returns>
    public static Guid? BeforeCardForDrop(IReadOnlyList<Guid> targetListCardIds, Guid draggedCardId, Guid targetCardId)
    {
        var from = IndexOf(targetListCardIds, draggedCardId);
        var to = IndexOf(targetListCardIds, targetCardId);
        if (from < 0 || from > to)
        {
            return targetCardId;
        }

        return to + 1 < targetListCardIds.Count ? targetListCardIds[to + 1] : null;
    }

    private static int IndexOf(IReadOnlyList<Guid> ids, Guid id)
    {
        for (var i = 0; i < ids.Count; i++)
        {
            if (ids[i] == id)
            {
                return i;
            }
        }

        return -1;
    }
}

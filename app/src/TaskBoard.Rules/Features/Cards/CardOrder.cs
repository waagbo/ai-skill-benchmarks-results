namespace TaskBoard.Rules.Cards;

/// <summary>The order of the Cards in a List: ascending position, top to bottom.</summary>
public static class CardOrder
{
    /// <summary>
    /// The order of a List once <paramref name="card"/> is in it, directly above <paramref name="target"/>, or directly
    /// <paramref name="below"/> it. With no target, or one that is not in the List, the Card goes to the bottom.
    /// </summary>
    public static IReadOnlyList<Guid> Place(IReadOnlyList<Guid> list, Guid card, Guid? target, bool below = false)
    {
        if (target == card && list.Contains(card))
        {
            return list;
        }

        var result = list.Where(id => id != card).ToList();
        var index = target is { } id ? result.IndexOf(id) : -1;
        result.Insert(index < 0 ? result.Count : index + (below ? 1 : 0), card);
        return result;
    }

    /// <summary>
    /// Whether a Card dropped on another goes below it, taking its place: it does when dragged down its own List.
    /// <paramref name="list"/> is the List of the Card dropped on, in order.
    /// </summary>
    public static bool DropsBelow(IReadOnlyList<Guid> list, Guid dragged, Guid droppedOn)
    {
        var ids = list.ToList();
        var from = ids.IndexOf(dragged);
        return from >= 0 && from < ids.IndexOf(droppedOn);
    }
}

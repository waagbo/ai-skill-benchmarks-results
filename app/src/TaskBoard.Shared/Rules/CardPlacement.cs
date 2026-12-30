namespace TaskBoard.Shared.Rules;

/// <summary>Where a List's Cards are in their order. The order runs from top to bottom.</summary>
public static class CardPlacement
{
    /// <summary>
    /// The position of a Card put at the bottom of a List, given the positions already taken there: after all of them.
    /// </summary>
    public static int Bottom(IEnumerable<int> taken) => ListPlacement.Last(taken);

    /// <summary>
    /// The List's Cards with <paramref name="card"/> just above <paramref name="above"/>, whether it comes from this
    /// List or another. It goes to the bottom when <paramref name="above"/> is null or is no longer in the List.
    /// </summary>
    public static IReadOnlyList<Guid> Place(IReadOnlyList<Guid> list, Guid card, Guid? above)
    {
        var order = list.Where(id => id != card).ToList();
        var at = above is null ? -1 : order.IndexOf(above.Value);
        order.Insert(at < 0 ? order.Count : at, card);
        return order;
    }

    /// <summary>
    /// Which Card a dragged one is to go just above when it is dropped on <paramref name="target"/>, null for the
    /// bottom. It takes the target's place: a Card dragged down its own List lands just below the target, as it would
    /// otherwise not move when dropped on the Card under it; any other lands just above the target. With a filter on,
    /// every Card lands just above the target, as hidden Cards leave no place on screen to take.
    /// </summary>
    /// <param name="list">The Cards of the target's List, from top to bottom.</param>
    /// <param name="filtered">Whether a filter is on, see <see cref="CardFilter.IsOn"/>.</param>
    public static Guid? AboveWhenDroppedOn(
        IReadOnlyList<Guid> list, Guid card, Guid target, bool filtered = false)
    {
        if (filtered)
            return target;

        var order = list.ToList();
        var from = order.IndexOf(card);
        var to = order.IndexOf(target);
        if (from < 0 || from > to)
            return target;

        return to + 1 < order.Count ? order[to + 1] : null;
    }
}

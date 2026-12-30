namespace TaskBoard.Shared.Rules;

/// <summary>The order of lists on a board, and of cards in a list.</summary>
public static class Ordering
{
    /// <summary>
    /// The order with <paramref name="item"/> at <paramref name="index"/>: moved there when it is in the
    /// order already, put there when it comes from elsewhere. An index past either end means that end.
    /// </summary>
    public static T[] Place<T>(IEnumerable<T> order, T item, int index)
    {
        var placed = order.Where(other => !EqualityComparer<T>.Default.Equals(other, item)).ToList();
        placed.Insert(Math.Clamp(index, 0, placed.Count), item);
        return [.. placed];
    }

    /// <summary>
    /// Where a dragged card lands: the order with <paramref name="item"/> after <paramref name="after"/>, or
    /// first when that is null. Null when <paramref name="after"/> is not in the order, or is the item itself:
    /// then there is no such place.
    /// </summary>
    public static T[]? PlaceAfter<T>(IEnumerable<T> order, T item, T? after)
        where T : struct
    {
        var others = order.Where(other => !EqualityComparer<T>.Default.Equals(other, item)).ToList();
        var index = after is { } above ? others.IndexOf(above) + 1 : 0;

        // IndexOf says -1 for what is not there, which would count as first.
        return after is not null && index == 0 ? null : Place(others, item, index);
    }
}

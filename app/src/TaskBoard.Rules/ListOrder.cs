namespace TaskBoard.Rules;

public enum ListDirection
{
    Left,
    Right,
}

/// <summary>The order of a Board's Lists.</summary>
public static class ListOrder
{
    /// <summary>
    /// The Lists after <paramref name="list"/>, which is one of them, has changed places with its neighbour.
    /// At the end of the Board there is no neighbour, and nothing changes.
    /// </summary>
    public static IReadOnlyList<T> Move<T>(IReadOnlyList<T> lists, T list, ListDirection direction)
    {
        var moved = lists.ToList();
        var from = moved.IndexOf(list);
        var to = from + (direction == ListDirection.Left ? -1 : 1);
        if (to >= 0 && to < moved.Count)
        {
            (moved[from], moved[to]) = (moved[to], moved[from]);
        }

        return moved;
    }
}

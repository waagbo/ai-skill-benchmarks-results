namespace TaskBoard.Shared.Rules;

/// <summary>Where "Move left" and "Move right" take a List.</summary>
public enum ListDirection
{
    Left,
    Right,
}

/// <summary>Where a Board's Lists are in their order. The order runs from left to right.</summary>
public static class ListPlacement
{
    /// <summary>
    /// The position of a List put on a Board, given the positions already taken there: after all of them.
    /// </summary>
    public static int Last(IEnumerable<int> taken) => taken.Select(position => position + 1).DefaultIfEmpty(0).Max();

    /// <summary>Whether the List at <paramref name="index"/>, of <paramref name="count"/>, has room to move.</summary>
    public static bool CanMove(int index, int count, ListDirection direction) =>
        direction == ListDirection.Left ? index > 0 : index < count - 1;

    /// <summary>
    /// The new order: the List at <paramref name="index"/> changes places with its neighbour on that side. At that
    /// end of the Board already, the order stays as it is.
    /// </summary>
    public static IReadOnlyList<T> Move<T>(IReadOnlyList<T> lists, int index, ListDirection direction)
    {
        var moved = lists.ToArray();
        if (CanMove(index, moved.Length, direction))
        {
            var other = direction == ListDirection.Left ? index - 1 : index + 1;
            (moved[index], moved[other]) = (moved[other], moved[index]);
        }

        return moved;
    }
}

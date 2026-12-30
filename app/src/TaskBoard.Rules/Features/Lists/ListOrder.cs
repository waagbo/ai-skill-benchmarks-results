namespace TaskBoard.Rules.Lists;

public enum MoveDirection
{
    Left,
    Right,
}

/// <summary>The order of the Lists on a Board: ascending position, left to right.</summary>
public static class ListOrder
{
    /// <summary>The order after moving one List a place. At either end nothing changes.</summary>
    public static IReadOnlyList<T> Move<T>(IReadOnlyList<T> ordered, T moved, MoveDirection direction)
    {
        var result = ordered.ToList();
        var from = result.IndexOf(moved);
        var to = from + (direction == MoveDirection.Left ? -1 : 1);
        if (from >= 0 && to >= 0 && to < result.Count)
        {
            (result[from], result[to]) = (result[to], result[from]);
        }

        return result;
    }
}

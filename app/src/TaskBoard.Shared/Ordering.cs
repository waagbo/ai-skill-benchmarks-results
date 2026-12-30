namespace TaskBoard.Shared;

public static class Ordering
{
    /// <summary>The position after everything that is there. Positions may have gaps.</summary>
    public static int NextPosition(IEnumerable<int> positions) => positions.DefaultIfEmpty(-1).Max() + 1;

    /// <summary><paramref name="items"/> with <paramref name="moved"/> moved by <paramref name="offset"/> places, if it can.</summary>
    public static List<T> Shift<T>(IReadOnlyList<T> items, T moved, int offset)
    {
        var from = items.ToList().IndexOf(moved);
        return Insert(items.Where(item => !Equals(item, moved)), moved, from + offset);
    }

    /// <summary><paramref name="others"/> with <paramref name="moved"/> put at <paramref name="index"/>.</summary>
    public static List<T> Insert<T>(IEnumerable<T> others, T moved, int index)
    {
        var order = others.ToList();
        order.Insert(Math.Clamp(index, 0, order.Count), moved);
        return order;
    }
}

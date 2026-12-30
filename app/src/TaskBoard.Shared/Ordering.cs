namespace TaskBoard.Shared;

public static class Ordering
{
    /// <summary>The items with <paramref name="item"/> at <paramref name="index"/>, clamped to the ends.</summary>
    public static List<T> Place<T>(IEnumerable<T> items, T item, int index)
    {
        var result = items.Where(other => !EqualityComparer<T>.Default.Equals(other, item)).ToList();
        result.Insert(Math.Clamp(index, 0, result.Count), item);
        return result;
    }
}

public static class ListRules
{
    /// <summary>Archived cards do not count; cards hidden by a filter do.</summary>
    public static bool CanRemove(int activeCards) => activeCards == 0;
}

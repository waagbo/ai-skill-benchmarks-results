namespace TaskBoard.Web.Features;

public static class Ordering
{
    /// <summary>Moves or inserts <paramref name="item"/> before <paramref name="before"/>, else to the end.</summary>
    public static void MoveBefore<T>(List<T> items, T item, T? before)
        where T : class
    {
        if (EqualityComparer<T>.Default.Equals(item, before) && items.Contains(item))
            return;

        items.Remove(item);
        var index = before is null ? -1 : items.IndexOf(before);
        items.Insert(index < 0 ? items.Count : index, item);
    }
}
